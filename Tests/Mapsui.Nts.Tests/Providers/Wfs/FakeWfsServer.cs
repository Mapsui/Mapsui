// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mapsui.Nts.Tests.Providers.Wfs;

/// <summary>
/// Answers WFS 2.0 GetCapabilities, DescribeFeatureType and GetFeature requests with fixed responses for one
/// GeoServer-like feature type, 'GS:VW_Municipality', and records every request.
/// </summary>
internal sealed class FakeWfsServer(string describeFeatureType) : HttpMessageHandler
{
    public const string CapabilitiesUrl = "https://example.com/geoserver/wfs";

    public ConcurrentQueue<string> Requests { get; } = new();

    private readonly ConcurrentQueue<string> _getFeatureBodies = new();

    public string GetFeatureBody => string.Join("\n", _getFeatureBodies);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.ToString();
        Requests.Enqueue($"{request.Method} {url}");
        string response;
        if (url.Contains("REQUEST=GetCapabilities", StringComparison.Ordinal))
            response = Capabilities;
        else if (url.Contains("REQUEST=DescribeFeatureType", StringComparison.Ordinal))
            response = describeFeatureType;
        else
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            _getFeatureBodies.Enqueue(body);
            response = GetFeature;
        }

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(response.TrimStart(), Encoding.UTF8, "text/xml"),
        };
    }

    public const string Capabilities = """
        <?xml version="1.0" encoding="UTF-8"?>
        <wfs:WFS_Capabilities version="2.0.0" xmlns:wfs="http://www.opengis.net/wfs/2.0"
            xmlns:ows="http://www.opengis.net/ows/1.1" xmlns:xlink="http://www.w3.org/1999/xlink">
          <ows:OperationsMetadata>
            <ows:Operation name="DescribeFeatureType">
              <ows:DCP><ows:HTTP><ows:Post xlink:href="https://example.com/geoserver/wfs"/></ows:HTTP></ows:DCP>
            </ows:Operation>
            <ows:Operation name="GetFeature">
              <ows:DCP><ows:HTTP><ows:Post xlink:href="https://example.com/geoserver/wfs"/></ows:HTTP></ows:DCP>
            </ows:Operation>
          </ows:OperationsMetadata>
          <wfs:FeatureTypeList>
            <wfs:FeatureType>
              <wfs:Name>GS:VW_Municipality</wfs:Name>
              <wfs:DefaultCRS>urn:ogc:def:crs:EPSG::3857</wfs:DefaultCRS>
              <ows:WGS84BoundingBox>
                <ows:LowerCorner>140 -39</ows:LowerCorner>
                <ows:UpperCorner>150 -34</ows:UpperCorner>
              </ows:WGS84BoundingBox>
            </wfs:FeatureType>
          </wfs:FeatureTypeList>
        </wfs:WFS_Capabilities>
        """;

    public const string DescribeFeatureType = """
        <?xml version="1.0" encoding="UTF-8"?>
        <xsd:schema xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:gml="http://www.opengis.net/gml/3.2"
            xmlns:GS="http://data.gs" targetNamespace="http://data.gs">
          <xsd:complexType name="VW_MunicipalityType">
            <xsd:complexContent>
              <xsd:extension base="gml:AbstractFeatureType">
                <xsd:sequence>
                  <xsd:element name="VECLGACode" type="xsd:int" minOccurs="0"/>
                  <xsd:element name="LGAName" type="xsd:string" minOccurs="0"/>
                  <xsd:element name="DisplayName" type="xsd:string" minOccurs="0"/>
                  <xsd:element name="SP_GEOMETRY" type="gml:SurfacePropertyType" minOccurs="0"/>
                </xsd:sequence>
              </xsd:extension>
            </xsd:complexContent>
          </xsd:complexType>
          <xsd:element name="VW_Municipality" type="GS:VW_MunicipalityType" substitutionGroup="gml:AbstractFeature"/>
        </xsd:schema>
        """;

    // Without a 'gml:'-typed element the provider finds the geometry another way and does not list the properties.
    public const string DescribeFeatureTypeWithoutGmlType = """
        <?xml version="1.0" encoding="UTF-8"?>
        <xsd:schema xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:gml="http://www.opengis.net/gml/3.2"
            xmlns:GS="http://data.gs" targetNamespace="http://data.gs">
          <xsd:complexType name="VW_MunicipalityType">
            <xsd:sequence>
              <xsd:element name="LGAName" type="xsd:string" minOccurs="0"/>
            </xsd:sequence>
          </xsd:complexType>
          <xsd:element name="VW_Municipality" type="GS:VW_MunicipalityType"/>
        </xsd:schema>
        """;

    // Modelled on a GeoServer response: the attributes come before the geometry.
    public const string GetFeature = """
        <?xml version="1.0" encoding="UTF-8"?>
        <wfs:FeatureCollection xmlns:wfs="http://www.opengis.net/wfs/2.0" xmlns:gml="http://www.opengis.net/gml/3.2"
            xmlns:GS="http://data.gs" numberMatched="1" numberReturned="1">
          <wfs:member>
            <GS:VW_Municipality gml:id="VW_Municipality.fid-1">
              <GS:VECLGACode>522</GS:VECLGACode>
              <GS:LGAName>ALPINE</GS:LGAName>
              <GS:DisplayName>Alpine Shire Council</GS:DisplayName>
              <GS:SP_GEOMETRY>
                <gml:Polygon srsDimension="2" gml:id="VW_Municipality.fid-1.SP_GEOMETRY">
                  <gml:exterior><gml:LinearRing>
                    <gml:posList>0 0 10 0 10 10 0 10 0 0</gml:posList>
                  </gml:LinearRing></gml:exterior>
                </gml:Polygon>
              </GS:SP_GEOMETRY>
            </GS:VW_Municipality>
          </wfs:member>
        </wfs:FeatureCollection>
        """;
}
