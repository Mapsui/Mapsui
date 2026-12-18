// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.Http;

namespace Mapsui.Fetcher;

/// <summary>
/// Lets the app give Mapsui the <see cref="System.Net.Http.HttpClient"/> to use for its requests.
/// </summary>
/// <remarks>
/// <para>
/// When <see cref="HttpClient"/> is set, Mapsui sends its requests through it: tiles, WMS, WFS, ArcGIS,
/// images and fonts from http(s) sources, and <c>GetCachedBytesAsync</c>. This gives the app one place
/// for caching, logging, retries, proxies, authentication and tests, with a <see cref="DelegatingHandler"/>
/// in the client's handler chain. When it is not set, every provider creates its own client, as before.
/// </para>
/// <para>
/// Mapsui never disposes this client. The app creates it and disposes it, if needed.
/// </para>
/// <para>
/// With a client set:
/// <list type="bullet">
/// <item>The credentials and proxy settings of the providers are not used. They belong to the handler of the
/// app's client.</item>
/// <item>Give the client a User-Agent in its <see cref="HttpClient.DefaultRequestHeaders"/>. Tile requests fail
/// without one, because BruTile checks for it before sending, unless the tile source sets one itself. A
/// <c>TileLayer</c> adds its default user agent only to the client it creates itself.</item>
/// <item>The headers and user agent a provider is configured with are still sent, on each request.</item>
/// <item>The time-outs of the providers still apply, in addition to the client's own
/// <see cref="HttpClient.Timeout"/>.</item>
/// <item>A client passed to a <c>TileLayer</c> constructor takes precedence over this one.</item>
/// <item>Persistent caches of the providers are still consulted first.</item>
/// </list>
/// </para>
/// </remarks>
public static class HttpClientSettings
{
    /// <summary>
    /// The client Mapsui uses for its requests, or null to let each provider create its own client.
    /// Set it at startup, before creating layers and providers.
    /// </summary>
    public static HttpClient? HttpClient { get; set; }
}
