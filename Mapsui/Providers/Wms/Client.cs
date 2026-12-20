using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Mapsui.Cache;
using Mapsui.Extensions;
using Mapsui.Fetcher;
using Mapsui.Logging;
using Mapsui.Styles;

namespace Mapsui.Providers.Wms;

/// <summary>
/// Class for requesting and parsing a WMS servers capabilities
/// </summary>
[Serializable]
public class Client
{
    private XmlNode? _vendorSpecificCapabilities;
    private XmlNamespaceManager? _nsmgr;

    /// <summary>
    /// Structure for storing information about a WMS Layer Style
    /// </summary>
    public struct WmsLayerStyle
    {
        /// <summary>
        /// Abstract
        /// </summary>
        public string? Abstract;

        /// <summary>
        /// Legend
        /// </summary>
        public WmsStyleLegend LegendUrl;

        /// <summary>
        /// Name
        /// </summary>
        public string? Name;

        /// <summary>
        /// Style Sheet Url
        /// </summary>
        public WmsOnlineResource StyleSheetUrl;

        /// <summary>
        /// Title
        /// </summary>
        public string? Title;
    }



    /// <summary>
    /// Structure for storing info on an Online Resource
    /// </summary>
    public struct WmsOnlineResource
    {
        /// <summary>
        /// URI of online resource
        /// </summary>
        public string? OnlineResource;

        /// <summary>
        /// Type of online resource (Ex. request method 'Get' or 'Post')
        /// </summary>
        public string? Type;
    }



    /// <summary>
    /// Structure for holding information about a WMS Layer 
    /// </summary>
    public struct WmsServerLayer
    {
        /// <summary>
        /// Abstract
        /// </summary>
        public string? Abstract;

        /// <summary>
        /// Collection of child layers
        /// </summary>
        public WmsServerLayer[] ChildLayers;

        /// <summary>
        /// Coordinate Reference Systems supported by layer
        /// </summary>
        public string[] CRS;

        /// <summary>
        /// Coordinate Reference Systems supported by layer
        /// </summary>
        public IDictionary<string, MRect> BoundingBoxes;

        /// <summary>
        /// Keywords
        /// </summary>
        public string[] Keywords;

        /// <summary>
        /// Extent of this layer in longitude/latitude coordinates, from the LatLonBoundingBox (WMS 1.1.x)
        /// or EX_GeographicBoundingBox (WMS 1.3.0). Null if the capabilities do not specify it.
        /// </summary>
        public MRect LatLonBoundingBox;

        /// <summary>
        /// Unique name of this layer used for requesting layer
        /// </summary>
        public string? Name;

        /// <summary>
        /// Specifies whether this layer is queryable using GetFeatureInfo requests
        /// </summary>
        public bool Queryable;

        /// <summary>
        /// List of styles supported by layer
        /// </summary>
        public WmsLayerStyle[] Style;

        /// <summary>
        /// Layer title
        /// </summary>
        public string? Title;
    }



    /// <summary>
    /// Structure for storing WMS Legend information
    /// </summary>
    public struct WmsStyleLegend
    {
        /// <summary>
        /// Online resource for legend style 
        /// </summary>
        public WmsOnlineResource OnlineResource;

        /// <summary>
        /// Size of legend
        /// </summary>
        public Size Size;
    }



    private readonly Func<string, Task<byte[]>> _getBytesAsync;
    private string[]? _exceptionFormats;
    private Capabilities.WmsServiceDescription _serviceDescription;
    private readonly IUrlPersistentCache? _persistentCache;
    private Collection<string>? _getFeatureInfoOutputFormats;
    private Collection<string>? _getMapOutputFormats;
    private WmsOnlineResource[]? _getFeatureInfoRequests;
    private string _wmsVersion = "1.0.0"; // set default value
    private WmsServerLayer _layer;
    private readonly string? _userAgent;
    private Dictionary<string, string>? _httpHeaders;

    /// <summary>
    /// Gets the service description
    /// </summary>
    public Capabilities.WmsServiceDescription ServiceDescription => _serviceDescription;

    /// <summary>
    /// Gets the version of the WMS server (ex. "1.3.0")
    /// </summary>
    public string WmsVersion => _wmsVersion;

    /// <summary>
    /// Gets a list of available image mime type formats
    /// </summary>
    public Collection<string>? GetMapOutputFormats => _getMapOutputFormats;

    /// <summary>
    /// Gets a list of available feature info mime type formats
    /// </summary>
    public Collection<string>? GetFeatureInfoOutputFormats => _getFeatureInfoOutputFormats;

    /// <summary>
    /// Gets additional HTTP headers to be sent with each request.
    /// </summary>
    public Dictionary<string, string>? HttpHeaders => _httpHeaders;

    /// <summary>
    /// Gets a list of available exception mime type formats
    /// </summary>
    public string[]? ExceptionFormats => _exceptionFormats;

    /// <summary>
    /// Gets the available GetMap request methods and Online Resource URI
    /// </summary>
    public WmsOnlineResource[]? GetMapRequests { get; private set; }

    /// <summary>
    /// Gets the available GetMap request methods and Online Resource URI
    /// </summary>
    public WmsOnlineResource[]? GetFeatureInfoRequests => _getFeatureInfoRequests;

    /// <summary>
    /// Gets the hierarchical layer structure
    /// </summary>
    public WmsServerLayer Layer => _layer;

    /// <summary>
    /// Initializes WMS server and parses the Capabilities request
    /// </summary>
    /// <param name="url">URL of wms server</param>
    /// <param name="wmsVersion">WMS version number, null to get the default from service</param>
    /// <param name="getBytesAsync">Download method, leave null for default</param>
    /// <param name="persistentCache">persistent Cache</param>
    /// <param name="userAgent">user Agent</param>
    /// <param name="httpHeaders">Additional HTTP headers to be sent with each request</param>
    public static async Task<Client> CreateAsync(string url, string? wmsVersion = null, Func<string, Task<byte[]>>? getBytesAsync = null, IUrlPersistentCache? persistentCache = null, string? userAgent = null, Dictionary<string, string>? httpHeaders = null)
    {
        var client = new Client(getBytesAsync, persistentCache, userAgent, httpHeaders);

        var strReq = new StringBuilder(url);
        if (!url.Contains('?'))
            strReq.Append('?');
        if (!strReq.ToString().EndsWith('&') && !strReq.ToString().EndsWith('?'))
            strReq.Append('&');
        if (!url.Contains("service=wms", StringComparison.OrdinalIgnoreCase))
            strReq.AppendFormat("SERVICE=WMS&");
        if (!url.Contains("request=getcapabilities", StringComparison.OrdinalIgnoreCase))
            strReq.AppendFormat("REQUEST=GetCapabilities&");
        if (!url.Contains("version=", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(wmsVersion))
            strReq.AppendFormat("VERSION={0}&", wmsVersion);
        var xml = await client.GetRemoteXmlAsync(strReq.ToString().TrimEnd('&'));
        client.ParseCapabilities(xml);
        return client;
    }

    /// <summary>
    /// Initializes WMS server and parses the Capabilities request
    /// </summary>
    /// <param name="getBytesAsync">Download method, leave null for default</param>
    /// <param name="persistentCache">persistent Cache</param>
    /// <param name="httpHeaders">Additional HTTP headers to be sent with each request</param>
    private Client(Func<string, Task<byte[]>>? getBytesAsync = null, IUrlPersistentCache? persistentCache = null, string? userAgent = null, Dictionary<string, string>? httpHeaders = null)
    {
        _httpHeaders = httpHeaders;
        _userAgent = userAgent;
        _persistentCache = persistentCache;
        _getBytesAsync = InitializeGetBytesAsyncMethod(getBytesAsync);
    }

    public Client(XmlDocument capabilitiesXmlDocument, Func<string, Task<byte[]>>? getBytesAsync = null, string? userAgent = null)
    {
        _userAgent = userAgent;
        _getBytesAsync = InitializeGetBytesAsyncMethod(getBytesAsync);
        _nsmgr = new XmlNamespaceManager(capabilitiesXmlDocument.NameTable);
        ParseCapabilities(capabilitiesXmlDocument);
    }

    private Func<string, Task<byte[]>> InitializeGetBytesAsyncMethod(Func<string, Task<byte[]>>? getBytesAsync)
    {
        return getBytesAsync ?? GetBytesAsync;
    }

    private async Task<byte[]> GetBytesAsync(string url)
    {
        var result = _persistentCache?.Find(url);
        if (result == null && SharedHttpClient.Client is { } sharedClient)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            using var response = await SharedHttpClient.SendAsync(sharedClient, request,
                headers: _httpHeaders, userAgent: _userAgent ?? "If you use BruTile please specify a user-agent specific to your app").ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Unexpected response code: {response.StatusCode}");
            }

            result = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            _persistentCache?.Add(url, result);
        }
        else if (result == null)
        {
            var handler = new HttpClientHandler();
            using var client = new HttpClient(handler);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(_userAgent ?? "If you use BruTile please specify a user-agent specific to your app");

            if (_httpHeaders != null)
            {
                foreach (var httpHeader in _httpHeaders)
                {
                    client.DefaultRequestHeaders.Add(httpHeader.Key, httpHeader.Value);
                }
            }

            using var response = await client.GetAsync(url).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"Unexpected response code: {response.StatusCode}");
            }

            await using var readAsStreamAsync = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            result = readAsStreamAsync.ToBytes();
            _persistentCache?.Add(url, result);
        }

        return result;
    }

    /// <summary>
    /// Exposes the capabilities' VendorSpecificCapabilities as XmlNode object. External modules 
    /// could use this to parse the vendor specific capabilities for their specific purpose.
    /// </summary>
    public XmlNode? VendorSpecificCapabilities => _vendorSpecificCapabilities;

    /// <summary>
    /// Downloads service description from WMS service
    /// </summary>
    /// <returns>XmlDocument from Url. Null if Url is empty or improper XmlDocument</returns>
    private async Task<XmlDocument> GetRemoteXmlAsync(string url)
    {
        try
        {
            var doc = new XmlDocument { XmlResolver = null };

            var bytes = await _getBytesAsync(url);
            using var memoryStream = new MemoryStream(bytes);
            using var xmlReader = new XmlTextReader(memoryStream) { XmlResolver = null };
            doc.Load(xmlReader);

            _nsmgr = new XmlNamespaceManager(doc.NameTable);
            return doc;
        }
        catch (Exception ex)
        {
            var message = "Could not download capabilities";
            Logger.Log(LogLevel.Warning, message, ex);
            throw new ApplicationException(message, ex);
        }
    }

    /// <summary>
    /// Parses a service description and stores the data in the ServiceDescription property
    /// </summary>
    /// <param name="doc">XmlDocument containing a valid Service Description</param>
    private void ParseCapabilities(XmlDocument doc)
    {
        if (doc.DocumentElement?.Attributes["version"] != null)
        {
            _wmsVersion = doc.DocumentElement.Attributes?["version"]?.Value ?? string.Empty;
            if (_wmsVersion != "1.0.0" && _wmsVersion != "1.1.0" && _wmsVersion != "1.1.1" && _wmsVersion != "1.3.0")
                throw new ApplicationException("WMS Version " + _wmsVersion + " not supported");

            if (_nsmgr != null)
            {
                _nsmgr.AddNamespace(string.Empty, "http://www.opengis.net/wms");
                _nsmgr.AddNamespace("sm", _wmsVersion == "1.3.0" ? "http://www.opengis.net/wms" : "");
                _nsmgr.AddNamespace("xlink", "http://www.w3.org/1999/xlink");
                _nsmgr.AddNamespace("xsi", "http://www.w3.org/2001/XMLSchema-instance");
            }
        }
        else
            throw new ApplicationException("No service version number found!");

        if (_nsmgr == null)
            throw new ApplicationException("No service tag found!");

        var xnService = doc.DocumentElement.SelectSingleNode("sm:Service", _nsmgr);
        var xnCapability = doc.DocumentElement.SelectSingleNode("sm:Capability", _nsmgr);
        if (xnService != null)
            ParseServiceDescription(xnService, _nsmgr);
        else
            throw new ApplicationException("No service tag found!");

        if (xnCapability != null)
            ParseCapability(xnCapability, _nsmgr);
        else
            throw new ApplicationException("No capability tag found!");
    }

    /// <summary>
    /// Parses service description node
    /// </summary>
    /// <param name="xnlServiceDescription"></param>
    /// <param name="nsmgr">Namespace Manager</param>
    private void ParseServiceDescription(XmlNode xnlServiceDescription, XmlNamespaceManager nsmgr)
    {
        var node = xnlServiceDescription.SelectSingleNode("sm:Title", nsmgr);
        _serviceDescription.Title = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:OnlineResource/@xlink:href", nsmgr);
        _serviceDescription.OnlineResource = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:Abstract", nsmgr);
        _serviceDescription.Abstract = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:Fees", nsmgr);
        _serviceDescription.Fees = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:AccessConstraints", nsmgr);
        _serviceDescription.AccessConstraints = node?.InnerText;

        using var xnlKeywords = xnlServiceDescription.SelectNodes("sm:KeywordList/sm:Keyword", nsmgr);
        if (xnlKeywords != null)
        {
            _serviceDescription.Keywords = new string[xnlKeywords.Count];
            for (var i = 0; i < xnlKeywords.Count; i++)
                _serviceDescription.Keywords[i] = xnlKeywords[i]?.InnerText ?? string.Empty;
        }
        //Contact information
        _serviceDescription.ContactInformation = new Capabilities.WmsContactInformation();
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactAddress/sm:Address", nsmgr);
        _serviceDescription.ContactInformation.Address.Address = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactAddress/sm:AddressType", nsmgr);
        _serviceDescription.ContactInformation.Address.AddressType = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactAddress/sm:City", nsmgr);
        _serviceDescription.ContactInformation.Address.City = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactAddress/sm:Country", nsmgr);
        _serviceDescription.ContactInformation.Address.Country = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactAddress/sm:PostCode", nsmgr);
        _serviceDescription.ContactInformation.Address.PostCode = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:StateOrProvince", nsmgr);
        _serviceDescription.ContactInformation.Address.StateOrProvince = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactElectronicMailAddress", nsmgr);
        _serviceDescription.ContactInformation.ElectronicMailAddress = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactFacsimileTelephone", nsmgr);
        _serviceDescription.ContactInformation.FacsimileTelephone = node?.InnerText;
        node =
            xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactPersonPrimary/sm:ContactOrganization", nsmgr);
        _serviceDescription.ContactInformation.PersonPrimary.Organisation = node?.InnerText;
        node =
            xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactPersonPrimary/sm:ContactPerson", nsmgr);
        _serviceDescription.ContactInformation.PersonPrimary.Person = node?.InnerText;
        node = xnlServiceDescription.SelectSingleNode("sm:ContactInformation/sm:ContactVoiceTelephone", nsmgr);
        _serviceDescription.ContactInformation.VoiceTelephone = node?.InnerText;
    }

    /// <summary>
    /// Parses capability node
    /// </summary>
    /// <param name="xnCapability"></param>
    /// <param name="nsmgr">NameSpace Manager</param>
    private void ParseCapability(XmlNode xnCapability, XmlNamespaceManager nsmgr)
    {
        var xnRequest = xnCapability.SelectSingleNode("sm:Request", nsmgr)
            ?? throw new Exception("Request parameter not specified in Service Description");

        ParseRequest(xnRequest);

        // Workaround for some WMS servers that have returning more than one root layer
        using var layerNodes = xnCapability.SelectNodes("sm:Layer", nsmgr);
        if (layerNodes != null && layerNodes.Count > 1)
        {
            var layers = new List<WmsServerLayer>();
            foreach (XmlNode l in layerNodes)
            {
                layers.Add(ParseLayer(l));
            }

            var rootLayer = layers[0];
            rootLayer.Name = "__auto_generated_root_layer__";
            rootLayer.Title = "";
            rootLayer.ChildLayers = layers.ToArray();
            _layer = rootLayer;
        }
        else
        {
            var xnLayer = xnCapability.SelectSingleNode("sm:Layer", nsmgr)
                ?? throw new Exception("No layer tag found in Service Description");
            _layer = ParseLayer(xnLayer);
        }

        var xnException = xnCapability.SelectSingleNode("sm:Exception", nsmgr);
        if (xnException != null)
            ParseExceptions(xnException, nsmgr);

        _vendorSpecificCapabilities = xnCapability.SelectSingleNode("sm:VendorSpecificCapabilities", nsmgr);
    }

    /// <summary>
    /// Parses valid exceptions
    /// </summary>
    /// <param name="xnlExceptionNode"></param>
    /// <param name="nsmgr">Namespace Manager</param>
    private void ParseExceptions(XmlNode xnlExceptionNode, XmlNamespaceManager nsmgr)
    {
        using var xnlFormats = xnlExceptionNode.SelectNodes("sm:Format", nsmgr);
        if (xnlFormats != null)
        {
            _exceptionFormats = new string[xnlFormats.Count];
            for (var i = 0; i < xnlFormats.Count; i++)
            {
                _exceptionFormats[i] = xnlFormats[i]?.InnerText ?? String.Empty;
            }
        }
    }

    /// <summary>
    /// Parses request node
    /// </summary>
    /// <param name="xmlRequestNode"></param>
    private void ParseRequest(XmlNode xmlRequestNode)
    {
        if (_nsmgr == null)
            return;

        var xnGetMap = xmlRequestNode.SelectSingleNode("sm:GetMap", _nsmgr);
        ParseGetMapRequest(xnGetMap);

        var xnGetFeatureInfo = xmlRequestNode.SelectSingleNode("sm:GetFeatureInfo", _nsmgr);
        if (xnGetFeatureInfo == null)
            return;

        ParseGetFeatureInfo(xnGetFeatureInfo);
    }

    private void ParseGetFeatureInfo(XmlNode getFeatureInfoRequestNodes)
    {
        if (_nsmgr == null)
            return;

        var xnlHttp = getFeatureInfoRequestNodes.SelectSingleNode("sm:DCPType/sm:HTTP", _nsmgr);
        if (xnlHttp != null && xnlHttp.HasChildNodes)
        {
            _getFeatureInfoRequests = new WmsOnlineResource[xnlHttp.ChildNodes.Count];
            for (var i = 0; i < xnlHttp.ChildNodes.Count; i++)
            {
                var wor = new WmsOnlineResource
                {
                    Type = xnlHttp.ChildNodes[i]?.Name,
                    OnlineResource = xnlHttp.ChildNodes[i]?.SelectSingleNode("sm:OnlineResource", _nsmgr)?.
                        Attributes?["xlink:href"]?.InnerText
                };
                _getFeatureInfoRequests[i] = wor;
            }
        }
        using var xnlFormats = getFeatureInfoRequestNodes.SelectNodes("sm:Format", _nsmgr);
        if (xnlFormats != null)
        {
            _getFeatureInfoOutputFormats = [];
            for (var i = 0; i < xnlFormats.Count; i++)
                _getFeatureInfoOutputFormats.Add(xnlFormats[i]?.InnerText ?? string.Empty);
        }
    }

    /// <summary>
    /// Parses GetMap request nodes
    /// </summary>
    /// <param name="getMapRequestNodes"></param>
    private void ParseGetMapRequest(XmlNode? getMapRequestNodes)
    {
        if (_nsmgr == null)
            return;

        var xnlHttp = getMapRequestNodes?.SelectSingleNode("sm:DCPType/sm:HTTP", _nsmgr);
        if (xnlHttp != null && xnlHttp.HasChildNodes)
        {
            GetMapRequests = new WmsOnlineResource[xnlHttp.ChildNodes.Count];
            for (var i = 0; i < xnlHttp.ChildNodes.Count; i++)
            {
                var wor = new WmsOnlineResource
                {
                    Type = xnlHttp.ChildNodes[i]?.Name,
                    OnlineResource = xnlHttp.ChildNodes[i]?.SelectSingleNode("sm:OnlineResource", _nsmgr)?
                        .Attributes?["xlink:href"]?.InnerText
                };
                GetMapRequests[i] = wor;
            }
        }

        using var xnlFormats = getMapRequestNodes?.SelectNodes("sm:Format", _nsmgr);
        if (xnlFormats != null)
        {
            _getMapOutputFormats = [];
            for (var i = 0; i < xnlFormats.Count; i++)
                _getMapOutputFormats.Add(xnlFormats[i]?.InnerText ?? string.Empty);
        }
    }

    /// <summary>
    /// Iterates through the layer nodes recursively
    /// </summary>
    /// <param name="xmlLayer"></param>
    /// <returns></returns>
    private WmsServerLayer ParseLayer(XmlNode? xmlLayer)
    {
        var wmsServerLayer = new WmsServerLayer();
        if (xmlLayer == null || _nsmgr == null)
            return wmsServerLayer;

        var node = xmlLayer.SelectSingleNode("sm:Name", _nsmgr);
        wmsServerLayer.Name = node?.InnerText;
        node = xmlLayer.SelectSingleNode("sm:Title", _nsmgr);
        wmsServerLayer.Title = node?.InnerText;
        node = xmlLayer.SelectSingleNode("sm:Abstract", _nsmgr);
        wmsServerLayer.Abstract = node?.InnerText;
        if (xmlLayer.Attributes != null)
        {
            var attr = xmlLayer.Attributes["queryable"];
            wmsServerLayer.Queryable = attr != null && attr.InnerText == "1";
        }

        using var xnlKeywords = xmlLayer.SelectNodes("sm:KeywordList/sm:Keyword", _nsmgr);
        if (xnlKeywords != null)
        {
            wmsServerLayer.Keywords = new string[xnlKeywords.Count];
            for (var i = 0; i < xnlKeywords.Count; i++)
                wmsServerLayer.Keywords[i] = xnlKeywords[i]?.InnerText ?? string.Empty;
        }

        wmsServerLayer.CRS = ParseCrsNode(xmlLayer);

        using var xnlBoundingBox = xmlLayer.SelectNodes("sm:BoundingBox", _nsmgr);
        if (xnlBoundingBox != null)
        {
            wmsServerLayer.BoundingBoxes = new Dictionary<string, MRect>();
            for (var i = 0; i < xnlBoundingBox.Count; i++)
            {
                var xmlAttributeCollection = xnlBoundingBox[i]?.Attributes;
                if (xmlAttributeCollection != null)
                {
                    var crs = (xmlAttributeCollection["CRS"] ?? xmlAttributeCollection["SRS"])?.Value;
                    // Servers publish invalid boxes, such as GeoServer's empty envelope 0,0,-1,-1.
                    // Skip those instead of failing the whole capabilities document.
                    if (crs != null && TryParseRect(
                            xmlAttributeCollection["minx"]?.Value, xmlAttributeCollection["miny"]?.Value,
                            xmlAttributeCollection["maxx"]?.Value, xmlAttributeCollection["maxy"]?.Value, out var rect))
                    {
                        wmsServerLayer.BoundingBoxes[crs] = rect;
                    }
                }
            }
        }

        using var xnlStyle = xmlLayer.SelectNodes("sm:Style", _nsmgr);
        if (xnlStyle != null)
        {
            wmsServerLayer.Style = new WmsLayerStyle[xnlStyle.Count];
            for (var i = 0; i < xnlStyle.Count; i++)
            {
                node = xnlStyle[i]?.SelectSingleNode("sm:Name", _nsmgr);
                wmsServerLayer.Style[i].Name = node?.InnerText;
                node = xnlStyle[i]?.SelectSingleNode("sm:Title", _nsmgr);
                wmsServerLayer.Style[i].Title = node?.InnerText;
                node = xnlStyle[i]?.SelectSingleNode("sm:Abstract", _nsmgr);
                wmsServerLayer.Style[i].Abstract = node?.InnerText;
                node = xnlStyle[i]?.SelectSingleNode("sm:LegendURL", _nsmgr) ??
                       xnlStyle[i]?.SelectSingleNode("sm:LegendUrl", _nsmgr);
                if (node != null)
                {
                    wmsServerLayer.Style[i].LegendUrl = new WmsStyleLegend();

                    if (node.Attributes?["width"]?.InnerText != null && node.Attributes["height"]?.InnerText != null)
                    {
                        wmsServerLayer.Style[i].LegendUrl.Size = new Size { Width = int.Parse(node.Attributes["width"]?.InnerText ?? "0"), Height = int.Parse(node.Attributes["height"]?.InnerText ?? "0") };
                    }

                    wmsServerLayer.Style[i].LegendUrl.OnlineResource.OnlineResource = node.SelectSingleNode("sm:OnlineResource", _nsmgr)?.Attributes?["xlink:href"]?.InnerText;
                    wmsServerLayer.Style[i].LegendUrl.OnlineResource.Type =
                        node.SelectSingleNode("sm:Format", _nsmgr)?.InnerText;
                }
                node = xnlStyle[i]?.SelectSingleNode("sm:StyleSheetURL", _nsmgr);
                if (node != null)
                {
                    wmsServerLayer.Style[i].StyleSheetUrl = new WmsOnlineResource
                    {
                        OnlineResource =
                        node.SelectSingleNode("sm:OnlineResource", _nsmgr)?.Attributes?["xlink:href"]?.InnerText
                    };
                }
            }
        }
        using var xnlLayers = xmlLayer.SelectNodes("sm:Layer", _nsmgr);
        if (xnlLayers != null)
        {
            wmsServerLayer.ChildLayers = new WmsServerLayer[xnlLayers.Count];
            for (var i = 0; i < xnlLayers.Count; i++)
                wmsServerLayer.ChildLayers[i] = ParseLayer(xnlLayers[i]);
        }
        node = xmlLayer.SelectSingleNode("sm:LatLonBoundingBox", _nsmgr); // WMS 1.1.x
        if (node?.Attributes != null)
        {
            if (TryParseRect(node.Attributes["minx"]?.Value, node.Attributes["miny"]?.Value,
                    node.Attributes["maxx"]?.Value, node.Attributes["maxy"]?.Value, out var latLonRect))
                wmsServerLayer.LatLonBoundingBox = latLonRect;
        }
        else
        {
            node = xmlLayer.SelectSingleNode("sm:EX_GeographicBoundingBox", _nsmgr); // WMS 1.3.0
            if (node != null && TryParseRect(
                    node.SelectSingleNode("sm:westBoundLongitude", _nsmgr)?.InnerText,
                    node.SelectSingleNode("sm:southBoundLatitude", _nsmgr)?.InnerText,
                    node.SelectSingleNode("sm:eastBoundLongitude", _nsmgr)?.InnerText,
                    node.SelectSingleNode("sm:northBoundLatitude", _nsmgr)?.InnerText, out var geographicRect))
                wmsServerLayer.LatLonBoundingBox = geographicRect;
        }
        return wmsServerLayer;
    }

    private static bool TryParseRect(string? minX, string? minY, string? maxX, string? maxY, [NotNullWhen(true)] out MRect? rect)
    {
        rect = null;
        if (!double.TryParse(minX, NumberStyles.Float, CultureInfo.InvariantCulture, out var x1) ||
            !double.TryParse(minY, NumberStyles.Float, CultureInfo.InvariantCulture, out var y1) ||
            !double.TryParse(maxX, NumberStyles.Float, CultureInfo.InvariantCulture, out var x2) ||
            !double.TryParse(maxY, NumberStyles.Float, CultureInfo.InvariantCulture, out var y2))
            return false;
        if (x1 > x2 || y1 > y2)
            return false;
        rect = new MRect(x1, y1, x2, y2);
        return true;
    }

    private string[] ParseCrsNode(XmlNode xmlLayer)
    {
        var crsList = new List<string>();

        if (_nsmgr == null)
            return crsList.ToArray();

        using var xnlSrs = xmlLayer.SelectNodes("sm:SRS", _nsmgr);
        if (xnlSrs != null)
        {
            for (var i = 0; i < xnlSrs.Count; i++)
                crsList.Add(xnlSrs[i]?.InnerText ?? string.Empty);
        }

        using var xnlCrs = xmlLayer.SelectNodes("sm:CRS", _nsmgr);
        if (xnlCrs != null)
        {
            for (var i = 0; i < xnlCrs.Count; i++)
                crsList.Add(xnlCrs[i]?.InnerText ?? string.Empty);
        }

        return crsList.ToArray();
    }
}
