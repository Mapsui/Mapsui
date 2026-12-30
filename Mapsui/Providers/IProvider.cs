// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

// This file was originally created by Morten Nielsen (www.iter.dk) as part of SharpMap
using System.Collections.Generic;
using System.Threading.Tasks;
using Mapsui.Layers;

namespace Mapsui.Providers;

/// <summary>
/// Interface for data providers
/// </summary>
public interface IProvider
{
    /// <summary>
    /// The coordinate reference system (CRS) of the features that <see cref="GetFeaturesAsync"/> returns, and of
    /// <see cref="GetExtent"/>, for example "EPSG:4326".
    /// </summary>
    /// <remarks>
    /// This is a label. It tells the user of the provider in which coordinate system the data is. Setting it
    /// does not convert anything: a provider with CRS "EPSG:4326" returns lon/lat coordinates. To show such
    /// data on a map in another coordinate system, wrap the provider in a <see cref="ProjectingProvider"/>, or
    /// convert the coordinates yourself before you add them. It can stay null when the data is in the
    /// coordinate system of the map and no projection is involved. An implementation must not return features
    /// in another coordinate system than its CRS says, because the <see cref="ProjectingProvider"/> would then
    /// convert them a second time. See https://mapsui.com/v5/projections/.
    /// </remarks>
    string? CRS { get; set; }

    /// <summary>
    /// <see cref="MRect"/> of data set
    /// </summary>
    /// <returns>BoundingBox</returns>
    MRect? GetExtent();

    Task<IEnumerable<IFeature>> GetFeaturesAsync(FetchInfo fetchInfo);
}
