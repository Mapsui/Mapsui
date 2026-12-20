using System.Linq;
using System.Threading.Tasks;
using BruTile;
using BruTile.Predefined;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Providers;
using Mapsui.Rendering;
using Mapsui.Rendering.Skia;
using Mapsui.Tiling.Provider;
using NetTopologySuite.Geometries;
using NUnit.Framework;
using SkiaSharp;

namespace Mapsui.Tests.Layers;

[TestFixture]
public class RasterizingTileSourceTests
{
    [Test]
    public async Task GetTileAsync_UsesTheDataSourceSetAfterConstructionAsync()
    {
        // Regression test for https://github.com/Mapsui/Mapsui/issues/2486

        // Arrange
        DefaultRendererFactory.Create = () => new MapRenderer();
        using var layer = new Layer { DataSource = CreatePointProvider(5_000_000, 5_000_000) }; // North-east
        var tileSource = new RasterizingTileSource(layer);
        var schema = new GlobalSphericalMercator();
        var tileInfo = new TileInfo { Index = new TileIndex(0, 0, 0), Extent = schema.Extent };

        // Act
        var tileBefore = await tileSource.GetTileAsync(tileInfo);
        layer.DataSource = CreatePointProvider(-5_000_000, -5_000_000); // South-west
        var tileAfter = await tileSource.GetTileAsync(tileInfo);

        // Assert
        using var bitmapBefore = SKBitmap.Decode(tileBefore);
        using var bitmapAfter = SKBitmap.Decode(tileAfter);
        Assert.Multiple(() =>
        {
            Assert.That(CountDrawnPixels(bitmapBefore, northEast: true), Is.GreaterThan(0), "The first source was not drawn.");
            Assert.That(CountDrawnPixels(bitmapAfter, northEast: true), Is.EqualTo(0), "The replaced source is still drawn.");
            Assert.That(CountDrawnPixels(bitmapAfter, northEast: false), Is.GreaterThan(0), "The new source was not drawn.");
        });
    }

    internal static MemoryProvider CreatePointProvider(double x, double y)
        => new([new GeometryFeature(new Point(x, y))]);

    internal static int CountDrawnPixels(SKBitmap bitmap, bool northEast)
    {
        var half = bitmap.Width / 2;
        var xRange = northEast ? Enumerable.Range(half, half) : Enumerable.Range(0, half);
        var yRange = northEast ? Enumerable.Range(0, half) : Enumerable.Range(half, half);
        return xRange.Sum(x => yRange.Count(y => bitmap.GetPixel(x, y).Alpha != 0));
    }
}
