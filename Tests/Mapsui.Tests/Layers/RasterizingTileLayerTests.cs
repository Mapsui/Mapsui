using Mapsui.Layers;
using Mapsui.Providers;
using Mapsui.Rendering;
using Mapsui.Rendering.Skia;
using Mapsui.Tiling.Layers;
using NUnit.Framework;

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
}
