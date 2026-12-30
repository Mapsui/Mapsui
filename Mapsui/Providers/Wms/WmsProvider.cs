// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

// This file was originally created by Morten Nielsen (www.iter.dk) as part of SharpMap

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using Mapsui.Cache;
using Mapsui.Extensions;
using Mapsui.Fetcher;
using Mapsui.Layers;
using Mapsui.Logging;
using Mapsui.Manipulations;
using Mapsui.Projections;
using Mapsui.Rendering;

namespace Mapsui.Providers.Wms;

/// <summary>
/// Web Map Service layer
/// </summary>
/// <remarks>
/// The WmsLayer is currently very basic and doesn't support automatic fetching of the WMS Service Description.
/// Instead you would have to add the necessary parameters to the URL,
/// and the WmsLayer will set the remaining BoundingBox property and proper requests that changes between the requests.
/// See the example below.
/// </remarks>
public class WmsProvider : IProvider, IProjectingProvider, ILayerFeatureInfo
{
    private string? _mimeType;
    private readonly Client? _wmsClient;
    private Func<string, Task<byte[]>>? _getBytesAsync;
    private readonly IUrlPersistentCache? _persistentCache;
    private int[]? _axisOrder;
    private readonly CrsAxisOrderRegistry _crsAxisOrderRegistry = new();

    public static IUrlPersistentCache? DefaultCache { get; set; }

    public WmsProvider(XmlDocument capabilities, Func<string, Task<byte[]>>? getBytesAsync = null, IUrlPersistentCache? persistentCache = null)
        : this(new Client(capabilities, getBytesAsync), persistentCache: persistentCache ?? DefaultCache)
    {
        InitializeGetBytesAsyncMethod(getBytesAsync);
    }

    /// <summary>
    /// Initializes a new layer, and downloads and parses the service description
    /// </summary>
    /// <param name="url">Url of WMS server</param>
    /// <param name="persistentCache"></param>
    /// <param name="wmsVersion">Version number of wms leave null to get the default service version</param>
    /// <param name="getBytesAsync">Download method, leave null for default</param>
    /// <param name="userAgent">user Agent</param>
    /// <param name="httpHeaders">Additional HTTP headers to be sent with each request.</param>
    public static async Task<WmsProvider> CreateAsync(string url, string? wmsVersion = null, Func<string, Task<byte[]>>? getBytesAsync = null, IUrlPersistentCache? persistentCache = null, string? userAgent = null, Dictionary<string, string>? httpHeaders = null)
    {
        var client = await Client.CreateAsync(url, wmsVersion, getBytesAsync, persistentCache: persistentCache ?? DefaultCache, userAgent, httpHeaders);
        var provider = new WmsProvider(client, persistentCache: persistentCache ?? DefaultCache)
        {
            UserAgent = userAgent
        };
        provider.InitializeGetBytesAsyncMethod(getBytesAsync);
        return provider;
    }

    private WmsProvider(Client wmsClient, Func<string, Task<byte[]>>? getBytesAsync = null, IUrlPersistentCache? persistentCache = null)
    {
        _persistentCache = persistentCache ?? DefaultCache;
        InitializeGetBytesAsyncMethod(getBytesAsync);
        _wmsClient = wmsClient;
        TimeOut = 10000;
        ContinueOnError = true;

        var outputFormats = OutputFormats;
        if (outputFormats.Contains("image/png")) _mimeType = "image/png";
        else if (outputFormats.Contains("image/gif")) _mimeType = "image/gif";
        else if (outputFormats.Contains("image/jpeg")) _mimeType = "image/jpeg";
        else //None of the default formats supported - Look for the first supported output format
        {
            throw new ArgumentException(
                "None of the formats provided by the WMS service are supported");
        }

        LayerList = [];
        StylesList = [];
    }

    private void InitializeGetBytesAsyncMethod(Func<string, Task<byte[]>>? getBytesAsync)
    {
        _getBytesAsync = getBytesAsync ?? GetBytesAsync;
    }

    /// <summary>
    /// Gets the list of enabled layers
    /// </summary>
    public Collection<string>? LayerList { get; private set; }

    /// <summary>
    /// Gets the list of enabled styles
    /// </summary>
    public Collection<string>? StylesList { get; private set; }

    /// <summary>
    /// Gets the hierarchical list of available WMS layers from this service
    /// </summary>
    public Client.WmsServerLayer? RootLayer => _wmsClient?.Layer;

    /// <summary>
    /// Gets the list of available formats
    /// </summary>
    public Collection<string> OutputFormats => _wmsClient?.GetMapOutputFormats ?? [];

    /// <summary>
    /// Gets the list of available FeatureInfo Output Format
    /// </summary>
    public Collection<string> GetFeatureInfoFormats => _wmsClient?.GetFeatureInfoOutputFormats ?? [];

    /// <summary>
    /// Gets the service description from this server
    /// </summary>
    public Capabilities.WmsServiceDescription? ServiceDescription => _wmsClient?.ServiceDescription;

    /// <summary>
    /// Gets the WMS Server version of this service
    /// </summary>
    public string? Version => _wmsClient?.WmsVersion;

    /// <summary>
    /// Specifies whether to throw an exception if the Wms request failed, or to just skip rendering the layer
    /// </summary>
    public bool ContinueOnError { get; set; }

    /// <summary>
    /// Provides the base authentication interface for retrieving credentials for Web client authentication.
    /// </summary>
    public ICredentials? Credentials { get; set; }

    /// <summary>
    /// Timeout of web request in milliseconds. Defaults to 10 seconds
    /// </summary>
    public int TimeOut { get; set; }

    /// <summary>
    /// Gets or sets a value indicating the axis order
    /// </summary>
    /// <remarks>
    /// The axis order is an array of array offsets. It can be either {0, 1} or {1, 0}.
    /// <para/>If not set explicitly, <see cref="CrsAxisOrderRegistry"/> is asked for a value based on <see cref="CRS"/>.</remarks>
    [AllowNull]
    public int[] AxisOrder
    {
        get
        {
            //https://docs.geoserver.org/stable/en/user/services/wfs/axis_order.html#wfs-basics-axis
            return _axisOrder ?? _crsAxisOrderRegistry[CRS ?? throw new ArgumentException("CRS needs to be set")];
        }
        set
        {
            if (value != null)
            {
                if (value.Length != 2)
                    throw new ArgumentException("Axis order array must have 2 elements");
                if (!((value[0] == 0 && value[1] == 1) ||
                      (value[0] == 1 && value[1] == 0)))
                    throw new ArgumentException("Axis order array values must be 0 or 1");
                if (value[0] + value[1] != 1)
                    throw new ArgumentException("Sum of values in axis order array must 1");
            }
            _axisOrder = value;
        }
    }

    /// <summary>
    /// Adds a layer to WMS request
    /// </summary>
    /// <remarks>Layer names are case sensitive.</remarks>
    /// <param name="name">Name of layer</param>
    /// <exception cref="System.ArgumentException">Throws an exception is an unknown layer is added</exception>
    public void AddLayer(string name)
    {
        if (_wmsClient == null || LayerList == null || !LayerExists(_wmsClient.Layer, name))
            throw new ArgumentException("Cannot add WMS Layer - Unknown layer name");

        LayerList.Add(name);
    }

    /// <summary>
    /// Get a layer from the WMS
    /// </summary>
    /// <remarks>Layer names are case sensitive.</remarks>
    /// <param name="name">Name of layer</param>
    /// <exception cref="System.ArgumentException">Throws an exception if the layer is not found</exception>
    public Client.WmsServerLayer GetLayer(string name)
    {
        if (_wmsClient == null)
            throw new InvalidOperationException("WmsClient needs to be set");
        if (FindLayer(_wmsClient.Layer, name, out var layer))
            return layer;

        throw new ArgumentException("Layer not found");
    }

    /// <summary>
    /// Recursive method for checking whether a layer name exists
    /// </summary>
    /// <param name="layer"></param>
    /// <param name="name"></param>
    /// <returns></returns>
    private static bool LayerExists(Client.WmsServerLayer layer, string name)
    {
        return name == layer.Name || layer.ChildLayers.Any(childLayer => LayerExists(childLayer, name));
    }

    private static bool FindLayer(Client.WmsServerLayer layer, string name, out Client.WmsServerLayer result)
    {
        result = layer;
        if (name == layer.Name)
        {
            return true;
        }

        foreach (var childLayer in layer.ChildLayers)
        {
            if (FindLayer(childLayer, name, out result))
                return true;
        }
        return false;
    }


    /// <summary>
    /// Removes a layer from the layer list
    /// </summary>
    /// <param name="name">Name of layer to remove</param>
    public void RemoveLayer(string name)
    {
        LayerList?.Remove(name);
    }

    /// <summary>
    /// Removes the layer at the specified index
    /// </summary>
    /// <param name="index"></param>
    public void RemoveLayerAt(int index)
    {
        LayerList?.RemoveAt(index);
    }

    /// <summary>
    /// Removes all layers
    /// </summary>
    public void RemoveAllLayers()
    {
        LayerList?.Clear();
    }

    /// <summary>
    /// Adds a style to the style collection
    /// </summary>
    /// <param name="name">Name of style</param>
    /// <exception cref="System.ArgumentException">Throws an exception is an unknown layer is added</exception>
    public void AddStyle(string name)
    {
        if (_wmsClient == null || StylesList == null || !StyleExists(_wmsClient.Layer, name))
            throw new ArgumentException("Cannot add WMS Layer - Unknown layer name");
        StylesList.Add(name);
    }

    /// <summary>
    /// Recursive method for checking whether a layer name exists
    /// </summary>
    /// <param name="layer">layer</param>
    /// <param name="name">name of style</param>
    /// <returns>True of style exists</returns>
    private static bool StyleExists(Client.WmsServerLayer layer, string name)
    {
        if (layer.Style.Any(style => name == style.Name)) return true;
        return layer.ChildLayers.Any(childLayer => StyleExists(childLayer, name));
    }

    /// <summary>
    /// Removes a style from the collection
    /// </summary>
    /// <param name="name">Name of style</param>
    public void RemoveStyle(string name)
    {
        StylesList?.Remove(name);
    }

    /// <summary>
    /// Removes a style at specified index
    /// </summary>
    /// <param name="index">Index</param>
    public void RemoveStyleAt(int index)
    {
        StylesList?.RemoveAt(index);
    }

    /// <summary>
    /// Removes all styles from the list
    /// </summary>
    public void RemoveAllStyles()
    {
        StylesList?.Clear();
    }

    /// <summary>
    /// Sets the image type to use when requesting images from the WMS server
    /// </summary>
    /// <remarks>
    /// <para>See the <see cref="OutputFormats"/> property for a list of available mime types supported by the WMS server</para>
    /// </remarks>
    /// <exception cref="ArgumentException">Throws an exception if either the mime type isn't offered by the WMS
    /// or GDI+ doesn't support this mime type.</exception>
    /// <param name="mimeType">Mime type of image format</param>
    public void SetImageFormat(string mimeType)
    {
        if (!OutputFormats.Contains(mimeType))
            throw new ArgumentException("WMS service doesn't not offer mime type '" + mimeType + "'");
        _mimeType = mimeType;
    }

    public async Task<(bool Success, MRaster?)> TryGetMapAsync(MSection section)
    {

        int width;
        int height;

        try
        {
            width = Convert.ToInt32(section.ScreenWidth);
            height = Convert.ToInt32(section.ScreenHeight);
        }
        catch (OverflowException ex)
        {
            Logger.Log(LogLevel.Error, "Could not convert double to int (ExportMap size)", ex);
            return (false, null);
        }

        var url = GetRequestUrl(section.Extent, width, height);

        try
        {
            var bytes = await _persistentCache.GetCachedBytesAsync(url, _getBytesAsync);

            if (section.Extent == null)
            {
                Logger.Log(LogLevel.Warning, "The Extent was null while getting the WMS image.");
                return (false, null);
            }

            var raster = new MRaster(bytes, section.Extent);	// This can throw exception
            return (true, raster);
        }
        catch (WebException webEx)
        {
            if (!ContinueOnError)
                throw (new RenderException(
                    "There was a problem connecting to the WMS server",
                    webEx));
            Logger.Log(LogLevel.Error, "There was a problem connecting to the WMS server: " + webEx.Message, webEx);
        }
        catch (Exception ex)
        {
            if (!ContinueOnError)
                throw new RenderException("There was a problem while attempting to request the WMS", ex);
            Logger.Log(LogLevel.Error, "There was a problem while attempting to request the WMS" + ex.Message, ex);
        }

        return (false, null);
    }

    /// <summary>
    /// Gets the URL for a map request base on current settings, the image size and BoundingBox
    /// </summary>
    /// <returns>URL for WMS request</returns>
    public string GetRequestUrl(MRect? box, int width, int height)
    {
        var resource = GetPreferredMethod();
        var strReq = new StringBuilder(resource.OnlineResource);
        if (!resource.OnlineResource?.Contains('?') ?? false)
            strReq.Append('?');
        if (!strReq.ToString().EndsWith('&') && !strReq.ToString().EndsWith('?'))
            strReq.Append('&');
        if (box != null)
        {
            var wmsVersion = "1.3.0";
            if (_wmsClient != null)
            {
                wmsVersion = _wmsClient.WmsVersion;
            }

            if (wmsVersion.Equals("1.3.0") && CRS != null && !AxisOrder.IsNaturalOrder())
            {
                // This is a fix for the inverted X/Y coordinates in WMS 1.3.0 suggested by der1Mac here:
                // https://github.com/Mapsui/Mapsui/issues/1925#issuecomment-1493411132
                // Who based this on:
                // https://viswaug.wordpress.com/2009/03/15/reversed-co-ordinate-axis-order-for-epsg4326-vs-crs84-when-requesting-wms-130-images/
                strReq.AppendFormat(CultureInfo.InvariantCulture, "REQUEST=GetMap&BBOX={0},{1},{2},{3}",
                    box.Min.Y, box.Min.X, box.Max.Y, box.Max.X);
            }
            else
            {
                strReq.AppendFormat(CultureInfo.InvariantCulture, "REQUEST=GetMap&BBOX={0},{1},{2},{3}",
                    box.Min.X, box.Min.Y, box.Max.X, box.Max.Y);
            }
        }

        strReq.Append("&SERVICE=WMS");
        strReq.AppendFormat("&WIDTH={0}&Height={1}", width, height);
        strReq.Append("&Layers=");
        if (LayerList != null && LayerList.Count > 0)
        {
            foreach (var layer in LayerList)
                strReq.AppendFormat("{0},", layer);
            strReq.Remove(strReq.Length - 1, 1);
        }
        strReq.AppendFormat("&FORMAT={0}", _mimeType);
        if (string.IsNullOrWhiteSpace(CRS))
            throw new ApplicationException("Spatial reference system not set");
        if (_wmsClient != null)
        {
            var wmsVersion = _wmsClient.WmsVersion;
            strReq.AppendFormat(wmsVersion != "1.3.0" ? "&SRS={0}" : "&CRS={0}", CRS);
            strReq.AppendFormat("&VERSION={0}", wmsVersion);
        }

        if (Transparent != null)
        {
            var transVal = Transparent.Value ? "true" : "false";
            strReq.Append($"&TRANSPARENT={transVal}");
        }

        strReq.Append("&Styles=");
        if (StylesList != null && StylesList.Count > 0)
        {
            foreach (var style in StylesList)
                strReq.AppendFormat("{0},", style);
            strReq.Remove(strReq.Length - 1, 1);
        }

        if (ExtraParams != null)
        {
            foreach (var extraParam in ExtraParams)
                strReq.AppendFormat("&{0}={1}", extraParam.Key, extraParam.Value);
        }

        return strReq.ToString();
    }

    /// <summary>
    /// If it should set the Wms Image to Transparent
    /// </summary>
    public bool? Transparent { get; set; } = true;

    /// <summary>
    /// Gets the URL for a map request base on current settings, the image size and BoundingBox
    /// </summary>
    /// <returns>URL for WMS request</returns>
    public IEnumerable<string> GetLegendRequestUrls()
    {
        var legendUrls = new List<string>();
        if (LayerList != null && LayerList.Count > 0)
        {
            foreach (var layer in LayerList)
            {
                if (_wmsClient != null && FindLayer(_wmsClient.Layer, layer, out var result))
                {
                    foreach (var style in result.Style)
                    {
                        var url = WebUtility.HtmlDecode(style.LegendUrl.OnlineResource.OnlineResource);
                        if (url != null)
                        {
                            legendUrls.Add(url);
                            break; // just add first style. TODO: think about how to select a style    
                        }
                    }
                }
            }
        }
        return legendUrls;
    }

    public async IAsyncEnumerable<MemoryStream> GetLegendsAsync()
    {
        var urls = GetLegendRequestUrls();

        foreach (var url in urls)
        {
            if (_getBytesAsync == null)
                yield break;

            var bytes = await _getBytesAsync(url);
            yield return new MemoryStream(bytes);
        }
    }

    private Client.WmsOnlineResource GetPreferredMethod()
    {
        if (_wmsClient == null || _wmsClient.GetMapRequests == null)
            throw new InvalidOperationException("Wms Client needs to be set");
        //We prefer get. Seek for supported 'get' method
        for (var i = 0; i < _wmsClient.GetMapRequests.Length; i++)
            if (string.Compare(_wmsClient.GetMapRequests[i].Type, "GET", StringComparison.InvariantCultureIgnoreCase) == 0)
                return _wmsClient.GetMapRequests[i];
        //Next we prefer the 'post' method
        for (var i = 0; i < _wmsClient.GetMapRequests.Length; i++)
            if (string.Compare(_wmsClient.GetMapRequests[i].Type, "POST", StringComparison.InvariantCultureIgnoreCase) == 0)
                return _wmsClient.GetMapRequests[i];
        return _wmsClient.GetMapRequests[0];
    }

    private Client.WmsOnlineResource GetInfoPreferredMethod()
    {
        if (_wmsClient == null || _wmsClient.GetFeatureInfoRequests == null)
            throw new InvalidOperationException("Wms Client needs to be set");
        //We prefer get. Seek for supported 'get' method
        for (var i = 0; i < _wmsClient.GetFeatureInfoRequests.Length; i++)
            if (string.Compare(_wmsClient.GetFeatureInfoRequests[i].Type, "GET", StringComparison.InvariantCultureIgnoreCase) == 0)
                return _wmsClient.GetFeatureInfoRequests[i];
        //Next we prefer the 'post' method
        for (var i = 0; i < _wmsClient.GetFeatureInfoRequests.Length; i++)
            if (string.Compare(_wmsClient.GetFeatureInfoRequests[i].Type, "POST", StringComparison.InvariantCultureIgnoreCase) == 0)
                return _wmsClient.GetFeatureInfoRequests[i];
        return _wmsClient.GetFeatureInfoRequests[0];
    }

    public Dictionary<string, string>? ExtraParams { get; set; }

    /// <inheritdoc />
    public string? CRS { get; set; }

    public string? UserAgent { get; set; }

    /// <summary>
    /// Gets the extent of the added layers (or of the root layer when none are added) in <see cref="CRS"/>.
    /// </summary>
    /// <remarks>
    /// For each layer the bounding box in <see cref="CRS"/> is used, inherited from the parent layers when
    /// the layer has none. When there is none in the whole chain, the geographic bounding box is converted,
    /// if <see cref="CRS"/> is EPSG:3857 (or one of its aliases), EPSG:4326 or CRS:84.
    /// </remarks>
    public MRect? GetExtent()
    {
        if (CRS == null || _wmsClient == null)
            return null;

        var root = _wmsClient.Layer;
        IEnumerable<string?> layerNames = LayerList is { Count: > 0 } ? LayerList : new[] { root.Name };

        MRect? result = null;
        foreach (var layerName in layerNames)
        {
            var path = new List<Client.WmsServerLayer>();
            if (!TryFindLayerPath(root, layerName, path))
                continue;
            if (GetLayerExtent(path) is { } extent)
                result = result == null ? extent : result.Join(extent);
        }
        return result;
    }

    private static readonly string[] _webMercatorAliases = ["EPSG:3857", "EPSG:900913", "EPSG:3785", "EPSG:102100", "EPSG:102113"];
    private const double _webMercatorMaxLatitude = 85.05112878;

    private static bool IsWebMercator(string crs) =>
        _webMercatorAliases.Any(alias =>
            string.Equals(alias, crs, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(alias[5..], crs, StringComparison.OrdinalIgnoreCase)); // Some 1.1.x servers leave out the 'EPSG:' prefix

    private static bool TryFindLayerPath(Client.WmsServerLayer layer, string? name, List<Client.WmsServerLayer> path)
    {
        path.Add(layer);
        if (name == layer.Name)
            return true;
        foreach (var childLayer in layer.ChildLayers ?? [])
            if (TryFindLayerPath(childLayer, name, path))
                return true;
        path.RemoveAt(path.Count - 1);
        return false;
    }

    /// <param name="path">The layer path from the root to the layer itself.</param>
    private MRect? GetLayerExtent(List<Client.WmsServerLayer> path)
    {
        var crs = CRS!;
        var isWebMercator = IsWebMercator(crs);

        // WMS 1.3.0 lets a child layer inherit the bounding boxes of its parents, so look up from the layer itself.
        for (var i = path.Count - 1; i >= 0; i--)
        {
            var boundingBoxes = path[i].BoundingBoxes;
            if (boundingBoxes == null)
                continue;
            var box = boundingBoxes.FirstOrDefault(b => string.Equals(b.Key, crs, StringComparison.OrdinalIgnoreCase)).Value;
            if (box == null && isWebMercator)
                box = boundingBoxes.FirstOrDefault(b => IsWebMercator(b.Key)).Value;
            if (box == null)
                continue;

            var extent = IsBoundingBoxInAxisOrder() && !AxisOrder.IsNaturalOrder()
                ? new MRect(box.MinY, box.MinX, box.MaxY, box.MaxX)
                : box;
            return isWebMercator ? ClampToWebMercatorWorld(extent) : extent;
        }

        for (var i = path.Count - 1; i >= 0; i--)
        {
            var lonLat = path[i].LatLonBoundingBox;
            if (lonLat == null && path[i].BoundingBoxes?.TryGetValue("CRS:84", out var crs84Box) == true)
                lonLat = crs84Box;
            if (lonLat == null)
                continue;

            if (isWebMercator)
                return FromLonLat(lonLat);
            if (string.Equals(crs, "EPSG:4326", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(crs, "CRS:84", StringComparison.OrdinalIgnoreCase))
                return lonLat;
            return null;
        }

        return null;
    }

    /// <summary>
    /// In WMS 1.3.0 the BoundingBox coordinates are in the axis order of the CRS, in WMS 1.1.x always x,y.
    /// </summary>
    private bool IsBoundingBoxInAxisOrder() => (_wmsClient?.WmsVersion ?? "1.3.0") == "1.3.0";

    private static MRect FromLonLat(MRect lonLat)
    {
        var (minX, minY) = SphericalMercator.FromLonLat(
            Math.Clamp(lonLat.MinX, -180, 180), Math.Clamp(lonLat.MinY, -_webMercatorMaxLatitude, _webMercatorMaxLatitude));
        var (maxX, maxY) = SphericalMercator.FromLonLat(
            Math.Clamp(lonLat.MaxX, -180, 180), Math.Clamp(lonLat.MaxY, -_webMercatorMaxLatitude, _webMercatorMaxLatitude));
        return new MRect(minX, minY, maxX, maxY);
    }

    private static MRect ClampToWebMercatorWorld(MRect extent)
    {
        var (worldMax, _) = SphericalMercator.FromLonLat(180, 0);
        return new MRect(
            Math.Clamp(extent.MinX, -worldMax, worldMax), Math.Clamp(extent.MinY, -worldMax, worldMax),
            Math.Clamp(extent.MaxX, -worldMax, worldMax), Math.Clamp(extent.MaxY, -worldMax, worldMax));
    }

    public bool? IsCrsSupported(string crs)
    {
        if (_wmsClient == null) return null;
        return _wmsClient.Layer.CRS.FirstOrDefault(item => string.Equals(item.Trim(), crs.Trim(), StringComparison.OrdinalIgnoreCase)) != null;
    }

    public async Task<IEnumerable<IFeature>> GetFeaturesAsync(FetchInfo fetchInfo)
    {
        var (success, raster) = await TryGetMapAsync(fetchInfo.Section);
        if (success)
            return [new RasterFeature(raster)];
        return [];
    }

    private async Task<byte[]> GetBytesAsync(string url)
    {
        if (SharedHttpClient.Client is { } sharedClient)
        {
            using var request = new HttpRequestMessage(new HttpMethod(GetPreferredMethod().Type?.ToUpperInvariant() ?? "GET"), url);
            using var sharedResponse = await SharedHttpClient.SendAsync(sharedClient, request, TimeOut, _wmsClient?.HttpHeaders,
                UserAgent ?? "If you use Mapsui please specify a user-agent specific to your app").ConfigureAwait(false);
            return await ReadMapResponseAsync(sharedResponse).ConfigureAwait(false);
        }

        var handler = new HttpClientHandler();
        handler.SetCredentials(Credentials);

        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(TimeOut) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent ?? "If you use Mapsui please specify a user-agent specific to your app");

        if (_wmsClient?.HttpHeaders != null)
        {
            foreach (var httpHeader in _wmsClient.HttpHeaders)
            {
                client.DefaultRequestHeaders.Add(httpHeader.Key, httpHeader.Value);
            }
        }

        using var req = new HttpRequestMessage(new HttpMethod(GetPreferredMethod().Type?.ToUpperInvariant() ?? "GET"), url);
        using var response = await client.SendAsync(req).ConfigureAwait(false);
        return await ReadMapResponseAsync(response).ConfigureAwait(false);
    }

    private async Task<byte[]> ReadMapResponseAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Unexpected WMS response code: {response.StatusCode}");
        }

        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, _mimeType, StringComparison.OrdinalIgnoreCase))
        {
            throw new Exception($"Unexpected WMS response content type. Expected - {_mimeType}, got - {response.Content.Headers.ContentType?.MediaType}");
        }

        using var result = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        return result.ToBytes();
    }

    public async Task<IDictionary<string, IEnumerable<IFeature>>> GetFeatureInfoAsync(Viewport viewport, ScreenPosition screenPosition)
    {
        IDictionary<string, IEnumerable<IFeature>> result = new Dictionary<string, IEnumerable<IFeature>>();
        var getFeatureInfo = new GetFeatureInfo
        {
            Credentials = Credentials,
            TimeOut = TimeOut,
            ExtraParams = ExtraParams,
            UserAgent = UserAgent,
        };

        var resource = GetInfoPreferredMethod();

        var wmsVersion = _wmsClient?.WmsVersion ?? "1.3.0";
        var srs = CRS;
        var layer = _wmsClient?.Layer.Name ?? LayerList?.FirstOrDefault() ?? string.Empty;
        var infoFormat = GetFeatureInfoFormat();

        var halfSymbolSize = 1.0 / 2.0; // 1 pixel size
        var point = viewport.ScreenToWorld(screenPosition);
        var minPoint = viewport.ScreenToWorld(screenPosition.X - halfSymbolSize, screenPosition.Y - halfSymbolSize);
        var maxPoint = viewport.ScreenToWorld(screenPosition.X + halfSymbolSize, screenPosition.Y + halfSymbolSize);

        var extent = new MRect(minPoint.X, maxPoint.Y, maxPoint.X, minPoint.Y); // Note that the Y axis is inverted by ScreenToWorld
        var featureInfo = await getFeatureInfo.RequestAsync(resource.OnlineResource!, wmsVersion!, infoFormat, srs!, layer!, extent.MinX, extent.MinY, extent.MaxX, extent.MaxY, (int)screenPosition.X, (int)screenPosition.Y, (int)viewport.Width, (int)viewport.Height).ConfigureAwait(false);
        if (featureInfo != null)
        {
            if (featureInfo.LayerName != null)
            {
                var feature = new PointFeature(point);
                if (featureInfo.FeatureInfos != null)
                {
                    foreach (var it in featureInfo.FeatureInfos)
                    {
                        foreach (var itKey in it)
                        {
                            feature[itKey.Key] = itKey.Value;
                        }
                    }
                }

                result[featureInfo.LayerName] = [feature];
            }

        }


        return result;
    }

    private string GetFeatureInfoFormat()
    {
        var result = _wmsClient?.GetFeatureInfoOutputFormats?.FirstOrDefault(f => f.Equals(GetFeatureInfo.ApplicationVndOGCGml, StringComparison.InvariantCultureIgnoreCase)) ??
                     _wmsClient?.GetFeatureInfoOutputFormats?.FirstOrDefault(f => f.Equals(GetFeatureInfo.TextXmlSubtypeGml, StringComparison.InvariantCultureIgnoreCase)) ??
                     _wmsClient?.GetFeatureInfoOutputFormats?.FirstOrDefault(f => f.Equals(GetFeatureInfo.TextXml, StringComparison.InvariantCultureIgnoreCase));

        result ??= "text/xml";

        return result;
    }
}
