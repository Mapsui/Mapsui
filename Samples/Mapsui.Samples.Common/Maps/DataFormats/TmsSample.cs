using Mapsui.Layers;
using Mapsui.Tiling.Layers;
using System.Threading.Tasks;

namespace Mapsui.Samples.Common.Maps.DataFormats;

public class TmsSample : ISample
{
    public string Name => "TmsOpenBasisKaart";
    public string Category => "DataFormats";

    public async Task<Map> CreateMapAsync()
    {
        var map = new Map();
        map.Layers.Add(await CreateLayerAsync());
        return map;
    }

    public static async Task<ILayer> CreateLayerAsync()
    {
        var url = "https://www.openbasiskaart.nl/mapcache/tms/1.0.0/osm@rd";
        var tileSource = await TmsTileSourceBuilder.BuildAsync(url, true);

        var tileLayer = new TileLayer(tileSource)
        {
            Name = "openbasiskaart.nl"
        };

        tileLayer.Attribution.Text = "© OpenStreetMap contributors (via openbasiskaart.nl)";
        tileLayer.Attribution.Url = "https://www.openstreetmap.org/copyright";
        return tileLayer;
    }
}
