// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using Mapsui.Providers.Wfs;
using Mapsui.Providers.Wms;
using Mapsui.Samples.Common.Maps.DataFormats;
using Mapsui.Samples.Common.Maps.Styles;
using Mapsui.Samples.Common.Maps.WMTS;
using Mapsui.Samples.Common.PersistentCaches;
using Mapsui.Tiling;

namespace Mapsui.Rendering.Skia.Tests.Helpers;

internal static class CacheHelper
{
    /// <summary> Initializes the caches for the samples. </summary>
    public static void InitCaches()
    {
        // Tile Cache
        OpenStreetMap.DefaultCache ??= Get("OpenStreetMap");
        BingArial.DefaultCache ??= Get("BingArial");
        BingHybrid.DefaultCache ??= Get("BingHybrid");
        Michelin.DefaultCache ??= Get("Michelin");
        TiledWmsSample.DefaultCache ??= Get("TiledWmsSample");
        TmsSample.DefaultCache ??= Get("TmsSample");
        WmtsSample.DefaultCache ??= Get("WmtsSample");
        WmtsZurichSample.DefaultCache ??= Get("WmtsZurichSample");
        CustomPointStyleShaderSample.DefaultCache ??= Get("BKGTopPlusGrey");

        // Url Cache
        WmsProvider.DefaultCache ??= Get("WmsSample");
        WFSProvider.DefaultCache ??= Get("WfsSample");
        ArcGISImageServiceSample.DefaultCache ??= Get("ArcGisImageServiceSample");
        ArcGISDynamicServiceSample.DefaultCache ??= Get("ArcGisImageServiceSample");
    }

    private static SqliteConversion.ConvertingCache Get(string name) => new(File.ReadFromCacheFolder(name));

    /// <summary> Nullifies the caches for the samples. </summary>
    public static void NullifyCaches()
    {
        // Tile Cache
        OpenStreetMap.DefaultCache = null;
        BingArial.DefaultCache = null;
        BingHybrid.DefaultCache = null;
        Michelin.DefaultCache = null;
        TiledWmsSample.DefaultCache = null;
        TmsSample.DefaultCache = null;
        WmtsSample.DefaultCache = null;
        WmtsZurichSample.DefaultCache = null;
        CustomPointStyleShaderSample.DefaultCache = null;

        // Url Cache
        WmsProvider.DefaultCache = null;
        WFSProvider.DefaultCache = null;
        ArcGISImageServiceSample.DefaultCache = null;
        ArcGISDynamicServiceSample.DefaultCache = null;
    }
}
