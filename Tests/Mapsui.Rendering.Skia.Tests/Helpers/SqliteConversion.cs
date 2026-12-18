// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using BruTile;
using BruTile.Cache;
using BruTile.Web;
using Mapsui.Cache;
using Mapsui.Extensions.Cache;
using Mapsui.Tiling.Layers;

namespace Mapsui.Rendering.Skia.Tests.Helpers;

// One-off: turns the sqlite caches into HttpRecorder recordings, keeping the bytes, so the reference images
// stay the same. Run the regression tests with MAPSUI_CONVERT_SQLITE=1 and MAPSUI_TEST_NETWORK=record.
// The sqlite caches answer as before; every hit is written to the recording of the sample.
internal static class SqliteConversion
{
    private static readonly ConcurrentQueue<(ConvertingCache Cache, TileIndex Index, byte[] Bytes)> _tileHits = new();
    private static readonly ConcurrentQueue<(string Url, byte[]? PostData, byte[] Bytes)> _urlHits = new();

    public static bool IsActive => Environment.GetEnvironmentVariable("MAPSUI_CONVERT_SQLITE") == "1";

    public static void Clear()
    {
        _tileHits.Clear();
        _urlHits.Clear();
    }

    public static void Collect(Map map)
    {
        foreach (var (url, postData, bytes) in _urlHits)
        {
            var key = HttpRecorder.GetKey(postData == null ? "GET" : "POST", new Uri(url), postData);
            HttpRecorder.Add(key, HttpStatusCode.OK, HttpRecorder.SniffContentType(bytes), bytes);
        }

        var tileSources = map.Layers.OfType<TileLayer>().Select(l => l.TileSource).OfType<HttpTileSource>().ToList();
        foreach (var (cache, index, bytes) in _tileHits)
        {
            var tileSource = tileSources.FirstOrDefault(s => ReferenceEquals(s.PersistentCache, cache));
            if (tileSource == null)
            {
                Console.WriteLine($"SqliteConversion: no tile source for a hit on {index.Level}/{index.Col}/{index.Row}");
                continue;
            }

            var extent = TileTransform.TileToWorld(new TileRange(index.Col, index.Row), index.Level, tileSource.Schema);
            var url = tileSource.GetUrl(new TileInfo { Index = index, Extent = extent });
            HttpRecorder.Add(HttpRecorder.GetKey("GET", url, null), HttpStatusCode.OK, HttpRecorder.SniffContentType(bytes), bytes);
        }

        Clear();
    }

    internal sealed class ConvertingCache(SqlitePersistentCache inner) : IPersistentCache<byte[]>, IUrlPersistentCache
    {
        public void Add(TileIndex index, byte[] tile) { }
        public void Remove(TileIndex index) { }

        public byte[]? Find(TileIndex index)
        {
            var bytes = inner.Find(index);
            if (bytes != null)
                _tileHits.Enqueue((this, index, bytes));
            return bytes;
        }

        public void Add(string url, byte[]? postData, byte[] tile) { }
        public void Remove(string url, byte[]? postData) { }

        public byte[]? Find(string url, byte[]? postData)
        {
            var bytes = inner.Find(url, postData);
            if (bytes != null)
                _urlHits.Enqueue((url, postData, bytes));
            return bytes;
        }
    }
}
