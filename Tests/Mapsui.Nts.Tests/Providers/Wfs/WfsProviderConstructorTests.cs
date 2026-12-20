// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Mapsui.Fetcher;
using Mapsui.Providers.Wfs;
using Mapsui.Providers.Wfs.Utilities;
using NUnit.Framework;

namespace Mapsui.Nts.Tests.Providers.Wfs;

// The constructors that take the metadata, or a cached 'GetCapabilities' response, exist to skip requests.
// Until this fix every one of them threw a NullReferenceException on the first query.
// HttpClientSettings.HttpClient is process-wide, so these tests must not run alongside other tests.
[TestFixture]
[NonParallelizable]
public class WfsProviderConstructorTests
{
    private const string _gml32 = "http://www.opengis.net/gml/3.2";

    [TearDown]
    public void TearDown()
    {
        HttpClientSettings.HttpClient = null;
    }

    [Test]
    public async Task FeatureTypeInfoConstructorOnlyRequestsGetFeatureAsync()
    {
        // Arrange
        using var server = new FakeWfsServer(FakeWfsServer.DescribeFeatureType);
        using var httpClient = new HttpClient(server, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        var featureTypeInfo = new WfsFeatureTypeInfo(FakeWfsServer.CapabilitiesUrl, "GS", "http://data.gs",
            "VW_Municipality", "SP_GEOMETRY", GeometryTypeEnum.PolygonPropertyType, _gml32);
        using var provider = new WFSProvider(featureTypeInfo, WFSProvider.WFSVersionEnum.WFS_2_0_0);
        provider.Labels = ["LGAName"];

        // Act
        var features = (await provider.ExecuteIntersectionQueryAsync(null)).ToList();

        // Assert
        Assert.That(features, Has.Count.EqualTo(1));
        Assert.That(features[0]["LGAName"], Is.EqualTo("ALPINE"));
        Assert.That(server.Requests, Is.EqualTo(new[] { $"POST {FakeWfsServer.CapabilitiesUrl}" }));
        Assert.That(provider.FeatureTypeInfo, Is.SameAs(featureTypeInfo));
    }

    [Test]
    public async Task ServiceUriConstructorOnlyRequestsGetFeatureAsync()
    {
        // Arrange
        using var server = new FakeWfsServer(FakeWfsServer.DescribeFeatureType);
        using var httpClient = new HttpClient(server, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        using var provider = new WFSProvider(FakeWfsServer.CapabilitiesUrl, "GS", "http://data.gs",
            "VW_Municipality", "SP_GEOMETRY", GeometryTypeEnum.PolygonPropertyType, WFSProvider.WFSVersionEnum.WFS_2_0_0);

        // Act
        var features = (await provider.ExecuteIntersectionQueryAsync(null)).ToList();

        // Assert
        Assert.That(features, Has.Count.EqualTo(1));
        Assert.That(server.Requests, Is.EqualTo(new[] { $"POST {FakeWfsServer.CapabilitiesUrl}" }));
    }

    [Test]
    public async Task SettingAPropertyDoesNotMakeTheMetadataConstructorRequestCapabilitiesAsync()
    {
        // Setting Labels, CRS and similar properties marks the provider as needing initialisation again.
        // That must not start a GetCapabilities request when the metadata was supplied.

        // Arrange
        using var server = new FakeWfsServer(FakeWfsServer.DescribeFeatureType);
        using var httpClient = new HttpClient(server, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        using var provider = new WFSProvider(FakeWfsServer.CapabilitiesUrl, "GS", "http://data.gs",
            "VW_Municipality", "SP_GEOMETRY", GeometryTypeEnum.PolygonPropertyType, WFSProvider.WFSVersionEnum.WFS_2_0_0);
        provider.CRS = "EPSG:3857";
        provider.QuickGeometries = true;

        // Act
        await provider.ExecuteIntersectionQueryAsync(null);

        // Assert
        Assert.That(server.Requests.Any(r => r.Contains("GetCapabilities")), Is.False);
    }

    [Test]
    public async Task GetCapabilitiesCacheConstructorSkipsOnlyGetCapabilitiesAsync()
    {
        // Arrange
        using var server = new FakeWfsServer(FakeWfsServer.DescribeFeatureType);
        using var httpClient = new HttpClient(server, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        using var first = await WFSProvider.CreateAsync(FakeWfsServer.CapabilitiesUrl, "GS", "VW_Municipality",
            WFSProvider.WFSVersionEnum.WFS_2_0_0);
        server.Requests.Clear();
        using var provider = new WFSProvider(first.GetCapabilitiesCache!, "GS", "VW_Municipality",
            WFSProvider.WFSVersionEnum.WFS_2_0_0);
        provider.Labels = ["LGAName"];

        // Act
        var features = (await provider.ExecuteIntersectionQueryAsync(null)).ToList();

        // Assert
        Assert.That(features, Has.Count.EqualTo(1));
        Assert.That(features[0]["LGAName"], Is.EqualTo("ALPINE"));
        Assert.That(server.Requests.Any(r => r.Contains("GetCapabilities")), Is.False);
        Assert.That(server.Requests.Any(r => r.Contains("DescribeFeatureType")), Is.True);
    }
}
