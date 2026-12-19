using System;
using System.IO;
using Mapsui.Extensions.Cache;
using NUnit.Framework;
using SQLite;

namespace Mapsui.Tests.Cache;

[TestFixture]
public class SqlitePersistentCacheUrlTests
{
    private const string _url = "https://test.com/query";
    private string _folder = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _folder = Path.Combine(Path.GetTempPath(), $"mapsui-sqlite-cache-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_folder);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, true);
    }

    [Test]
    public void Add_SameUrlDifferentPostData_KeepsBothEntries()
    {
        // Arrange
        var cache = new SqlitePersistentCache("cache", folder: _folder);

        // Act
        cache.Add(_url, [1], [10]);
        cache.Add(_url, [2], [20]);
        cache.Add(_url, null, [30]);

        // Assert
        Assert.That(cache.Find(_url, [1]), Is.EqualTo(new byte[] { 10 }));
        Assert.That(cache.Find(_url, [2]), Is.EqualTo(new byte[] { 20 }));
        Assert.That(cache.Find(_url, null), Is.EqualTo(new byte[] { 30 }));
    }

    [Test]
    public void Add_SameUrlAndPostDataTwice_ReplacesEntry()
    {
        // Arrange
        var cache = new SqlitePersistentCache("cache", folder: _folder);

        // Act
        cache.Add(_url, null, [1]);
        cache.Add(_url, null, [2]);
        cache.Add(_url, [5], [3]);
        cache.Add(_url, [5], [4]);

        // Assert
        Assert.That(cache.Find(_url, null), Is.EqualTo(new byte[] { 2 }));
        Assert.That(cache.Find(_url, [5]), Is.EqualTo(new byte[] { 4 }));
        Assert.That(CountUrlCacheRows(), Is.EqualTo(2));
    }

    [Test]
    public void Constructor_FileWithOldUrlPrimaryKey_StillReadsAndWrites()
    {
        // Arrange: a cache file in the schema used before the key covered the post data.
        var file = Path.Combine(_folder, "old.sqlite");
        using (var connection = new SQLiteConnection(file))
        {
            connection.Execute(@"CREATE TABLE UrlCache (
                Url TEXT NOT NULL,
                PostData BLOB NULL,
                Created DateTime NOT NULL,
                Compression VARCHAR(2) NOT NULL,
                Data BLOB,
                PRIMARY KEY (Url)
                );");
            connection.Execute("INSERT INTO UrlCache (Url, PostData, Created, Compression, Data) VALUES (?, ?, ?, ?, ?)",
                _url, null, DateTime.Now.Ticks, "no", new byte[] { 7 });
        }

        // Act
        var cache = new SqlitePersistentCache("old", TimeSpan.FromDays(1), _folder);

        // Assert: the existing entry is readable and new entries can be added.
        Assert.That(cache.Find(_url, null), Is.EqualTo(new byte[] { 7 }));
        Assert.DoesNotThrow(() => cache.Add(_url, null, [8]));
        Assert.That(cache.Find(_url, null), Is.EqualTo(new byte[] { 8 }));
        Assert.DoesNotThrow(() => cache.Add("https://other.com", [1], [9]));
        Assert.That(cache.Find("https://other.com", [1]), Is.EqualTo(new byte[] { 9 }));
    }

    [Test]
    public void Find_UrlNotFound_WithExpireTime_ReturnsNull()
    {
        // Arrange
        var cache = new SqlitePersistentCache("cache", TimeSpan.FromMinutes(1), _folder);

        // Act
        byte[]? result = [0];
        Assert.DoesNotThrow(() => result = cache.Find(_url, [1]));

        // Assert
        Assert.That(result, Is.Null);
    }

    private int CountUrlCacheRows()
    {
        using var connection = new SQLiteConnection(Path.Combine(_folder, "cache.sqlite"));
        return connection.ExecuteScalar<int>("SELECT COUNT(*) FROM UrlCache");
    }
}
