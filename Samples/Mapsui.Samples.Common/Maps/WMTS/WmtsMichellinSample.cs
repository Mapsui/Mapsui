using BruTile.Wmts;
using Mapsui.Cache;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Samples.Common.PersistentCaches;
using Mapsui.Tiling.Layers;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Mapsui.Samples.Common.Maps.Wmts;

public class WmtsMichelinSample : ISample
{
    public string Name => "WmtsMichelin";
    public string Category => "WMTS";

    public async Task<Map> CreateMapAsync()
    {
        var map = new Map();
        map.Layers.Add(await CreateLayerAsync());
        return map;
    }

    public static async Task<ILayer> CreateLayerAsync()
    {
        // When testing today (20-10-2021) tile 0,0,0 returned a 500. Perhaps this should be fixed in the xml.
        var url = "https://bertt.github.io/wmts/capabilities/michelin.xml";

        var bytes = await (Michelin.DefaultCache as IUrlPersistentCache).GetCachedBytesAsync(url).ConfigureAwait(false);
        using var stream = new MemoryStream(bytes);
        var tileSource = WmtsCapabilitiesParser.Parse(stream).First();

        if (Michelin.DefaultCache != null)
        {
            tileSource.PersistentCache = Michelin.DefaultCache;
        }

        return new TileLayer(tileSource) { Name = tileSource.Name };
    }
}
