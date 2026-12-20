using System.Collections.Concurrent;
using System.Threading.Tasks;
using BruTile;
using BruTile.Cache;
using BruTile.Predefined;
using Mapsui.Layers;
using Mapsui.Providers;
using Mapsui.Rendering;
using Mapsui.Rendering.Skia;
using Mapsui.Tiling.Layers;
using Mapsui.Tiling.Provider;
using NUnit.Framework;
using SkiaSharp;

namespace Mapsui.Tests.Layers;

[TestFixture]
public class RasterizingTileLayerTests
{
    [Test]
    public void SettingTheSourceLayerDataSource_RefreshesTheTiles()
    {
        // Regression test for https://github.com/Mapsui/Mapsui/issues/2486

        // Arrange
        DefaultRendererFactory.Create = () => new MapRenderer();
        using var layer = new Layer { DataSource = new MemoryProvider() };
        using var tileLayer = new RasterizingTileLayer(layer);
        var dataChangedCount = 0;
        var fetchRequestedCount = 0;
        tileLayer.DataChanged += (s, e) => dataChangedCount++;
        tileLayer.FetchRequested += (s, e) => fetchRequestedCount++;

        // Act
        layer.DataSource = new MemoryProvider();

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(dataChangedCount, Is.EqualTo(1), "The tile layer did not report that its data changed.");
            Assert.That(fetchRequestedCount, Is.EqualTo(1), "The tile layer did not request a fetch of new tiles.");
        });
    }

    [Test]
    public async Task SettingTheSourceLayerDataSource_DoesNotUseOldTilesFromThePersistentCacheAsync()
    {
        // Arrange
        DefaultRendererFactory.Create = () => new MapRenderer();
        using var layer = new Layer { DataSource = RasterizingTileSourceTests.CreatePointProvider(5_000_000, 5_000_000) }; // North-east
        using var tileLayer = new RasterizingTileLayer(layer, persistentCache: new DictionaryCache());
        var tileSource = (RasterizingTileSource)tileLayer.TileSource;
        var tileInfo = new TileInfo { Index = new TileIndex(0, 0, 0), Extent = new GlobalSphericalMercator().Extent };
        _ = await tileSource.GetTileAsync(tileInfo); // Stores the tile in the persistent cache.

        // Act
        layer.DataSource = RasterizingTileSourceTests.CreatePointProvider(-5_000_000, -5_000_000); // South-west
        var tileAfter = await tileSource.GetTileAsync(tileInfo);
        var tileAfterFromCache = await tileSource.GetTileAsync(tileInfo);

        // Assert
        using var bitmapAfter = SKBitmap.Decode(tileAfter);
        Assert.Multiple(() =>
        {
            Assert.That(RasterizingTileSourceTests.CountDrawnPixels(bitmapAfter, northEast: true), Is.EqualTo(0), "The old tile from the persistent cache is used.");
            Assert.That(RasterizingTileSourceTests.CountDrawnPixels(bitmapAfter, northEast: false), Is.GreaterThan(0), "The new source was not drawn.");
            Assert.That(tileAfterFromCache, Is.SameAs(tileAfter), "The tile rendered after the change is not served from the persistent cache.");
        });
    }

    private sealed class DictionaryCache : IPersistentCache<byte[]>
    {
        private readonly ConcurrentDictionary<TileIndex, byte[]> _tiles = new();

        public void Add(TileIndex index, byte[] tile) => _tiles.TryAdd(index, tile); // Keeps an existing tile, like some real caches do.
        public void Remove(TileIndex index) => _tiles.TryRemove(index, out _);
        public byte[]? Find(TileIndex index) => _tiles.TryGetValue(index, out var tile) ? tile : null;
    }
}
