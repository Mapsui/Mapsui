using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Mapsui.Layers;
using Mapsui.Nts;
using NetTopologySuite.Geometries;
using NUnit.Framework;
namespace Mapsui.Tests.Layers;

[TestFixture]
public class WritableLayerTests
{
    [Test]
    public void DoNotCrashOnNullOrEmptyGeometries()
    {
        // arrange
        using var writableLayer = new WritableLayer();
        writableLayer.Add(new GeometryFeature());
        writableLayer.Add(new GeometryFeature((Point?)null));
        writableLayer.Add(new GeometryFeature((LineString?)null));
        writableLayer.Add(new GeometryFeature((Polygon?)null));
        // act
        var extent = writableLayer.Extent;

        // assert
        Assert.That(extent, Is.Null);
    }

    [Test]
    public async Task GetFeaturesCanBeCopiedWhileFeaturesAreAddedAndRemovedAsync()
    {
        // Copying with ToList or ToArray must not break when another thread adds or removes
        // features at the same time. A copy of the collection itself reads Count first and then
        // copies, so it got a null entry or threw when the count changed in between.

        // Arrange
        using var writableLayer = new WritableLayer();
        writableLayer.AddRange(Enumerable.Range(0, 100).Select(_ => new PointFeature(0, 0)));
        var changingFeatures = Enumerable.Range(0, 100).Select(_ => new PointFeature(0, 0)).ToArray();
        using var cancellation = new CancellationTokenSource();
        var writer = Task.Run(() =>
        {
            while (!cancellation.IsCancellationRequested)
            {
                writableLayer.AddRange(changingFeatures);
                foreach (var feature in changingFeatures)
                    writableLayer.TryRemove(feature);
            }
        });

        // Act
        Exception? exception = null;
        var copyWithNull = false;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            while (stopwatch.Elapsed < TimeSpan.FromSeconds(1) && !copyWithNull)
            {
                copyWithNull = writableLayer.GetFeatures().ToList().Any(f => f is null)
                    || writableLayer.GetFeatures().ToArray().Any(f => f is null);
            }
        }
        catch (Exception e)
        {
            exception = e;
        }
        finally
        {
            await cancellation.CancelAsync();
            await writer;
        }

        // Assert
        Assert.That(exception, Is.Null);
        Assert.That(copyWithNull, Is.False);
    }
}
