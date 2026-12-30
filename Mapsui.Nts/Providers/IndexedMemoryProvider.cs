using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Mapsui.Layers;
using Mapsui.Nts.Extensions;
using Mapsui.Providers;
using NetTopologySuite.Index.Strtree;

namespace Mapsui.Nts.Providers;

/// <summary>
/// A thread-safe in-memory data source with a spatial index. Features can be added,
/// removed and cleared while features are being fetched or searched.
/// The spatial index and the lookup dictionaries are built lazily and discarded
/// with the snapshot when features change.
/// </summary>
public class IndexedMemoryProvider : IProvider
{
    private readonly object _lock = new();
    private volatile Snapshot _snapshot;
    private double _symbolSize = 64;
    private string? _crs;

    /// <summary>
    /// Initializes a new instance of the IndexedMemoryProvider
    /// </summary>
    public IndexedMemoryProvider()
    {
        _snapshot = new Snapshot([], null);
    }

    /// <summary>
    /// Initializes a new instance of the IndexedMemoryProvider
    /// </summary>
    /// <param name="feature">Feature to be in this dataSource</param>
    public IndexedMemoryProvider(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        _snapshot = new Snapshot([feature], feature.Extent);
    }

    /// <summary>
    /// Initializes a new instance of the IndexedMemoryProvider
    /// </summary>
    /// <param name="features">Features to be included in this dataSource</param>
    public IndexedMemoryProvider(IEnumerable<IFeature> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var array = features.ToArray();
        _snapshot = new Snapshot(array, MemoryProvider.GetExtent(array));
    }

    /// <summary>
    /// Gets the features this data source contains as a read-only snapshot.
    /// The snapshot is not modified when features are added, removed or cleared.
    /// </summary>
    public IReadOnlyList<IFeature> Features => _snapshot.ReadOnlyFeatures;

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

    /// <inheritdoc />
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
    /// Adds a feature to this data source.
    /// For adding more than a few features, use <see cref="AddRange"/> instead - it is more efficient.
    /// </summary>
    /// <param name="feature">Feature to add</param>
    public void Add(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        lock (_lock)
        {
            var features = _snapshot.Features;
            var newFeatures = new IFeature[features.Length + 1];
            Array.Copy(features, newFeatures, features.Length);
            newFeatures[^1] = feature;

            var box = _snapshot.BoundingBox;
            var extent = feature.Extent;
            if (extent != null)
                box = box == null ? extent : box.Join(extent);

            _snapshot = new Snapshot(newFeatures, box);
        }
    }

    /// <summary>
    /// Adds a collection of features to this data source
    /// </summary>
    /// <param name="features">Features to add</param>
    public void AddRange(IEnumerable<IFeature> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var additions = features.ToArray();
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
    /// Removes a feature from this data source
    /// </summary>
    /// <param name="feature">Feature to remove</param>
    /// <returns>true if the feature was found and removed</returns>
    public bool Remove(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        lock (_lock)
        {
            var features = _snapshot.Features;
            var index = Array.IndexOf(features, feature);
            if (index < 0) return false;

            var newFeatures = new IFeature[features.Length - 1];
            Array.Copy(features, 0, newFeatures, 0, index);
            Array.Copy(features, index + 1, newFeatures, index, features.Length - index - 1);

            _snapshot = new Snapshot(newFeatures, MemoryProvider.GetExtent(newFeatures));
            return true;
        }
    }

    /// <summary>
    /// Removes a collection of features from this data source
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
            var toRemove = new HashSet<IFeature>(removals);
            var current = _snapshot.Features;

            var removed = 0;
            foreach (var feature in current)
            {
                if (toRemove.Contains(feature)) removed++;
            }
            if (removed == 0) return 0;

            var newFeatures = new IFeature[current.Length - removed];
            var target = 0;
            foreach (var feature in current)
            {
                if (!toRemove.Contains(feature))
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
    /// Search for a feature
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
        feature = found;
        return true;
    }

    /// <summary>
    /// Search for a feature
    /// </summary>
    /// <param name="value">Value to search for</param>
    /// <param name="fieldName">Name of the field to search in. This is the key of the T dictionary</param>
    /// <returns>The feature with the matching value, or null if no feature matches</returns>
    [Obsolete("Use TryGet instead.")]
    public IFeature? Find(object? value, string fieldName)
    {
        return TryGet(fieldName, value, out var feature) ? feature : null;
    }

    /// <summary>
    /// BoundingBox of data set
    /// </summary>
    /// <returns>BoundingBox</returns>
    public MRect? GetExtent()
    {
        return _snapshot.BoundingBox;
    }

    private sealed class Snapshot(IFeature[] features, MRect? boundingBox)
    {
        private readonly object _indexLock = new();
        private readonly object _lookupLock = new();
        private volatile STRtree<IFeature>? _index;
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
    }
}
