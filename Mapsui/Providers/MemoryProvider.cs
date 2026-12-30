using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using Mapsui.Layers;

namespace Mapsui.Providers;

/// <summary>
/// A thread-safe in-memory data source. Features can be added, removed and cleared
/// while features are being fetched or searched.
/// </summary>
public class MemoryProvider : IProvider
{
    private readonly object _lock = new();
    private volatile Snapshot _snapshot;
    private double _symbolSize = 64;
    private string? _crs;

    /// <summary>
    /// Initializes a new instance of the MemoryProvider
    /// </summary>
    public MemoryProvider()
    {
        _snapshot = new Snapshot([], null);
    }

    /// <summary>
    /// Initializes a new instance of the MemoryProvider
    /// </summary>
    /// <param name="feature">Feature to be in this dataSource</param>
    public MemoryProvider(IFeature feature)
    {
        ArgumentNullException.ThrowIfNull(feature);
        _snapshot = new Snapshot([feature], feature.Extent);
    }

    /// <summary>
    /// Initializes a new instance of the MemoryProvider
    /// </summary>
    /// <param name="features">Features to be included in this dataSource</param>
    public MemoryProvider(IEnumerable<IFeature> features)
    {
        ArgumentNullException.ThrowIfNull(features);
        var array = features.ToArray();
        _snapshot = new Snapshot(array, GetExtent(array));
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

            _snapshot = new Snapshot(newFeatures, GetExtent(newFeatures));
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

            _snapshot = new Snapshot(newFeatures, GetExtent(newFeatures));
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

        // The array of the current snapshot is never modified after publication,
        // so it can be enumerated without locking.
        var features = _snapshot.Features;

        fetchInfo = new FetchInfo(fetchInfo);
        // Use a larger extent so that symbols partially outside of the extent are included
        var biggerBox = fetchInfo.Extent?.Grow(fetchInfo.Resolution * SymbolSize * 0.5);
        var result = features.Where(f => f != null && (f.Extent?.Intersects(biggerBox) ?? false)).ToList();
        return Task.FromResult((IEnumerable<IFeature>)result);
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
        var found = _snapshot.Features.FirstOrDefault(f => object.Equals(f[fieldName], value));
        if (found == null) return false;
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

    internal static MRect? GetExtent(IReadOnlyList<IFeature> features)
    {
        MRect? box = null;
        foreach (var feature in features)
        {
            if (feature.Extent == null) continue;
            box = box == null
                ? feature.Extent
                : box.Join(feature.Extent);
        }
        return box;
    }

    /// <summary>
    /// Immutable state of the provider. A new instance is published for each change,
    /// so readers always observe a consistent state without locking.
    /// </summary>
    private sealed class Snapshot(IFeature[] features, MRect? boundingBox)
    {
        public IFeature[] Features { get; } = features;
        public IReadOnlyList<IFeature> ReadOnlyFeatures { get; } = Array.AsReadOnly(features);
        public MRect? BoundingBox { get; } = boundingBox;
    }
}
