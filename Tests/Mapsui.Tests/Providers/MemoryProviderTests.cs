using System;
using System.Linq;
using System.Threading.Tasks;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Providers;
using NUnit.Framework;

namespace Mapsui.Tests.Providers;

[TestFixture]
public class MemoryProviderTests
{
    [Test]
    public void Constructor_Empty_HasNoFeaturesAndNoExtent()
    {
        var provider = new MemoryProvider();

        Assert.That(provider.Features, Is.Empty);
        Assert.That(provider.GetExtent(), Is.Null);
    }

    [Test]
    public void Constructor_SingleFeature_ContainsFeatureAndExtent()
    {
        var feature = new PointFeature(1, 2);
        var provider = new MemoryProvider(feature);

        Assert.That(provider.Features, Has.Count.EqualTo(1));
        Assert.That(provider.Features[0], Is.SameAs(feature));
        Assert.That(provider.GetExtent(), Is.SameAs(feature.Extent));
    }

    [Test]
    public void Constructor_Enumerable_ContainsAllFeaturesAndCombinedExtent()
    {
        var features = new IFeature[] { new PointFeature(1, 2), new PointFeature(10, 20) };
        var provider = new MemoryProvider(features);

        var extent = provider.GetExtent();
        Assert.That(provider.Features, Has.Count.EqualTo(2));
        Assert.That(extent, Is.Not.Null);
        Assert.That(extent!.MinX, Is.EqualTo(1));
        Assert.That(extent.MinY, Is.EqualTo(2));
        Assert.That(extent.MaxX, Is.EqualTo(10));
        Assert.That(extent.MaxY, Is.EqualTo(20));
    }

    [Test]
    public void Add_NewFeature_IncreasesCountAndGrowsExtent()
    {
        var provider = new MemoryProvider(new PointFeature(1, 1));

        provider.Add(new PointFeature(10, 20));

        var extent = provider.GetExtent();
        Assert.That(provider.Features, Has.Count.EqualTo(2));
        Assert.That(extent, Is.Not.Null);
        Assert.That(extent!.MaxX, Is.EqualTo(10));
        Assert.That(extent.MaxY, Is.EqualTo(20));
    }

    [Test]
    public void Add_Null_Throws()
    {
        var provider = new MemoryProvider();

        Assert.Throws<ArgumentNullException>(() => provider.Add(null!));
    }

    [Test]
    public void Remove_ExistingFeature_ReturnsTrueAndRemovesFeature()
    {
        var first = new PointFeature(1, 1);
        var second = new PointFeature(10, 20);
        var provider = new MemoryProvider(new IFeature[] { first, second });

        var removed = provider.Remove(first);

        var extent = provider.GetExtent();
        Assert.That(removed, Is.True);
        Assert.That(provider.Features, Has.Count.EqualTo(1));
        Assert.That(provider.Features[0], Is.SameAs(second));
        Assert.That(extent, Is.SameAs(second.Extent));
    }

    [Test]
    public void Remove_UnknownFeature_ReturnsFalse()
    {
        var provider = new MemoryProvider(new PointFeature(1, 1));

        var removed = provider.Remove(new PointFeature(1, 1));

        Assert.That(removed, Is.False);
        Assert.That(provider.Features, Has.Count.EqualTo(1));
    }

    [Test]
    public void Remove_Null_Throws()
    {
        var provider = new MemoryProvider();

        Assert.Throws<ArgumentNullException>(() => provider.Remove(null!));
    }

    [Test]
    public void Remove_LastFeature_ResetsExtentToNull()
    {
        var feature = new PointFeature(1, 1);
        var provider = new MemoryProvider(feature);

        provider.Remove(feature);

        Assert.That(provider.Features, Is.Empty);
        Assert.That(provider.GetExtent(), Is.Null);
    }

    [Test]
    public void Clear_RemovesAllFeaturesAndResetsExtent()
    {
        var provider = new MemoryProvider(new IFeature[] { new PointFeature(1, 1), new PointFeature(10, 20) });

        provider.Clear();

        Assert.That(provider.Features, Is.Empty);
        Assert.That(provider.GetExtent(), Is.Null);
    }

    [Test]
    public void Features_ReturnsSnapshot_PreviousSnapshotIsNotModifiedByChanges()
    {
        var provider = new MemoryProvider(new PointFeature(1, 1));
        var snapshot = provider.Features;

        provider.Add(new PointFeature(2, 2));
        provider.Clear();

        Assert.That(snapshot, Has.Count.EqualTo(1));
        Assert.That(provider.Features, Is.Empty);
    }

    [Test]
    public async Task GetFeaturesAsync_ReturnsOnlyFeaturesIntersectingExtentAsync()
    {
        var inside = new PointFeature(5, 5);
        var outside = new PointFeature(1000, 1000);
        var provider = new MemoryProvider(new IFeature[] { inside, outside });
        var fetchInfo = new FetchInfo(new MSection(new MRect(0, 0, 10, 10), 1), null, ChangeType.Discrete);

        var features = await provider.GetFeaturesAsync(fetchInfo);

        Assert.That(features, Is.EquivalentTo(new[] { inside }));
    }

    [Test]
    public async Task GetFeaturesAsync_AfterClear_ReturnsEmptyAsync()
    {
        var provider = new MemoryProvider(new PointFeature(5, 5));
        provider.Clear();
        var fetchInfo = new FetchInfo(new MSection(new MRect(0, 0, 10, 10), 1), null, ChangeType.Discrete);

        var features = await provider.GetFeaturesAsync(fetchInfo);

        Assert.That(features, Is.Empty);
    }

    [Test]
    public void TryGet_ExistingValue_ReturnsTrueAndFeature()
    {
        var feature = new PointFeature(1, 2) { ["name"] = "test" };
        var provider = new MemoryProvider(feature);

        var found = provider.TryGet("name", "test", out var result);

        Assert.That(found, Is.True);
        Assert.That(result, Is.SameAs(feature));
    }

    [Test]
    public void TryGet_UnknownOrNullValue_ReturnsFalse()
    {
        var provider = new MemoryProvider(new PointFeature(1, 2));

        Assert.That(provider.TryGet("name", "unknown", out _), Is.False);
        Assert.That(provider.TryGet("name", null, out _), Is.False);
    }

    [Test]
    public async Task Add_ConcurrentCalls_AllFeaturesArePresentAsync()
    {
        var provider = new MemoryProvider();
        const int taskCount = 8;
        const int addsPerTask = 250;

        var tasks = Enumerable.Range(0, taskCount)
            .Select(taskIndex => Task.Run(() =>
            {
                for (var i = 0; i < addsPerTask; i++)
                    provider.Add(new PointFeature(taskIndex * addsPerTask + i, i));
            }))
            .ToArray();
        await Task.WhenAll(tasks);

        Assert.That(provider.Features, Has.Count.EqualTo(taskCount * addsPerTask));
    }

    [Test]
    public async Task Remove_ConcurrentCalls_RemovesFeatureOnlyOnceAsync()
    {
        var feature = new PointFeature(1, 1);
        var provider = new MemoryProvider(feature);
        var results = new bool[16];

        var tasks = Enumerable.Range(0, results.Length)
            .Select(i => Task.Run(() => results[i] = provider.Remove(feature)))
            .ToArray();
        await Task.WhenAll(tasks);

        Assert.That(results.Count(r => r), Is.EqualTo(1));
        Assert.That(provider.Features, Is.Empty);
    }

    [Test]
    public async Task GetFeaturesAsync_ConcurrentWithModifications_DoesNotThrowAsync()
    {
        var provider = new MemoryProvider(
            Enumerable.Range(0, 100).Select(i => (IFeature)new PointFeature(i, i)));
        var fetchInfo = new FetchInfo(new MSection(new MRect(-100, -100, 1000, 1000), 1), null, ChangeType.Discrete);

        var readers = Enumerable.Range(0, 4).Select(taskIndex => Task.Run(async () =>
        {
            for (var i = 0; i < 200; i++)
            {
                var features = await provider.GetFeaturesAsync(fetchInfo);
                Assert.That(features, Is.Not.Null);
                _ = provider.Features.Count;
                _ = provider.GetExtent();
            }
        }));
        var writer = Task.Run(() =>
        {
            for (var i = 0; i < 200; i++)
            {
                var feature = new PointFeature(i, i);
                provider.Add(feature);
                provider.Remove(feature);
            }
        });

        await Task.WhenAll(readers.Append(writer));
    }

    [Test]
    public void AddRange_NewFeatures_AddsAllAndGrowsExtent()
    {
        var provider = new MemoryProvider(new PointFeature(1, 1));

        provider.AddRange(new IFeature[] { new PointFeature(10, 20), new PointFeature(-5, 30) });

        var extent = provider.GetExtent();
        Assert.That(provider.Features, Has.Count.EqualTo(3));
        Assert.That(extent, Is.Not.Null);
        Assert.That(extent!.MinX, Is.EqualTo(-5));
        Assert.That(extent.MaxY, Is.EqualTo(30));
    }

    [Test]
    public void AddRange_EmptyCollection_KeepsProviderUnchanged()
    {
        var provider = new MemoryProvider(new PointFeature(1, 1));
        var snapshot = provider.Features;

        provider.AddRange([]);

        Assert.That(provider.Features, Has.Count.EqualTo(1));
        Assert.That(provider.Features, Is.SameAs(snapshot));
    }

    [Test]
    public void AddRange_Null_Throws()
    {
        var provider = new MemoryProvider();

        Assert.Throws<ArgumentNullException>(() => provider.AddRange(null!));
    }

    [Test]
    public void RemoveRange_GivenFeatures_RemovesThemAndReturnsCount()
    {
        var first = new PointFeature(1, 1);
        var second = new PointFeature(10, 20);
        var third = new PointFeature(100, 200);
        var provider = new MemoryProvider(new IFeature[] { first, second, third });

        var removed = provider.RemoveRange(new IFeature[] { first, third });

        var extent = provider.GetExtent();
        Assert.That(removed, Is.EqualTo(2));
        Assert.That(provider.Features, Has.Count.EqualTo(1));
        Assert.That(provider.Features[0], Is.SameAs(second));
        Assert.That(extent, Is.SameAs(second.Extent));
    }

    [Test]
    public void RemoveRange_UnknownFeatures_ReturnsZeroAndKeepsFeatures()
    {
        var provider = new MemoryProvider(new PointFeature(1, 1));

        var removed = provider.RemoveRange(new IFeature[] { new PointFeature(1, 1), new PointFeature(2, 2) });

        Assert.That(removed, Is.EqualTo(0));
        Assert.That(provider.Features, Has.Count.EqualTo(1));
    }

    [Test]
    public void RemoveRange_Null_Throws()
    {
        var provider = new MemoryProvider();

        Assert.Throws<ArgumentNullException>(() => provider.RemoveRange(null!));
    }

    [Test]
    public async Task AddRange_ConcurrentCalls_AllFeaturesArePresentAsync()
    {
        var provider = new MemoryProvider();
        const int taskCount = 8;
        const int addsPerTask = 250;

        var tasks = Enumerable.Range(0, taskCount)
            .Select(taskIndex => Task.Run(() =>
            {
                var features = Enumerable.Range(0, addsPerTask)
                    .Select(i => (IFeature)new PointFeature(taskIndex * addsPerTask + i, i))
                    .ToArray();
                provider.AddRange(features);
            }))
            .ToArray();
        await Task.WhenAll(tasks);

        Assert.That(provider.Features, Has.Count.EqualTo(taskCount * addsPerTask));
    }

    [Test]
    public void CRS_Default_IsEPSG3857()
    {
        Assert.That(new MemoryProvider().CRS, Is.EqualTo("EPSG:3857"));
    }

    [Test]
    public void Features_DefaultCrs_ReturnsStoredInstances()
    {
        var feature = new PointFeature(1, 1);
        var provider = new MemoryProvider(feature);

        Assert.That(provider.Features[0], Is.SameAs(feature));
    }

    [Test]
    public void Add_WithNonDefaultCrs_StoresConvertedFeatureAndLeavesOriginalUnchanged()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        var feature = new PointFeature(6, 50);

        provider.Add(feature);

        // The conversion must not modify the original feature
        Assert.That(feature.Point.X, Is.EqualTo(6));
        Assert.That(feature.Point.Y, Is.EqualTo(50));

        // Switch to the storage CRS to inspect the stored feature
        provider.CRS = "EPSG:3857";
        var stored = provider.Features.Cast<PointFeature>().Single();
        var (expectedX, expectedY) = SphericalMercator.FromLonLat(6, 50);
        Assert.That(stored.Point.X, Is.EqualTo(expectedX).Within(1e-6));
        Assert.That(stored.Point.Y, Is.EqualTo(expectedY).Within(1e-6));
        Assert.That(stored.Id, Is.EqualTo(feature.Id));
    }

    [Test]
    public async Task GetFeaturesAsync_WithNonDefaultCrs_ReturnsStorageCrsFeaturesAsync()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        provider.Add(new PointFeature(6, 50));
        var fetchInfo = new FetchInfo(
            new MSection(new MRect(-30000000, -30000000, 30000000, 30000000), 1000), null, ChangeType.Discrete);

        var features = (await provider.GetFeaturesAsync(fetchInfo)).Cast<PointFeature>().ToList();

        var (expectedX, expectedY) = SphericalMercator.FromLonLat(6, 50);
        Assert.That(features, Has.Count.EqualTo(1));
        Assert.That(features[0].Point.X, Is.EqualTo(expectedX).Within(1e-6));
        Assert.That(features[0].Point.Y, Is.EqualTo(expectedY).Within(1e-6));
    }

    [Test]
    public void Features_WithNonDefaultCrs_ConvertsBackToProviderCrs()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        var feature = new PointFeature(6, 50) { ["name"] = "test" };
        provider.Add(feature);

        var returned = provider.Features.Cast<PointFeature>().Single();

        Assert.That(returned.Point.X, Is.EqualTo(6).Within(1e-6));
        Assert.That(returned.Point.Y, Is.EqualTo(50).Within(1e-6));
        Assert.That(returned.Id, Is.EqualTo(feature.Id));
        Assert.That(returned, Is.Not.SameAs(feature));
    }

    [Test]
    public void Features_WithNonDefaultCrs_ReturnsCachedConversion()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        provider.Add(new PointFeature(6, 50));

        var first = provider.Features;
        var second = provider.Features;

        Assert.That(second, Is.SameAs(first));
    }

    [Test]
    public void TryGet_WithNonDefaultCrs_ConvertsBackToProviderCrs()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        var feature = new PointFeature(6, 50) { ["name"] = "test" };
        provider.Add(feature);

        var found = provider.TryGet("name", "test", out var result);

        Assert.That(found, Is.True);
        var pointFeature = (PointFeature)result;
        Assert.That(pointFeature.Point.X, Is.EqualTo(6).Within(1e-6));
        Assert.That(pointFeature.Point.Y, Is.EqualTo(50).Within(1e-6));
        Assert.That(result.Id, Is.EqualTo(feature.Id));
    }

    [Test]
    public void GetExtent_WithNonDefaultCrs_ReturnsStorageCrs()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        provider.Add(new PointFeature(6, 50));

        var extent = provider.GetExtent();

        var (expectedX, expectedY) = SphericalMercator.FromLonLat(6, 50);
        Assert.That(extent, Is.Not.Null);
        Assert.That(extent!.MinX, Is.EqualTo(expectedX).Within(1e-6));
        Assert.That(extent.MinY, Is.EqualTo(expectedY).Within(1e-6));
        Assert.That(extent.MaxX, Is.EqualTo(expectedX).Within(1e-6));
        Assert.That(extent.MaxY, Is.EqualTo(expectedY).Within(1e-6));
    }

    [Test]
    public void BoundingBox_WithNonDefaultCrs_ConvertsBackToProviderCrs()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        provider.Add(new PointFeature(6, 50));

        var extent = provider.BoundingBox;

        Assert.That(extent, Is.Not.Null);
        Assert.That(extent!.MinX, Is.EqualTo(6).Within(1e-6));
        Assert.That(extent.MinY, Is.EqualTo(50).Within(1e-6));
        Assert.That(extent.MaxX, Is.EqualTo(6).Within(1e-6));
        Assert.That(extent.MaxY, Is.EqualTo(50).Within(1e-6));
    }

    [Test]
    public void Remove_WithConvertedFeature_RemovesById()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        var first = new PointFeature(6, 50);
        var second = new PointFeature(7, 51);
        provider.AddRange([first, second]);

        var returned = provider.Features.Cast<PointFeature>().ToList();
        var removed = provider.Remove(returned[0]);

        Assert.That(removed, Is.True);
        Assert.That(provider.Features, Has.Count.EqualTo(1));
        Assert.That(provider.Features[0].Id, Is.EqualTo(second.Id));
    }

    [Test]
    public void RemoveRange_WithConvertedFeatures_RemovesById()
    {
        var provider = new MemoryProvider { CRS = "EPSG:4326" };
        var first = new PointFeature(6, 50);
        var second = new PointFeature(7, 51);
        var third = new PointFeature(8, 52);
        provider.AddRange([first, second, third]);

        var returned = provider.Features.Cast<PointFeature>().ToList();
        var removed = provider.RemoveRange([returned[0], returned[2]]);

        Assert.That(removed, Is.EqualTo(2));
        Assert.That(provider.Features, Has.Count.EqualTo(1));
        Assert.That(provider.Features[0].Id, Is.EqualTo(second.Id));
    }
}
