---
title: HTTP client injection in version 6
status: proposed
date: 2026-12-18
---

# HTTP client injection in version 6

## Summary

- In version 6 every provider and tile layer that makes HTTP requests requires an `HttpClient` as a constructor parameter, so code that does not supply one does not compile. Mapsui never creates or disposes a client.
- Classes that use only local data need no client: `MemoryLayer`, `MemoryProvider`, the file-based providers, and a tile layer on a local tile source such as MBTiles.
- The old per-provider cache hooks become compile errors that name the replacement.
- Caching for apps becomes one `DelegatingHandler` on the injected client: one way to cache every request.
- **Breaking:** yes, every item below. This is why it is not in 5.x.

## Depends on

[Generic HTTP caching for samples and tests (5.x)](../done/generic-http-caching-for-samples-and-tests.md). That plan holds the analysis (every HTTP request path, where today's caching falls short) and delivers in 5.x:

- A public static setting where the app hands Mapsui an `HttpClient`.
- Record/replay of all HTTP in the rendering regression tests, so the changes below can be made with the tests as a safety net.

Start this plan after that one is released.

## Why

- Today thirteen places in the library create their own `HttpClient`, with timeouts of 10, 90 and 100 seconds and credentials, proxy and headers set per provider in different ways.
- Caching exists as a parameter or static per provider (`IUrlPersistentCache`, `DefaultCache`), is missing on several request paths, and uses a second key scheme for tiles.
- A class that creates an `HttpClient` must dispose it and so becomes disposable itself, and so does whatever holds it. Injection ends that chain: whoever creates the client disposes it.

## Changes

- Mark `WmsProvider.DefaultCache`, `WFSProvider.DefaultCache`, `OpenStreetMap.DefaultCache` and every member with an `IUrlPersistentCache` parameter (WMS, WFS, ArcGIS, `TmsTileSourceBuilder`, `CapabilitiesHelper`, `ArcGisLegend`) `[Obsolete(..., error: true)]`. The message says what to write instead. Delete them in a later major version.
- The same for the `getBytesAsync` delegate parameters on `WmsProvider` and `Client`.
- Make `HttpClientUtil` internal.
- Every provider and tile layer that makes HTTP requests takes a required `HttpClient` constructor parameter: non-nullable, with no overload without it, so forgetting it is a compile error. Passing `null` only gives a nullable warning, so the constructor also throws `ArgumentNullException`. The class keeps a reference to the client and never disposes it. The two `TileLayer` classes stop creating and disposing their own client (`Mapsui.Tiling/Layers/TileLayer.cs:79`, `:124`), which removes one reason for them to be disposable.
- `TileLayer` serves both web and local tile sources, so it gets two constructors: `TileLayer(IHttpTileSource, HttpClient)` with the required client, and `TileLayer(ILocalTileSource)` without one. The compiler then asks for a client only where one is used. The same split applies to the tile layer in `Mapsui.Experimental.VectorTiles` and its feature tile sources (`IFeatureHttpTileSource`, `ILocalFeatureTileSource`). A constructor that takes the general `ITileSource` does not stay, because it could not tell whether a client is needed.
- Providers and layers that never make HTTP requests (`MemoryLayer`, `MemoryProvider`, shapefile, GeoTIFF and other file-based providers) do not change.
- The static setting `HttpClientSettings.HttpClient` from 5.x is no longer a default for providers: a provider uses only the client it was given. What happens to the static itself (kept for the requests below, or replaced by the `RenderService` client) is decided when the work starts.
- Requests that have no constructor to take a client, such as images and fonts from http(s) sources in styles and `GetCachedBytesAsync`, use a client on `RenderService`, which `Map` owns. This cannot be a compile-time requirement, because many maps never fetch http images. When an http image or font is fetched and no client is set, Mapsui throws an error that names the setting, the first time it happens. It does not fall back to a client of its own: a default client has no User-Agent, so BruTile would refuse its tile requests anyway, later and less clearly.
- The per-provider credentials, proxy and header settings go: they are configuration of the injected client.
- Document the intended use for apps, and for their coding agents: one long-lived `HttpClient` per server that needs its own credentials, proxy, headers or cache, on a `SocketsHttpHandler` with `PooledConnectionLifetime` set, so a client that a layer holds for a long time still picks up DNS changes. Apps that already use `IHttpClientFactory` call `CreateClient(name)` and pass the result.
- One timeout default for all providers instead of 10 s, 90 s and 100 s (behaviour change).
- `IUrlPersistentCache` and the URL half of `SqlitePersistentCache` become a caching `DelegatingHandler` in `Mapsui.Extensions`: the one way for apps to cache everything.
- BruTile's tile-keyed `IPersistentCache<byte[]>` stays; it is BruTile's API and is still the right tool for offline tile stores.

## Decisions

Taken with the maintainer on 18 December 2026.

- **Injection, not ownership.** Mapsui does not create or dispose the `HttpClient` it is given. Avoiding new disposable classes outweighs convenience.
- **Old cache hooks: obsolete as compile error in 6.0,** with the replacement in the message, because that is discoverable at the moment of upgrading. Deleted in a later major version.
- **Credentials and proxy are the app's configuration** of the client it injects, with named clients as the documented way.

Taken with the maintainer on 19 December 2026.

- **A required constructor parameter, not a fallback.** A provider without a client is a compile error, not a provider that quietly uses a client nobody configured. Failing early beats a workaround that half works. Holding a reference to an injected client is fine; what is avoided is owning it.
- **A client only where HTTP is used.** A layer or provider on local data is never asked for a client. Raised by charlenni in review of this plan; it led to the two `TileLayer` constructors.
- **No silent default client** for the requests that cannot take a constructor parameter: a clear error when a client is needed and missing.
- **`HttpClient`, not a factory.** `IHttpClientFactory` comes from the `Microsoft.Extensions.Http` package, which brings dependency injection, logging and options with it: too heavy a dependency for every Mapsui user. `PooledConnectionLifetime` solves what a factory solves for long-lived clients (DNS changes). A Mapsui interface of its own would add an abstraction that apps must implement for no gain.

## Open questions

- Technical, to settle when the work starts: whether the 5.x static `HttpClientSettings.HttpClient` stays in version 6 as the source of the `RenderService` client, or is replaced by a property on `RenderService` or `Map`. Either way it is no longer a default for providers.
