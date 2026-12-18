using BruTile.MbTiles;
using BruTile.Predefined;
using Mapsui.Samples.Common.PersistentCaches;
using Mapsui.Samples.Common.Utilities;
using Mapsui.Tiling.Layers;
using SQLite;
using System.IO;
using System.Threading.Tasks;

namespace Mapsui.Samples.Common.Maps.DataFormats;

public class MbTilesOverlaySample : ISample
{
    static MbTilesOverlaySample()
    {
        MbTilesDeployer.CopyEmbeddedResourceToFile("torrejon-de-ardoz.mbtiles");
    }

    public string Name => "MbTilesOverlay";
    public string Category => "DataFormats";

    public Task<Map> CreateMapAsync()
    {
        var map = new Map();
        var tileSource = KnownTileSources.Create(KnownTileSource.BingAerial);
        // KnownTileSources.Create in BruTile 6.0.0 ignores persistentCache for the Bing sources, so set it here.
        if (BingArial.DefaultCache != null)
            tileSource.PersistentCache = BingArial.DefaultCache;
        map.Layers.Add(new TileLayer(tileSource)
        {
            Name = "Bing Aerial"
        });
        map.Layers.Add(CreateMbTilesLayer(Path.Combine(MbTilesDeployer.MbTilesLocation, "torrejon-de-ardoz.mbtiles")));
        return Task.FromResult(map);
    }

    public static TileLayer CreateMbTilesLayer(string path)
    {
        var mbTilesTileSource = new MbTilesTileSource(new SQLiteConnectionString(path, true));
        var mbTilesLayer = new TileLayer(mbTilesTileSource);
        return mbTilesLayer;
    }
}
