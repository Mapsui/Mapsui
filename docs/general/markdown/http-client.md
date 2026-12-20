---
title: Supplying the HttpClient
description: How to give Mapsui your own HttpClient, so that caching, logging, proxies and tests are configured in one place.
---

# Supplying the HttpClient

By default every Mapsui provider creates its own `HttpClient`. With `Mapsui.Fetcher.HttpClientSettings.HttpClient` your app supplies one client that Mapsui uses for all its requests: tiles, WMS, WFS, ArcGIS, images and fonts from http(s) sources, and `GetCachedBytesAsync`. Caching, logging, retries, proxies, authentication and test recordings then go in the handler chain of that client, in one place.

## Set it at startup

Set the client once, before you create layers and providers:

```csharp
var httpClient = new HttpClient();
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MyApp/1.0 (https://example.com/contact)");

Mapsui.Fetcher.HttpClientSettings.HttpClient = httpClient;
```

When the setting is null, which is the default, every provider creates its own client, as before.

## What to know

- **Mapsui never disposes the client.** Your app creates it and disposes it, if needed.
- **The client needs a User-Agent in `DefaultRequestHeaders`.** BruTile refuses tile requests when neither the client's `DefaultRequestHeaders` nor the request has a User-Agent. One added in a handler does not count, because BruTile checks before the request is sent. Mapsui does not fall back to its own client.
- **Provider credentials and proxy settings are not used.** Configure them on the handler of your client instead, for instance `HttpClientHandler.Credentials` and `HttpClientHandler.Proxy`.
- **Provider headers and time-outs still apply.** The headers and user agent a provider is configured with are added to each request, and the provider's time-out applies on top of the client's own `Timeout`.
- **A client passed to a `TileLayer` constructor takes precedence** over this setting.
- **Persistent caches of the providers are still consulted first.**

## Example: behind a proxy

When the map stays empty on a machine behind a proxy, give the handler of your client the proxy, and the credentials if the proxy asks for them:

```csharp
using System.Net;
using System.Net.Http;

var handler = new HttpClientHandler
{
    Proxy = new WebProxy("http://proxy.example.com:8080")
    {
        // The Windows account of the user. Use a NetworkCredential for a separate proxy account.
        Credentials = CredentialCache.DefaultCredentials,
    },
    UseProxy = true,
};

var httpClient = new HttpClient(handler);
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MyApp/1.0 (https://example.com/contact)");
Mapsui.Fetcher.HttpClientSettings.HttpClient = httpClient;
```

Without a supplied client, which includes Mapsui versions before 5.4, the clients that Mapsui and BruTile create use the default proxy of .NET: the system proxy on Windows, or the `HTTPS_PROXY` and `HTTP_PROXY` environment variables. That default sends no credentials. Set it once at startup, before you create layers:

```csharp
// Keep the system proxy and send the user's credentials to it.
HttpClient.DefaultProxy.Credentials = CredentialCache.DefaultCredentials;

// Or use another proxy.
HttpClient.DefaultProxy = new WebProxy("http://proxy.example.com:8080")
{
    Credentials = CredentialCache.DefaultCredentials,
};
```

`HttpClient.DefaultProxy` changes the proxy for every `HttpClient` in your app that does not set its own.

## Example: a caching handler

A `DelegatingHandler` sees every request Mapsui sends. This one keeps responses of GET requests in memory:

```csharp
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;

public class MemoryCacheHandler(HttpMessageHandler innerHandler) : DelegatingHandler(innerHandler)
{
    private readonly ConcurrentDictionary<string, byte[]> _cache = new();

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get || request.RequestUri is null)
            return await base.SendAsync(request, cancellationToken);

        var key = request.RequestUri.AbsoluteUri;
        if (!_cache.TryGetValue(key, out var bytes))
        {
            using var response = await base.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
                return new HttpResponseMessage(response.StatusCode);
            bytes = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            _cache[key] = bytes;
        }

        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) };
    }
}
```

Use it when you create the client:

```csharp
var httpClient = new HttpClient(new MemoryCacheHandler(new HttpClientHandler()));
httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("MyApp/1.0 (https://example.com/contact)");
Mapsui.Fetcher.HttpClientSettings.HttpClient = httpClient;
```

The same pattern works for logging, retries, or recording and replaying responses in tests.
