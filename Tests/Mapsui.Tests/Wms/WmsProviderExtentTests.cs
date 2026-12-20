using System.Xml;
using Mapsui.Projections;
using Mapsui.Providers.Wms;
using NUnit.Framework;

namespace Mapsui.Tests.Wms;

/// <summary>
/// The capabilities in these tests are reduced versions of what real servers publish, see issue #3265.
/// </summary>
[TestFixture]
internal class WmsProviderExtentTests
{
    private static readonly double _worldMax = SphericalMercator.FromLonLat(180, 0).x;

    [Test]
    public void GetExtent_WhenOnlyTheAddedLayerHasABoxInTheCrs_ShouldReturnThatBox()
    {
        // Arrange: like France IGN and Lazio, the root layer only has a CRS:84 box
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:3857</CRS>
              <BoundingBox CRS="CRS:84" minx="-180" miny="-60" maxx="180" maxy="80"/>
              <Layer>
                <Name>child</Name>
                <BoundingBox CRS="EPSG:3857" minx="1000" miny="2000" maxx="3000" maxy="4000"/>
              </Layer>
            </Layer>
            """);
        provider.CRS = "EPSG:3857";
        provider.AddLayer("child");

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(1000, 2000, 3000, 4000)));
    }

    [Test]
    public void GetExtent_WhenTheLayerHasNoBox_ShouldInheritTheBoxOfTheParent()
    {
        // Arrange
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:3857</CRS>
              <BoundingBox CRS="EPSG:3857" minx="1000" miny="2000" maxx="3000" maxy="4000"/>
              <Layer><Name>child</Name></Layer>
            </Layer>
            """);
        provider.CRS = "EPSG:3857";
        provider.AddLayer("child");

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(1000, 2000, 3000, 4000)));
    }

    [Test]
    public void GetExtent_WhenSeveralLayersAreAdded_ShouldReturnTheUnionOfTheirBoxes()
    {
        // Arrange
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:3857</CRS>
              <Layer><Name>a</Name><BoundingBox CRS="EPSG:3857" minx="0" miny="0" maxx="10" maxy="10"/></Layer>
              <Layer><Name>b</Name><BoundingBox CRS="EPSG:3857" minx="20" miny="-5" maxx="30" maxy="5"/></Layer>
            </Layer>
            """);
        provider.CRS = "EPSG:3857";
        provider.AddLayer("a");
        provider.AddLayer("b");

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(0, -5, 30, 10)));
    }

    [Test]
    public void GetExtent_WhenThereIsOnlyAGeographicBox_ShouldConvertItToWebMercator()
    {
        // Arrange: like Swiss Topo and GEBCO, only an EX_GeographicBoundingBox is usable for EPSG:3857
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:3857</CRS>
              <Layer>
                <Name>child</Name>
                <EX_GeographicBoundingBox>
                  <westBoundLongitude>5</westBoundLongitude>
                  <eastBoundLongitude>11</eastBoundLongitude>
                  <southBoundLatitude>45</southBoundLatitude>
                  <northBoundLatitude>48</northBoundLatitude>
                </EX_GeographicBoundingBox>
                <BoundingBox CRS="EPSG:2056" minx="2400000" miny="1070000" maxx="2900000" maxy="1300000"/>
              </Layer>
            </Layer>
            """);
        provider.CRS = "EPSG:3857";
        provider.AddLayer("child");

        // Act
        var extent = provider.GetExtent();

        // Assert
        var min = SphericalMercator.FromLonLat(5, 45);
        var max = SphericalMercator.FromLonLat(11, 48);
        Assert.That(extent, Is.EqualTo(new MRect(min.x, min.y, max.x, max.y)));
    }

    [Test]
    public void GetExtent_WhenTheBoxUsesAnAliasOfWebMercatorWithoutPrefix_ShouldReturnThatBox()
    {
        // Arrange: like Greece, a WMS 1.1.0 server with a box in SRS "900913"
        var provider = CreateProvider("1.1.1", """
            <Layer>
              <SRS>EPSG:900913</SRS>
              <Layer>
                <Name>child</Name>
                <BoundingBox SRS="900913" minx="1000" miny="2000" maxx="3000" maxy="4000"/>
              </Layer>
            </Layer>
            """);
        provider.CRS = "EPSG:900913";
        provider.AddLayer("child");

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(1000, 2000, 3000, 4000)));
    }

    [Test]
    public void GetExtent_WhenTheBoxIsBeyondTheWebMercatorWorld_ShouldClampIt()
    {
        // Arrange: like Piemonte, whose EPSG:3857 box runs to latitude ±90
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:3857</CRS>
              <BoundingBox CRS="EPSG:3857" minx="-30000000" miny="-147730763" maxx="30000000" maxy="147730758"/>
            </Layer>
            """);
        provider.CRS = "EPSG:3857";

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(-_worldMax, -_worldMax, _worldMax, _worldMax)));
    }

    [Test]
    public void Constructor_WhenALayerHasAnEmptyBox_ShouldSkipThatBox()
    {
        // Arrange & Act: like Veneto, where GeoServer publishes the empty envelope 0,0,-1,-1
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:3857</CRS>
              <Layer>
                <Name>child</Name>
                <BoundingBox CRS="CRS:84" minx="0.0" miny="0.0" maxx="-1.0" maxy="-1.0"/>
                <BoundingBox CRS="EPSG:3857" minx="1000" miny="2000" maxx="3000" maxy="4000"/>
              </Layer>
            </Layer>
            """);
        provider.CRS = "EPSG:3857";
        provider.AddLayer("child");

        // Assert
        Assert.That(provider.GetLayer("child").BoundingBoxes.ContainsKey("CRS:84"), Is.False);
        Assert.That(provider.GetExtent(), Is.EqualTo(new MRect(1000, 2000, 3000, 4000)));
    }

    [Test]
    public void GetExtent_WhenTheCrsHasLatLonAxisOrderInWms130_ShouldSwapTheAxes()
    {
        // Arrange
        var provider = CreateProvider("1.3.0", """
            <Layer>
              <CRS>EPSG:4326</CRS>
              <BoundingBox CRS="EPSG:4326" minx="45" miny="5" maxx="48" maxy="11"/>
            </Layer>
            """);
        provider.CRS = "EPSG:4326";

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(5, 45, 11, 48)));
    }

    [Test]
    public void GetExtent_WhenTheCrsHasLatLonAxisOrderInWms111_ShouldNotSwapTheAxes()
    {
        // Arrange: before WMS 1.3.0 the box is always in x,y order
        var provider = CreateProvider("1.1.1", """
            <Layer>
              <SRS>EPSG:4326</SRS>
              <BoundingBox SRS="EPSG:4326" minx="5" miny="45" maxx="11" maxy="48"/>
            </Layer>
            """);
        provider.CRS = "EPSG:4326";

        // Act
        var extent = provider.GetExtent();

        // Assert
        Assert.That(extent, Is.EqualTo(new MRect(5, 45, 11, 48)));
    }

    [Test]
    public void AxisOrder_WhenSetOnOneProvider_ShouldNotChangeAnotherProvider()
    {
        // Arrange
        const string layers = """<Layer><CRS>EPSG:3857</CRS></Layer>""";
        var first = CreateProvider("1.3.0", layers);
        var second = CreateProvider("1.3.0", layers);
        second.CRS = "EPSG:3857";

        // Act
        first.AxisOrder = [1, 0];

        // Assert
        Assert.That(second.AxisOrder, Is.EqualTo(new[] { 0, 1 }));
    }

    private static WmsProvider CreateProvider(string version, string layers)
    {
        var ns = version == "1.3.0" ? " xmlns=\"http://www.opengis.net/wms\"" : "";
        var root = version == "1.3.0" ? "WMS_Capabilities" : "WMT_MS_Capabilities";
        var xml = $"""
            <{root} version="{version}"{ns} xmlns:xlink="http://www.w3.org/1999/xlink">
              <Service><Name>WMS</Name><Title>Test</Title></Service>
              <Capability>
                <Request>
                  <GetMap>
                    <Format>image/png</Format>
                    <DCPType><HTTP><Get><OnlineResource xlink:href="https://example.com/wms?"/></Get></HTTP></DCPType>
                  </GetMap>
                </Request>
                {layers}
              </Capability>
            </{root}>
            """;
        var capabilities = new XmlDocument { XmlResolver = null };
        capabilities.LoadXml(xml);
        return new WmsProvider(capabilities);
    }
}
