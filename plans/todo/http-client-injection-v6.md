---
title: HTTP client injection in version 6
status: proposed
date: 2026-12-18
---

# HTTP client injection in version 6

## Summary

- In version 6 every provider and tile layer gets its `HttpClient` injected. Mapsui never creates or disposes one for a provider.
- The old per-provider cache hooks become compile errors that name the replacement.
- Caching for apps becomes one `DelegatingHandler` on the injected client: one way to cache every request.
- **Breaking:** yes, every item below. This is why it is not in 5.x.

## Depends on

[Generic HTTP caching for samples and tests (5.x)](generic-http-caching-for-samples-and-tests.md). That plan holds the analysis (every HTTP request path, where today's caching falls short) and delivers in 5.x:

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
- Every provider and tile layer takes an injected `HttpClient` and never disposes it. The two `TileLayer` classes stop creating and disposing their own client (`Mapsui.Tiling/Layers/TileLayer.cs:79`, `:124`), which removes one reason for them to be disposable.
- The static setting from the 5.x plan stays as the default for a provider that was given no client.
- The per-provider credentials, proxy and header settings go: they are configuration of the injected client.
- Document the intended use for apps, and for their coding agents: register named clients with `IHttpClientFactory` (one per server that needs its own credentials, proxy, headers or cache) and pass the named client to the provider. Design point to settle first: accept an `HttpClient` only, or also a factory, since a client held for the life of a layer does not pick up handler rotation. Taking `IHttpClientFactory` in the core would add a dependency on `Microsoft.Extensions.Http`.
- One timeout default for all providers instead of 10 s, 90 s and 100 s (behaviour change).
- `IUrlPersistentCache` and the URL half of `SqlitePersistentCache` become a caching `DelegatingHandler` in `Mapsui.Extensions`: the one way for apps to cache everything.
- BruTile's tile-keyed `IPersistentCache<byte[]>` stays; it is BruTile's API and is still the right tool for offline tile stores.

## Decisions

Taken with the maintainer on 18 December 2026.

- **Injection, not ownership.** Mapsui does not create or dispose the `HttpClient` it is given. Avoiding new disposable classes outweighs convenience.
- **Old cache hooks: obsolete as compile error in 6.0,** with the replacement in the message, because that is discoverable at the moment of upgrading. Deleted in a later major version.
- **Credentials and proxy are the app's configuration** of the client it injects, with named clients as the documented way.

## Open questions

- None for the maintainer yet. The `HttpClient`-or-factory design point above is a technical call to make when the work starts.
