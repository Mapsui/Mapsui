using BruTile;
using BruTile.Cache;
using Mapsui.Cache;
using Mapsui.Logging;
using SQLite;
using SQLitePCL;
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;

namespace Mapsui.Extensions.Cache;

public class SqlitePersistentCache : IPersistentCache<byte[]>, IUrlPersistentCache
{
    static SqlitePersistentCache()
    {
        // Initialize Sqlite
        Batteries.Init();
    }

    private readonly string _file;
    private readonly TimeSpan _cacheExpireTime;
    private const string _noCompression = "no";
    private const string _brotliCompression = "br";
    private bool _compress;

    public SqlitePersistentCache(string name, TimeSpan? cacheExpireTime = null, string? folder = null, bool compress = true)
    {
        folder ??= Path.GetTempPath();
        if (!Directory.Exists(folder))
        {
            Directory.CreateDirectory(folder);
        }

        _file = Path.Combine(folder, name + ".sqlite");
        _cacheExpireTime = cacheExpireTime ?? TimeSpan.Zero;
        _compress = compress;
        InitDb();
    }

    private void InitDb()
    {
        using var connection = CreateConnection();
        try
        {
            if (!TableExists(connection, nameof(Tile)))
            {
                // Table does not exist so i initialize it
                var command = connection.CreateCommand(@"CREATE TABLE Tile (
                Level INTEGER NOT NULL,
                Col INTEGER NOT NULL,
                Row INTEGER NOT NULL,
                Created DateTime NOT NULL,
                Compression VARCHAR(2) NOT NULL,
                Data BLOB,
                PRIMARY KEY (Level, Col, Row)
                );");
                command.ExecuteNonQuery();
            }

            if (!ColumnExists(connection, nameof(Tile), nameof(Tile.Created)))
            {
                var today = DateTime.Today;
                var command = connection.CreateCommand(@$"Alter TABLE Tile 
                Add Created DateTime NOT NULL Default ('{today.Year}{today.Month:00}{today.Date:00}');");
                command.ExecuteNonQuery();
            }

            if (!ColumnExists(connection, nameof(Tile), nameof(Tile.Compression)))
            {
                var command = connection.CreateCommand(@$"Alter TABLE Tile 
                Add Compression VARCHAR(2) NOT NULL Default ('{_noCompression}');");
                command.ExecuteNonQuery();
            }

            if (!TableExists(connection, nameof(UrlCache)))
            {
                // The key is the URL together with the post data, so that POST requests to the
                // same URL with different bodies get their own entries. It is a unique index on
                // an expression instead of a primary key because SQLite treats NULLs as distinct
                // in a key, which would let GET requests (no post data) pile up duplicates.
                // Files created before this change keep their primary key on Url alone: they
                // stay readable and writable, but keep one entry per URL.
                var command = connection.CreateCommand(@"CREATE TABLE UrlCache (
                Url TEXT NOT NULL,
                PostData BLOB NULL,
                Created DateTime NOT NULL,
                Compression VARCHAR(2) NOT NULL,
                Data BLOB
                );");
                command.ExecuteNonQuery();
                command = connection.CreateCommand(
                    "CREATE UNIQUE INDEX UrlCache_Url_PostData ON UrlCache (Url, IFNULL(PostData, X''));");
                command.ExecuteNonQuery();
            }

            if (!ColumnExists(connection, nameof(UrlCache), nameof(UrlCache.Compression)))
            {
                var command = connection.CreateCommand(@$"Alter TABLE UrlCache 
                Add Compression VARCHAR(2) NOT NULL Default ('{_noCompression}');");
                command.ExecuteNonQuery();
            }

            if (!ColumnExists(connection, nameof(UrlCache), nameof(UrlCache.PostData)))
            {
                var command = connection.CreateCommand(@$"Alter TABLE UrlCache 
                Add PostData BLOB NULL;");
                command.ExecuteNonQuery();
            }
        }
        catch (SQLiteException ex)
        {
            Logger.Log(LogLevel.Warning, ex.Message, ex);
        }
    }

    private static bool TableExists(SQLiteConnection connection, string table)
    {
        var tableExists = @$"SELECT name FROM sqlite_master
        WHERE type='table' AND name = '{table}'";
        var command = connection.CreateCommand(tableExists);
        var existingTable = command.ExecuteScalar<string>();
        if (string.IsNullOrEmpty(existingTable))
        {
            return false;
        }

        return true;
    }

    private static bool ColumnExists(SQLiteConnection connection, string table, string column)
    {
        var tableExists = @$"SELECT             
        p.name as column_name
        FROM 
            sqlite_master AS m
        JOIN 
            pragma_table_info(m.name) AS p
        WHERE m.name = '{table}' AND p.name = '{column}'";
        var command = connection.CreateCommand(tableExists);
        var existingColumn = command.ExecuteScalar<string>();
        if (string.IsNullOrEmpty(existingColumn))
        {
            return false;
        }

        return true;
    }

    public void Add(TileIndex index, byte[] tile)
    {
        var compress = Compress(tile);

        using var connection = CreateConnection();
        var data = new Tile
        {
            Level = index.Level,
            Col = index.Col,
            Row = index.Row,
            Created = DateTime.Now,
            Data = compress.data,
            Compression = compress.Compression,
        };

        connection.Insert(data, data.GetType());
    }

    public void Remove(TileIndex index)
    {
        using var connection = CreateConnection();
        connection.Table<Tile>().Delete(f => f.Level == index.Level && f.Col == index.Col && f.Row == index.Row);
    }

    public byte[]? Find(TileIndex index)
    {
        using var connection = CreateConnection();
        var tile = connection.Table<Tile>().FirstOrDefault(f => f.Level == index.Level && f.Col == index.Col && f.Row == index.Row);
        if (tile == null)
            return null;
        if (_cacheExpireTime != TimeSpan.Zero)
        {
            if (tile.Created.Add(_cacheExpireTime) < DateTime.Now)
            {
                // expired
                Remove(index);
                return null;
            }
        }

        var result = Decompress(tile?.Data, tile?.Compression);

        return result;
    }

    public void Add(string url, byte[]? postData, byte[] tile)
    {
        var compress = Compress(tile);

        using var connection = CreateConnection();
        var data = new UrlCache
        {
            Url = url,
            PostData = postData,
            Created = DateTime.Now,
            Data = compress.data,
            Compression = compress.Compression,
        };
        connection.InsertOrReplace(data, data.GetType());
    }

    public void Remove(string url, byte[]? postData)
    {
        using var connection = CreateConnection();
        connection.Table<UrlCache>().Delete(f => f.Url == url && f.PostData == postData);
    }

    public byte[]? Find(string url, byte[]? postData)
    {
        using var connection = CreateConnection();
        var tile = connection.Table<UrlCache>().FirstOrDefault(f => f.Url == url && f.PostData == postData);
        if (tile == null)
            return null;
        if (_cacheExpireTime != TimeSpan.Zero)
        {
            if (tile.Created.Add(_cacheExpireTime) < DateTime.Now)
            {
                // expired
                Remove(url, postData);
                return null;
            }
        }

        return Decompress(tile.Data, tile.Compression);
    }

    [return: NotNullIfNotNull(nameof(bytes))]
    private (byte[]? data, string Compression) Compress(byte[]? bytes)
    {
        if (bytes == null)
            return (null, _noCompression);

        if (_compress)
        {
            try
            {
                using var outputStream = new MemoryStream();
                using (var compressStream = new BrotliStream(outputStream, CompressionLevel.Fastest))
                {
                    compressStream.Write(bytes, 0, bytes.Length);
                }

                var result = outputStream.ToArray();

                if (result.Length < bytes.Length)
                {
                    return (result, _brotliCompression);
                }
            }
            catch (PlatformNotSupportedException)
            {
                // Ignore error and save uncompressed
                // and disable compression
                _compress = false;
            }
            catch (Exception ex)
            {
                // in wasm this seems to throw an exception
                Logger.Log(LogLevel.Error, ex.Message);
            }
        }

        return (bytes, _noCompression);
    }

    private byte[]? Decompress(byte[]? bytes, string? compression)
    {
        if (bytes == null || string.IsNullOrEmpty(compression) || string.Equals(compression, _noCompression, StringComparison.InvariantCultureIgnoreCase))
            return bytes;

        switch (compression.ToLowerInvariant())
        {
            case _brotliCompression:
                {
                    try
                    {
                        using var inputStream = new MemoryStream(bytes);
                        using var outputStream = new MemoryStream();
                        using (var decompressStream = new BrotliStream(inputStream, CompressionMode.Decompress))
                        {
                            decompressStream.CopyTo(outputStream);
                        }

                        return outputStream.ToArray();
                    }
                    catch (PlatformNotSupportedException)
                    {
                        // Ignore error and save uncompressed
                        // and disable compression
                        _compress = false;
                    }
                    catch (Exception ex)
                    {
                        // in wasm this seems to throw an exception
                        Logger.Log(LogLevel.Error, ex.Message);
                    }

                    return null;
                }
            default:
                throw new NotImplementedException(compression);

        }
    }

    private SQLiteConnection CreateConnection()
    {
        return new SQLiteConnection(_file);
    }

    public void Clear()
    {
        File.Exists(_file);
        {
            File.Delete(_file);
            // initialize the database again
            InitDb();
        }
    }
}
