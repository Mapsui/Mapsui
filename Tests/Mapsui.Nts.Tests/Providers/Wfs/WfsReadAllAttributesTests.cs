// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Mapsui.Fetcher;
using Mapsui.Providers.Wfs;
using NUnit.Framework;

namespace Mapsui.Nts.Tests.Providers.Wfs;

// HttpClientSettings.HttpClient is process-wide, so these tests must not run alongside other tests.
[TestFixture]
[NonParallelizable]
public class WfsReadAllAttributesTests
{
    [TearDown]
    public void TearDown()
    {
        HttpClientSettings.HttpClient = null;
    }

    [Test]
    public async Task ReadAllAttributesStoresEveryPropertyAndTheFeatureIdAsync()
    {
        // Arrange
        using var handler = new FakeWfsServer(FakeWfsServer.DescribeFeatureType);
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        using var provider = await WFSProvider.CreateAsync(FakeWfsServer.CapabilitiesUrl, "GS", "VW_Municipality",
            WFSProvider.WFSVersionEnum.WFS_2_0_0);
        provider.ReadAllAttributes = true;

        // Act
        var features = (await provider.ExecuteIntersectionQueryAsync(null)).ToList();

        // Assert
        Assert.That(features, Has.Count.EqualTo(1));
        var feature = features[0];
        Assert.That(feature["VECLGACode"], Is.EqualTo("522"));
        Assert.That(feature["LGAName"], Is.EqualTo("ALPINE"));
        Assert.That(feature["DisplayName"], Is.EqualTo("Alpine Shire Council"));
        Assert.That(feature["gml_id"], Is.EqualTo("VW_Municipality.fid-1"));
        Assert.That(feature.Fields, Does.Not.Contain("SP_GEOMETRY"));
        Assert.That(handler.GetFeatureBody, Does.Contain("GS:LGAName"));
        Assert.That(handler.GetFeatureBody, Does.Contain("GS:SP_GEOMETRY"));
    }

    [Test]
    public async Task WithoutReadAllAttributesOnlyLabelsAreStoredAsync()
    {
        // This is the 5.x behaviour that ReadAllAttributes leaves unchanged when it is off.

        // Arrange
        using var handler = new FakeWfsServer(FakeWfsServer.DescribeFeatureType);
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        using var provider = await WFSProvider.CreateAsync(FakeWfsServer.CapabilitiesUrl, "GS", "VW_Municipality",
            WFSProvider.WFSVersionEnum.WFS_2_0_0);
        provider.Labels = ["LGAName"];

        // Act
        var features = (await provider.ExecuteIntersectionQueryAsync(null)).ToList();

        // Assert
        Assert.That(features, Has.Count.EqualTo(1));
        Assert.That(features[0].Fields, Is.EqualTo(new[] { "LGAName" }));
        Assert.That(handler.GetFeatureBody, Does.Not.Contain("GS:DisplayName"));
    }

    [Test]
    public async Task ReadAllAttributesThrowsWhenThePropertyNamesAreUnknownAsync()
    {
        // Arrange
        using var handler = new FakeWfsServer(FakeWfsServer.DescribeFeatureTypeWithoutGmlType);
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        using var provider = await WFSProvider.CreateAsync(FakeWfsServer.CapabilitiesUrl, "GS", "VW_Municipality",
            WFSProvider.WFSVersionEnum.WFS_2_0_0);
        provider.ReadAllAttributes = true;

        // Act & Assert
        Assert.That(async () => await provider.ExecuteIntersectionQueryAsync(null),
            Throws.InstanceOf<InvalidOperationException>().With.Message.Contains("Elements"));
    }
}
