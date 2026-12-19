#if NET9_0_OR_GREATER
using Mapsui.Extensions;
using Mapsui.Projections;
using Mapsui.Widgets.InfoWidgets;
using System;
using System.Threading.Tasks;
using VecTiles.Controls.Mapsui;
using VecTiles.Controls.Mapsui.Extensions;

namespace Mapsui.Samples.Common.Maps.Tiles;

/// <summary>
/// Vector tiles rendered by VecTiles.NET (https://github.com/charlenni/VecTiles.NET), styled with a
/// MapLibre style file. VecTiles.NET is a separate project with its own NuGet packages; this
/// sample is only in the net9.0 and later builds of the samples, see the comment in Mapsui.Samples.Common.csproj.
/// </summary>
public sealed class VecTilesSample : ISample
{
    // OpenFreeMap needs no API key. Its style references OpenMapTiles vector tiles, sprites and fonts.
    private const string _styleUrl = "https://tiles.openfreemap.org/styles/liberty";

    public string Name => "VecTiles";
    public string Category => "VecTiles";
    // VecTiles.NET 0.6.0 could not run on the single-threaded browser runtime. 0.6.1 loads the style
    // asynchronously. Tried in the Uno WebAssembly sample (2026-12): the style file loads, then no
    // tile source, tiles, sprites or fonts are requested, and the map stays blank. The page does not freeze.
    public string? HiddenReason => OperatingSystem.IsBrowser()
        ? "VecTiles.NET stops after loading the style on the single-threaded browser runtime, so the map stays blank."
        : null;

    public async Task<Map> CreateMapAsync()
    {
        // Use CreateAsync, not the constructor: the constructor blocks until the style file is downloaded.
        var tileSource = await MLRenderedTileSource.CreateAsync(_styleUrl);
        var tileLayer = new RenderedTileLayer(tileSource) { Name = "VecTiles" };

        var map = new Map();
        map.Layers.Add(tileLayer);
        map.Widgets.Add(new MapInfoWidget(map, l => l == tileLayer));
        // The tile schema covers fewer zoom levels than Mapsui's default zoom bounds.
        map.Navigator.OverrideZoomBounds = tileLayer.ZoomBounds;

        // Use the view from the style file when it has one. Many styles, including this one, do not.
        var (lon, lat, zoom) = tileSource.Center is { Length: >= 2 } center && tileSource.Zoom is { } styleZoom
            ? (center[0], center[1], styleZoom)
            : (8.54f, 47.37f, 13f); // Zurich
        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        map.Navigator.CenterOnAndZoomTo(new MPoint(x, y), zoom.ToResolution());

        return map;
    }
}
#endif
