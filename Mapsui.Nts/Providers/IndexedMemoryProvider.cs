using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Mapsui.Layers;
using Mapsui.Nts.Extensions;
using Mapsui.Projections;
using Mapsui.Providers;
using NetTopologySuite.Index.Strtree;

namespace Mapsui.Nts.Providers;

/// <summary>
/// A thread-safe in-memory data source with a spatial index. Features can be added,
/// removed and cleared while features are being fetched or searched.
/// The spatial index and the lookup dictionaries are built lazily and discarded
/// with the snapshot when features change.
/// Features are stored internally in <see cref="StorageCrs"/>. When <see cref="CRS"/> is set
/// to another supported CRS, features are converted to the storage CRS when they are added
/// and converted back when they are returned through <see cref="Features"/>, TryGet
/// or <see cref="BoundingBox"/>. In that case the returned features are clones -
/// compare features by <see cref="IFeature.Id"/>, not by reference.
/// </summary>
public class IndexedMemoryProvider : IProvider
{
    /// <summary>The CRS in which features are stored internally.</summary>
    public const string StorageCrs = MemoryProvider.StorageCrs;

    private readonly object _lock = new();
    private volatile Snapshot _snapshot;
    private double _symbolSize = 64;
    private string? _crs = StorageCrs;

    /// <summary>
    /// Initializes a new instance of the IndexedMemoryProvider
    /// </summary>
    public IndexedMemoryProvider()
    {
        _snapshot = new Snapshot([], null);
    }

    /// <summary>
    /// Initializes a new instance of the IndexedMemoryProvider.
    /// The feature is assumed to be in <see cref="StorageCrs"/>.
    /// </summary>
    /// <param name="feature">Feature to be in this dataSource</param>
    public IndexedMemoryProvider(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        var stored = ConvertToStorageCrs(feature);
        _snapshot = new Snapshot([stored], stored.Extent);
    }

    /// <summary>
    /// Initializes a new instance of the IndexedMemoryProvider.
    /// The features are assumed to be in <see cref="StorageCrs"/>. To add features in another CRS,
    /// set <see cref="CRS"/> first and use <see cref="Add"/> or <see cref="AddRange"/>.
    /// </summary>
    /// <param name="features">Features to be included in this dataSource</param>
    public IndexedMemoryProvider(IEnumerable<IFeature> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var array = ConvertToStorageCrs(features);
        _snapshot = new Snapshot(array, MemoryProvider.GetExtent(array));
    }

    /// <summary>
    /// Gets the features this data source contains.
    /// When <see cref="CRS"/> differs from <see cref="StorageCrs"/>, the features are converted
    /// back to <see cref="CRS"/> and returned as clones - compare features by <see cref="IFeature.Id"/>.
    /// </summary>
    public IReadOnlyList<IFeature> Features
    {
        get
        {
            var crs = CRS;
            return IsStorageCrs(crs) ? _snapshot.ReadOnlyFeatures : _snapshot.GetConvertedFeatures(crs);
        }
    }

    /// <summary>
    /// The symbol size used to grow the extent when fetching features
    /// </summary>
    public double SymbolSize
    {
        get
        {
            lock (_lock) return _symbolSize;
        }
        set
        {
            lock (_lock) _symbolSize = value;
        }
    }

    /// <summary>
    /// The spatial reference ID (CRS) of the public feature API (Features, TryGet, BoundingBox).
    /// Defaults to <see cref="StorageCrs"/>.
    /// Set CRS before adding features: added features are assumed to be in this CRS
    /// and are converted to <see cref="StorageCrs"/> on insertion.
    /// </summary>
    public string? CRS
    {
        get
        {
            lock (_lock) return _crs;
        }
        set
        {
            lock (_lock) _crs = value;
        }
    }

    /// <summary>
    /// Adds a feature to this data source
    /// </summary>
    /// <param name="feature">Feature to add, assumed to be in <see cref="CRS"/></param>
    public void Add(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        var stored = ConvertToStorageCrs(feature);
        lock (_lock)
        {
            var features = _snapshot.Features;
            var newFeatures = new IFeature[features.Length + 1];
            Array.Copy(features, newFeatures, features.Length);
            newFeatures[^1] = stored;

            var box = _snapshot.BoundingBox;
            var extent = stored.Extent;
            if (extent != null)
                box = box == null ? extent : box.Join(extent);

            _snapshot = new Snapshot(newFeatures, box);
        }
    }

    /// <summary>
    /// Adds a collection of features to this data source
    /// </summary>
    /// <param name="features">Features to add, assumed to be in <see cref="CRS"/></param>
    public void AddRange(IEnumerable<IFeature> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var additions = ConvertToStorageCrs(features);
        if (additions.Length == 0) return;
        lock (_lock)
        {
            var current = _snapshot.Features;
            var newFeatures = new IFeature[current.Length + additions.Length];
            Array.Copy(current, newFeatures, current.Length);
            Array.Copy(additions, 0, newFeatures, current.Length, additions.Length);

            var box = _snapshot.BoundingBox;
            foreach (var feature in additions)
            {
                var extent = feature.Extent;
                if (extent != null)
                    box = box == null ? extent : box.Join(extent);
            }

            _snapshot = new Snapshot(newFeatures, box);
        }
    }

    /// <summary>
    /// Removes a feature from this data source. Features are matched by reference or,
    /// when the Id is not 0, by <see cref="IFeature.Id"/> - so clones returned by
    /// <see cref="Features"/> or TryGet can be removed as well.
    /// </summary>
    /// <param name="feature">Feature to remove</param>
    /// <returns>true if the feature was found and removed</returns>
    public bool Remove(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        lock (_lock)
        {
            var features = _snapshot.Features;
            var index = IndexOfFeature(features, feature);
            if (index < 0) return false;

            var newFeatures = new IFeature[features.Length - 1];
            Array.Copy(features, 0, newFeatures, 0, index);
            Array.Copy(features, index + 1, newFeatures, index, features.Length - index - 1);

            _snapshot = new Snapshot(newFeatures, MemoryProvider.GetExtent(newFeatures));
            return true;
        }
    }

    /// <summary>
    /// Removes a collection of features from this data source. Features are matched by reference
    /// or, when the Id is not 0, by <see cref="IFeature.Id"/>.
    /// </summary>
    /// <param name="features">Features to remove</param>
    /// <returns>The number of features that were found and removed</returns>
    public int RemoveRange(IEnumerable<IFeature> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var removals = features.ToArray();
        if (removals.Length == 0) return 0;
        lock (_lock)
        {
            var referenceSet = new HashSet<IFeature>(removals);
            var idSet = new HashSet<long>(removals.Where(f => f.Id != 0).Select(f => f.Id));
            var current = _snapshot.Features;

            var removed = 0;
            foreach (var feature in current)
            {
                if (referenceSet.Contains(feature) || (feature.Id != 0 && idSet.Contains(feature.Id)))
                    removed++;
            }
            if (removed == 0) return 0;

            var newFeatures = new IFeature[current.Length - removed];
            var target = 0;
            foreach (var feature in current)
            {
                if (!referenceSet.Contains(feature) && (feature.Id == 0 || !idSet.Contains(feature.Id)))
                    newFeatures[target++] = feature;
            }

            _snapshot = new Snapshot(newFeatures, MemoryProvider.GetExtent(newFeatures));
            return removed;
        }
    }

    /// <summary>
    /// Removes all features from this data source
    /// </summary>
    public void Clear()
    {
        lock (_lock)
        {
            if (_snapshot.Features.Length > 0)
                _snapshot = new Snapshot([], null);
        }
    }

    /// <summary>
    /// Returns the features in the storage CRS (<see cref="StorageCrs"/>), without conversion.
    /// </summary>
    public virtual Task<IEnumerable<IFeature>> GetFeaturesAsync(FetchInfo fetchInfo)
    {
        ArgumentNullException.ThrowIfNull(fetchInfo);
        ArgumentNullException.ThrowIfNull(fetchInfo.Extent);

        var snapshot = _snapshot;

        fetchInfo = new FetchInfo(fetchInfo);
        // Use a larger extent so that symbols partially outside of the extent are included
        var biggerBox = fetchInfo.Extent?.Grow(fetchInfo.Resolution * SymbolSize * 0.5);

        var fetchExtent = biggerBox?.ToEnvelope();
        IEnumerable<IFeature> result = snapshot.Index.Query(fetchExtent);
        return Task.FromResult(result);
    }

    /// <summary>
    /// Search for a feature. When <see cref="CRS"/> differs from <see cref="StorageCrs"/>,
    /// the found feature is converted back to <see cref="CRS"/> and returned as a clone -
    /// compare features by <see cref="IFeature.Id"/>.
    /// </summary>
    /// <param name="fieldName">Name of the field to search in. This is the key of the T dictionary</param>
    /// <param name="value">Value to search for</param>
    /// <param name="feature">The feature with the matching value, or null if no feature matches</param>
    /// <returns>true if a feature with the matching value was found</returns>
    public bool TryGet(string fieldName, object? value, [MaybeNullWhen(false)] out IFeature feature)
    {
        feature = null;
        if (value == null) return false;
        var lookup = _snapshot.GetLookup(fieldName);
        if (!lookup.TryGetValue(value, out var found)) return false;
        feature = ConvertToPublicCrs(found);
        return true;
    }

    /// <summary>
    /// BoundingBox of the data set in the storage CRS (<see cref="StorageCrs"/>).
    /// Mapsui internals rely on EPSG:3857 values here. Use <see cref="BoundingBox"/>
    /// for the bounding box in <see cref="CRS"/>.
    /// </summary>
    /// <returns>BoundingBox</returns>
    public MRect? GetExtent()
    {
        return _snapshot.BoundingBox;
    }

    /// <summary>
    /// BoundingBox of the data set in <see cref="CRS"/>. When <see cref="CRS"/> differs
    /// from <see cref="StorageCrs"/>, the extent is converted back and returned as a clone.
    /// </summary>
    public MRect? BoundingBox
    {
        get
        {
            var extent = _snapshot.BoundingBox;
            if (extent == null) return null;
            var crs = CRS;
            if (IsStorageCrs(crs)) return extent;
            var clone = new MRect(extent);
            ProjectionDefaults.Projection.Project(StorageCrs, crs, clone);
            return clone;
        }
    }

    private static bool IsStorageCrs([NotNullWhen(false)] string? crs) =>
        string.IsNullOrEmpty(crs) || crs == StorageCrs;

    private static bool IsSameFeature(IFeature candidate, IFeature feature) =>
        ReferenceEquals(candidate, feature) || (candidate.Id != 0 && candidate.Id == feature.Id);

    private static int IndexOfFeature(IReadOnlyList<IFeature> features, IFeature feature)
    {
        for (var i = 0; i < features.Count; i++)
        {
            if (IsSameFeature(features[i], feature))
                return i;
        }
        return -1;
    }

    private IFeature ConvertToStorageCrs(IFeature feature)
    {
        var crs = CRS;
        if (IsStorageCrs(crs)) return feature;
        var clone = (IFeature)feature.Clone();
        ProjectionDefaults.Projection.Project(crs, StorageCrs, clone);
        return clone;
    }

    private IFeature[] ConvertToStorageCrs(IEnumerable<IFeature> features)
    {
        var crs = CRS;
        if (IsStorageCrs(crs)) return features.ToArray();
        return features.Select(feature =>
        {
            var clone = (IFeature)feature.Clone();
            ProjectionDefaults.Projection.Project(crs, StorageCrs, clone);
            return clone;
        }).ToArray();
    }

    private IFeature ConvertToPublicCrs(IFeature feature)
    {
        var crs = CRS;
        if (IsStorageCrs(crs)) return feature;
        var clone = (IFeature)feature.Clone();
        ProjectionDefaults.Projection.Project(StorageCrs, crs, clone);
        return clone;
    }

    /// <summary>
    /// Immutable state of the provider. A new instance is published for each change,
    /// so readers always observe a consistent state without locking. The spatial
    /// index, the lookup dictionaries and the converted features belong to this snapshot
    /// and are built lazily on first use.
    /// </summary>
    private sealed class Snapshot(IFeature[] features, MRect? boundingBox)
    {
        private readonly object _indexLock = new();
        private readonly object _lookupLock = new();
        private readonly object _conversionLock = new();
        private volatile STRtree<IFeature>? _index;
        private volatile ConvertedFeatures? _converted;
        private Dictionary<string, Dictionary<object, IFeature>>? _lookups;

        public IFeature[] Features { get; } = features;
        public IReadOnlyList<IFeature> ReadOnlyFeatures { get; } = Array.AsReadOnly(features);
        public MRect? BoundingBox { get; } = boundingBox;

        public STRtree<IFeature> Index
        {
            get
            {
                var index = _index;
                if (index == null)
                {
                    lock (_indexLock)
                    {
                        index = _index;
                        if (index == null)
                        {
                            index = new STRtree<IFeature>();
                            foreach (var feature in Features)
                            {
                                var envelope = feature.Extent?.ToEnvelope();
                                index.Insert(envelope, feature);
                            }
                            _index = index;
                        }
                    }
                }
                return index;
            }
        }

        public Dictionary<object, IFeature> GetLookup(string fieldName)
        {
            lock (_lookupLock)
            {
                _lookups ??= new Dictionary<string, Dictionary<object, IFeature>>();
                if (!_lookups.TryGetValue(fieldName, out var lookup))
                {
                    lookup = new Dictionary<object, IFeature>();
                    foreach (var feature in Features)
                    {
                        var value = feature[fieldName];
                        if (value != null)
                            lookup[value] = feature;
                    }
                    _lookups[fieldName] = lookup;
                }
                return lookup;
            }
        }

        /// <summary>
        /// Returns the features converted from the storage CRS to the target CRS as clones.
        /// The result is cached per snapshot and target CRS.
        /// </summary>
        public IReadOnlyList<IFeature> GetConvertedFeatures(string targetCrs)
        {
            var converted = _converted;
            if (converted != null && converted.Crs == targetCrs)
                return converted.Features;
            lock (_conversionLock)
            {
                converted = _converted;
                if (converted == null || converted.Crs != targetCrs)
                {
                    var clones = new IFeature[Features.Length];
                    for (var i = 0; i < Features.Length; i++)
                    {
                        var clone = (IFeature)Features[i].Clone();
                        ProjectionDefaults.Projection.Project(StorageCrs, targetCrs, clone);
                        clones[i] = clone;
                    }
                    converted = new ConvertedFeatures(targetCrs, Array.AsReadOnly(clones));
                    _converted = converted;
                }
                return converted.Features;
            }
        }

        private sealed class ConvertedFeatures(string crs, IReadOnlyList<IFeature> features)
        {
            public string Crs { get; } = crs;
            public IReadOnlyList<IFeature> Features { get; } = features;
        }
    }
}
