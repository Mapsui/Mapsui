// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mapsui.Fetcher;

// Sends a request through the client of HttpClientSettings. Mapsui.Nts sees it through InternalsVisibleTo;
// Mapsui.ArcGIS compiles this file in as a linked file, so that it can stay internal.
internal static class SharedHttpClient
{
    /// <summary>The app's client, or null when the provider should use its own.</summary>
    public static HttpClient? Client => HttpClientSettings.HttpClient;

    /// <summary>
    /// Sends the request with the given headers and user agent, and a time-out on top of the client's own.
    /// The response content is buffered, so it can be read after the time-out has ended.
    /// </summary>
    public static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpRequestMessage request,
        int timeoutMilliseconds = 0, IEnumerable<KeyValuePair<string, string>>? headers = null, string? userAgent = null)
    {
        if (userAgent != null)
            request.Headers.TryAddWithoutValidation("User-Agent", userAgent);

        if (headers != null)
        {
            foreach (var header in headers)
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        if (timeoutMilliseconds <= 0)
            return await client.SendAsync(request, HttpCompletionOption.ResponseContentRead).ConfigureAwait(false);

        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(timeoutMilliseconds));
        return await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellation.Token).ConfigureAwait(false);
    }
}
