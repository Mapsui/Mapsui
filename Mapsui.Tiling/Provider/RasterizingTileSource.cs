using BruTile;
using BruTile.Cache;
using BruTile.Predefined;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Logging;
using Mapsui.Manipulations;
using Mapsui.Projections;
using Mapsui.Providers;
using Mapsui.Rendering;
using Mapsui.Styles;
using Mapsui.Tiling.Extensions;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Mapsui.Tiling.Provider;

/// <summary> The rasterizing tile provider. Tiles the Layer for faster Rasterizing on Zoom and Move. </summary>
public class RasterizingTileSource : ILocalTileSource, ILayerFeatureInfo
{
    private readonly RenderService _renderService = new();
    private readonly float _pixelDensity;
    private readonly ILayer _layer;
    private readonly ITileSchema _tileSchema;
    private readonly Attribution _attribution;
    private readonly IProjection? _projection;
    private ProjectedDataSource? _projectedDataSource;
    // Counts the data changes. Zero means no change yet, so every tile in the persistent cache is current.
    private int _dataVersion;
    // The data version each tile was rendered with since the last change. Tiles that are not in here
    // were rendered from older data, possibly in an earlier run of the app, and must be rendered again.
    private readonly ConcurrentDictionary<TileIndex, int> _tileDataVersions = new();
    private readonly RenderFormat _renderFormat;
    private readonly ConcurrentDictionary<TileIndex, double> _searchSizeCache = new();
    private readonly IMapRenderer _defaultRenderer = DefaultRendererFactory.GetRenderer();

    public RasterizingTileSource(
        ILayer layer,
        float pixelDensity = 1,
        IPersistentCache<byte[]>? persistentCache = null,
        IProjection? projection = null,
        RenderFormat renderFormat = RenderFormat.Png,
        ITileSchema? tileSchema = null)
    {
        _layer = layer;
        _pixelDensity = pixelDensity;
        PersistentCache = persistentCache ?? new NullCache();
        _renderFormat = renderFormat;
        _tileSchema = tileSchema ?? new GlobalSphericalMercator();
        _attribution = new Attribution(_layer.Attribution.Text ?? string.Empty, _layer.Attribution.Url ?? string.Empty);

        _projection = projection;

        _renderService.VectorCache.Enabled = false;
    }

    public IPersistentCache<byte[]> PersistentCache { get; set; }

    public async Task<byte[]?> GetTileAsync(TileInfo tileInfo)
    {
        if (_layer.Extent?.ToExtent().Intersects(tileInfo.Extent) != true)
            return null;

        var index = tileInfo.Index;
        var dataVersion = Volatile.Read(ref _dataVersion);
        var isCurrent = IsCurrentInPersistentCache(index, dataVersion);
        var result = isCurrent ? PersistentCache.Find(index) : null;
        if (result == null)
        {
            (MSection section, ILayer renderLayer) = await CreateRenderLayerAsync(tileInfo, _defaultRenderer, _renderService);
            // We need to fetch all images at this point because in here we use a different renderer with a different cache.
            // Perhaps a better solution is to work with one cache that is attached to the Map.
            _ = await _renderService.ImageSourceCache.FetchAllImageDataAsync(Image.SourceToSourceId);
            using var stream = _defaultRenderer.RenderToBitmapStream(ToViewport(section), [renderLayer], _renderService, pixelDensity: _pixelDensity, renderFormat: _renderFormat);
            result = stream?.ToArray();
            // Remove the outdated tile first, because a cache may keep an existing tile instead of
            // overwriting it. Only when there is one: BruTile's NullCache throws on Remove.
            if (!isCurrent && PersistentCache.Find(index) is not null)
                PersistentCache.Remove(index);
            PersistentCache.Add(index, result ?? []);
            // A tile that started rendering before a data change is stored with the old version,
            // so it is rendered again on the next request.
            _tileDataVersions[index] = dataVersion;
        }

        return result;
    }

    /// <summary>
    /// Marks every tile in the <see cref="PersistentCache"/> as outdated, so it is rendered again
    /// from the current data the next time it is requested. Call this when the data of the layer changed.
    /// </summary>
    internal void InvalidatePersistentCache()
    {
        Interlocked.Increment(ref _dataVersion);
        _tileDataVersions.Clear();
    }

    private bool IsCurrentInPersistentCache(TileIndex index, int dataVersion)
        => dataVersion == 0 || (_tileDataVersions.TryGetValue(index, out var tileVersion) && tileVersion == dataVersion);

    private async Task<(MSection section, ILayer RenderLayer)> CreateRenderLayerAsync(TileInfo tileInfo, IMapRenderer renderer, RenderService renderService)
    {
        var indexLevel = tileInfo.Index.Level;
        if (!Schema.Resolutions.TryGetValue(indexLevel, out var tileResolution))
        {
            Logger.Log(LogLevel.Error, $"Requested level was not available in the {nameof(TileSchema)} of the {nameof(RasterizingTileSource)}");
        }

        var resolution = tileResolution.UnitsPerPixel;
        var section = new MSection(tileInfo.Extent.ToMRect(), resolution);
        // Layers with a custom renderer handle their own data access; skip the feature-fetch and
        // RenderLayer wrapper so the renderer receives the original layer and can cast it directly.
        if (_layer.CustomLayerRendererName is not null)
            return (section, _layer);

        var featureSearchGrowth = await GetAdditionalSearchSizeAroundAsync(tileInfo, renderer, section, renderService);
        var extent = section.Extent;
        if (featureSearchGrowth > 0)
        {
            // do not expand beyond the bounds of the Schema fixes not loading data in Because of invalid bounds
            var minX = extent.MinX - featureSearchGrowth;
            var minY = extent.MinY - featureSearchGrowth;
            var maxX = extent.MaxX + featureSearchGrowth;
            var maxY = extent.MaxY + featureSearchGrowth;

            var schemaExtent = Schema.Extent;
            if (minX < schemaExtent.MinX) minX = schemaExtent.MinX;
            if (minY < schemaExtent.MinY) minY = schemaExtent.MinY;
            if (maxX > schemaExtent.MaxX) maxX = schemaExtent.MaxX;
            if (maxY > schemaExtent.MaxY) maxY = schemaExtent.MaxY;

            extent = new MRect(minX, minY, maxX, maxY);
        }

        var fetchInfo = new FetchInfo(new MSection(extent, resolution));
        var features = await GetFeaturesAsync(fetchInfo);
        var renderLayer = new RenderLayer(_layer, features);
        return (section, renderLayer);
    }

    private async Task<IEnumerable<IFeature>> GetFeaturesAsync(TileInfo tileInfo)
    {
        Schema.Resolutions.TryGetValue(tileInfo.Index.Level, out var tileResolution);

        var resolution = tileResolution.UnitsPerPixel;
        var section = new MSection(tileInfo.Extent.ToMRect(), resolution);
        var fetchInfo = new FetchInfo(section);
        var features = await GetFeaturesAsync(fetchInfo);
        return features;
    }

    private async Task<double> GetAdditionalSearchSizeAroundAsync(TileInfo tileInfo, IMapRenderer renderer, MSection section, RenderService renderService)
    {
        double additionalSearchSize = 0;

        for (int col = -1; col <= 1; col++)
        {
            for (int row = -1; row <= 1; row++)
            {
                var size = await GetAdditionalSearchSizeAsync(CreateTileInfo(tileInfo, col, row), renderer, section, renderService);
                additionalSearchSize = Math.Max(additionalSearchSize, size);
            }
        }

        return additionalSearchSize;
    }

    private static TileInfo CreateTileInfo(TileInfo tileInfo, int col, int row)
    {
        var tileIndex = new TileIndex(tileInfo.Index.Col + col, tileInfo.Index.Row + row, tileInfo.Index.Level);
        var tileExtent = new Extent(
            tileInfo.Extent.MinX + tileInfo.Extent.Width * col,
            tileInfo.Extent.MinY + tileInfo.Extent.Height * row,
            tileInfo.Extent.MaxX + tileInfo.Extent.Width * col,
            tileInfo.Extent.MaxY + tileInfo.Extent.Height * row);
        return new TileInfo
        {
            Index = tileIndex,
            Extent = tileExtent,
        };
    }

    private async Task<double> GetAdditionalSearchSizeAsync(TileInfo tileInfo, IMapRenderer renderer, MSection section, RenderService renderService)
    {
        if (!_searchSizeCache.TryGetValue(tileInfo.Index, out var result))
        {
            double tempSize = 0;

            var layerStyles = _layer.Style.GetStylesToApply(section.Resolution);
            foreach (var style in layerStyles)
            {
                if (renderer.TryGetStyleRenderer(style.GetType(), out var styleRenderer))
                {
                    if (styleRenderer is IFeatureSize featureSize)
                    {
                        if (featureSize.NeedsFeature)
                        {
                            var features = await GetFeaturesAsync(tileInfo);
                            foreach (var feature in features)
                            {
                                tempSize = Math.Max(tempSize, featureSize.FeatureSize(style, renderService, feature));
                            }
                        }
                        else
                        {
                            tempSize = featureSize.FeatureSize(style, renderService, null);
                        }
                    }
                }
            }

            result = ConvertToCoordinates(tempSize, section.Resolution);
            _searchSizeCache[tileInfo.Index] = result;
        }

        return result;
    }

    private static double ConvertToCoordinates(double tempSize, double resolution)
    {
        return tempSize * resolution * 0.5; // I need to load half the Size more of the Features
    }

    private async Task<IEnumerable<IFeature>> GetFeaturesAsync(FetchInfo fetchInfo)
    {
        var dataSource = GetDataSource();
        if (dataSource != null)
        {
            return await dataSource.GetFeaturesAsync(fetchInfo);
        }

        return _layer.GetFeatures(fetchInfo.Extent, fetchInfo.Resolution);
    }

    // The layer's DataSource is read on every fetch, not once in the constructor, because it can be
    // replaced after the RasterizingTileLayer was created (issue #2486). The projecting wrapper is
    // kept until the source or its CRS changes, so it is not rebuilt for every tile.
    private IProvider? GetDataSource()
    {
        if (_layer is not ILayerDataSource<IProvider> { DataSource: { } dataSource })
            return null;

        var projected = _projectedDataSource;
        if (projected is not null && ReferenceEquals(projected.Source, dataSource) && projected.Crs == dataSource.CRS)
            return projected.Provider;

        IProvider provider = !string.IsNullOrEmpty(dataSource.CRS) && dataSource.CRS != Schema.Srs
            ? new ProjectingProvider(dataSource, _projection) { CRS = Schema.Srs }
            : dataSource;

        // The search sizes were measured on the features of the previous source.
        _searchSizeCache.Clear();
        _projectedDataSource = new ProjectedDataSource(dataSource, dataSource.CRS, provider);
        return provider;
    }

    private sealed record ProjectedDataSource(IProvider Source, string? Crs, IProvider Provider);

    public ITileSchema Schema => _tileSchema;
    public string Name => _layer.Name;
    public Attribution Attribution => _attribution;

    public static Viewport ToViewport(MSection section)
    {
        return new Viewport(
            section.Extent.Centroid.X,
            section.Extent.Centroid.Y,
            section.Resolution,
            0,
            section.ScreenWidth,
            section.ScreenHeight);
    }

    public async Task<IDictionary<string, IEnumerable<IFeature>>> GetFeatureInfoAsync(Viewport viewport, ScreenPosition screenPosition)
    {
        var result = new Dictionary<string, IEnumerable<IFeature>>();
        var tileInfos = Schema.GetTileInfos(viewport.ToExtent().ToExtent(), viewport.Resolution);
        var worldPosition = viewport.ScreenToWorld(screenPosition);
        var tileInfo = tileInfos.FirstOrDefault(f =>
            f.Extent.MinX <= worldPosition.X && f.Extent.MaxX >= worldPosition.X && f.Extent.MinY <= worldPosition.Y && f.Extent.MaxY >= worldPosition.Y);

        if (tileInfo == null)
            return result;

        var layer = await CreateRenderLayerAsync(tileInfo, _defaultRenderer, _renderService);
        var renderLayer = layer.RenderLayer;
        List<ILayer> renderLayers = [renderLayer];

        var mapInfo = _defaultRenderer.GetMapInfo(screenPosition, viewport, renderLayers, _renderService);
        if (mapInfo.Feature is null)
        {
            mapInfo = await RemoteMapInfoFetcher.GetRemoteMapInfoAsync(screenPosition, viewport, renderLayers);
        }

        var mapInfoRecords = mapInfo.MapInfoRecords;
        if (mapInfoRecords != null)
        {
            foreach (var group in mapInfoRecords.GroupBy(f => f.Layer.Name))
            {
                result[group.Key] = group.Select(f => f.Feature).ToArray();
            }
        }

        return result;
    }
}
