---
title: Generic HTTP caching for samples and tests (5.x)
status: done
date: 2026-12-18
pull-requests: https://github.com/Mapsui/Mapsui/pull/3462 (stopgap exclusion of the WFS samples, separate work), https://github.com/Mapsui/Mapsui/pull/3468, https://github.com/Mapsui/Mapsui/pull/3470, https://github.com/Mapsui/Mapsui/pull/3471, https://github.com/Mapsui/Mapsui/pull/3472
---

# Generic HTTP caching for samples and tests

## Outcome

Done on 21 December 2026. Both 5.x stages are merged: the network guard and per-sample time limit (#3468), the app-supplied `HttpClient` (#3470), the sqlite URL cache keyed on URL and post data (#3471), and the plain-file recordings that replaced `CacheHelper` and the sample `DefaultCache` statics (#3472). The decision is recorded in `docs/decisions/0004-one-http-seam-and-recorded-tests.md`, and the rule in *No network in tests* in the architecture principles.

Left over, none of which keeps this plan open:

- Reducing `[Retry(5)]` on the regression tests (stage 1, step 8) waits for a record of how often the retries are used: see [Keeping a record of what happens in test runs](../todo/test-run-observations-direction.md).
- How to record responses is documented on the rendering test page only, not elsewhere in `docs/` (stage 1, step 7).
- BruTile 6.0.0 `KnownTileSources.Create` ignores `persistentCache` for the Bing sources. Mapsui no longer depends on it, but it is not yet reported to BruTile.
- The breaking part is [HTTP client injection in version 6](../todo/http-client-injection-v6.md), still proposed.

## Summary

- The rendering regression tests are supposed to run without the network. They do not: every cache hook falls through to the live server on a miss, silently. Nobody sees a miss until the server dies.
- That is what happened on 17-18 December 2026. The two samples that use `vogis.cnv.at` have missed the cache on every run since 1 September 2025. The live server answered, so nothing failed. Now it is down, each run waits three times about 21 seconds for a connection, and the CI hang detector (60 seconds) kills the whole Windows test run.
- Worse: the reference images of those two samples are blank white. The tests have been comparing an empty map with an empty map since September 2025.
- The cause is structural, not a WFS bug: the cache key is the exact URL, a miss is not an error, and each provider and sample has its own hook.

## Recommendation

One HTTP seam in the library, and a record/replay handler in the tests. Two steps in 5.x, covered by this plan, and one in version 6 with its own plan:

1. **Now, tests only (5.x, no library change):** a network guard in the test project. Any request that is not served from a cache fails within milliseconds with the host name in the test failure. This alone would have turned the CI outage into one clear failing test in September 2025.
2. **5.x, additive library change (not breaking):** one public setting where the app hands Mapsui the `HttpClient` to use for everything. Mapsui calls it and never disposes it. The tests inject a client with a record/replay handler. The per-sample `DefaultCache` statics and `CacheHelper` disappear from samples and tests.
3. **Version 6 (breaking), see [HTTP client injection in version 6](../todo/http-client-injection-v6.md):** the per-provider `IUrlPersistentCache` parameters and `DefaultCache` statics become compile errors with a message that names the replacement. Providers take an injected `HttpClient`. Caching for apps becomes one `DelegatingHandler`.

Why this and not the alternatives: all HTTP in the library, including the BruTile tile fetches, already goes through an `HttpClient` that Mapsui code creates (see the table below). So one seam covers everything, and it can be added without breaking anything.

## Current state

### How the caching works

- `SqlitePersistentCache` (`Mapsui.Extensions/Cache/SqlitePersistentCache.cs:14`) implements two unrelated interfaces in one sqlite file:
  - BruTile's `IPersistentCache<byte[]>`: table `Tile`, key `(Level, Col, Row)`. No URL in the key, so one file can serve only one tile source.
  - Mapsui's `IUrlPersistentCache` (`Mapsui/Cache/IUrlPersistentCache.cs:3`): table `UrlCache`, key `Url` (exact string).
- The test project holds 12 sqlite files in `Tests/Mapsui.Rendering.Skia.Tests/Resources/Cache/`, copied to the output folder on build.
- `CacheHelper.InitCaches()` (`Tests/Mapsui.Rendering.Skia.Tests/Helpers/CacheHelper.cs:18`) assigns them to 13 static `DefaultCache` properties: 2 in the library (`WmsProvider`, `WFSProvider`), 1 in `Mapsui.Tiling` (`OpenStreetMap`), 10 on sample classes.
- Every hook has the same shape: look in the cache; on a miss do the real request and store the answer. The store goes to the copy in `bin/`, never to the repository.
- Recording new responses is manual and undocumented: run the test with a live server, then copy the sqlite file from `bin/` back to `Resources/Cache/`.

### Every HTTP request path

| Request | Code | Cache can intercept today | Timeout |
|---|---|---|---|
| Raster tiles (OSM, Bing, WMTS, TMS, tiled WMS) | `Mapsui.Tiling/Layers/TileLayer.cs:155` passes its `HttpClient` to BruTile | Yes, BruTile `persistentCache` on the tile source; each sample wires it by hand | 100 s default |
| Same, HTTP client | `Mapsui.Tiling/Layers/TileLayer.cs:56` | Constructor parameter `httpClient` | caller's |
| Vector tiles (experimental) | `Mapsui.Experimental.VectorTiles/Tiling/TileLayer.cs:126` | Same as raster tiles | 100 s default |
| OSM tile source | `Mapsui.Tiling/OpenStreetMap.cs:15` | Static `OpenStreetMap.DefaultCache` | |
| TMS capabilities | `Mapsui.Tiling/Layers/TmsTileSourceBuilder.cs:20` | Parameter, only if the tile cache also implements `IUrlPersistentCache` (a cast) | 100 s default |
| WMTS capabilities | sample code, `Samples/.../DataFormats/WmtsSample.cs:36`, `WMTS/WmtsZurichSample.cs:34` | Sample static, same cast | 100 s default |
| WMTS capabilities (Michelin) | `Samples/.../WMTS/WmtsMichellinSample.cs:25` | **No.** Sample creates its own `HttpClient`; live request on every test run | 100 s default |
| WMS GetCapabilities | `Mapsui/Providers/Wms/Client.cs:266` | Static `WmsProvider.DefaultCache` or parameter | 100 s default |
| WMS GetMap | `Mapsui/Providers/Wms/WmsProvider.cs:353`, HTTP at `:575` | Static or parameter; also a `getBytesAsync` delegate | 10 s |
| WMS legend images | `Mapsui/Providers/Wms/WmsProvider.cs:502` | **No.** Calls the fetch delegate directly, skips the cache | 10 s |
| WMS GetFeatureInfo | `Mapsui/Providers/Wms/GetFeatureInfo.cs:89` | **No** | configurable |
| WFS GetCapabilities, DescribeFeatureType, GetFeature | `Mapsui.Nts/Providers/Wfs/Utilities/HttpClientUtil.cs:90` | Static `WFSProvider.DefaultCache` or parameter | 90 s |
| ArcGIS capabilities | `Mapsui.ArcGIS/CapabilitiesHelper.cs:105` | Constructor parameter, no static | configurable |
| ArcGIS dynamic map | `Mapsui.ArcGIS/DynamicProvider/ArcGISDynamicProvider.cs:163` | Constructor parameter | configurable |
| ArcGIS image service | `Mapsui.ArcGIS/ImageServiceProvider/ArcGISImageServiceProvider.cs:131` | Constructor parameter | configurable |
| ArcGIS legend | `Mapsui.ArcGIS/DynamicProvider/ArcGISLegend.cs:74` | Constructor parameter | |
| ArcGIS identify | `Mapsui.ArcGIS/DynamicProvider/ArcGISIdentify.cs:71` | **No** | configurable |
| Images from `http(s)` sources | `Mapsui/Styles/ImageFetcher.cs:98` | **No** (an internal overload takes a handler, used by one unit test) | 100 s default |
| Fonts from `http(s)` sources | `Mapsui/Styles/FontSourceCache.cs:45`, via `ImageFetcher` | **No** | 100 s default |
| Generic "cached bytes" helper | `Mapsui/Extensions/CacheExtensions.cs:11` | Is itself the hook | 100 s default |
| VecTiles.NET style, tiles, sprites, glyphs | third-party package, `Samples/.../Tiles/VecTilesSample.cs:35` | **No**, the package owns its HTTP. Excluded from the regression run for that reason (`MapRegressionTests.AlwaysExcludedSamples`) | unknown |

Thirteen places in the library create an `HttpClient`; only the two tile layers accept one from outside.

### Where it falls short

- **A miss is silent.** Every hook goes to the network on a miss. A test cannot tell a cache hit from a live answer.
- **The key is the exact URL.** WMS and WFS URLs contain the viewport as floating-point numbers. Any change to the navigator, the fetch margin, the screen size or the request format orphans the stored entry. Nothing reports it.
- **Failures are swallowed.** `Layer.FetchAsync` (`Mapsui/Layers/Layer.cs:146`) logs the exception and the test renders whatever is there.
- **Blank reference images pass.** A sample that fetched nothing still matches a reference image that was recorded with nothing.
- **One hook per provider and per sample.** `CacheHelper` must be kept in step by hand. It already is not: `NullifyCaches` (`CacheHelper.cs:39`) forgets `WmtsSample`, and `ArcGISDynamicServiceSample` shares another sample's file.
- **Samples carry test plumbing.** Seven sample classes and the three classes in `Samples/Mapsui.Samples.Common/PersistentCaches/` have a static `DefaultCache` that exists only for the tests. Users read samples as example code.
- **`[Retry(5)]`** on the regression test (`MapRegressionTests.cs:88`) multiplies every slow failure by five.
- **Stores only grow.** `WmsSample.sqlite` holds 380 entries, 357 for one host. There is no way to see which are still used. Each re-record rewrites a binary file of megabytes in git.
- **Two defects in `SqlitePersistentCache`:**
  - `UrlCache` has primary key `Url` only (`:79-86`), while lookup is by URL and post data (`:213`). Two POST requests to the same URL with different bodies overwrite each other.
  - `Find(url, postData)` (`:210-222`) dereferences a null row when an expiry time is set and the URL is absent.
- **Exclusions hide the same problem.** `ArcGISImageServiceSample` is excluded with "Changes and we did not cache the reponse in the sqlite yet" (`MapRegressionTests.cs:66`), although a cache file for it exists.

## The WFS cache miss: root cause

Measured by running the two tests locally on 18 December 2026 with the server down.

- `Wfs2_0Sample` and `WfsPointsSample` each make three kinds of request. GetCapabilities and DescribeFeatureType are served from `WfsSample.sqlite`. **GetFeature misses.**
- The entry was stored, but under a different URL. `WfsSample.sqlite` was last recorded for these samples on 6 and 12 April 2024:

| | Stored in April 2024 | Requested today |
|---|---|---|
| Bounding box | `-35264 255536` to `-34336 256264` | `-34916 255809` to `-34684 255991` |
| Filter, WFS 1.1.0 (`WfsPointsSample`) | `<PropertyName>` in the `ogc` namespace | same |
| Filter, WFS 2.0.0 (`Wfs2_0Sample`) | `<PropertyName>` in the `ogc` namespace | `<ValueReference>` in the `fes/2.0` namespace |

- **Cause 1, both samples:** commit `71456d66d` (1 September 2025, "Update WFS samples because they were affected by the Navigator changes") changed the sample viewport from resolution 1 to 0.25. The bounding box is part of the URL, so the stored entry no longer matches.
- **Cause 2, `Wfs2_0Sample` only:** commit `66740827b` (27 October 2026, "Send a Filter Encoding 2.0 filter for WFS 2.0 GetFeature") changed the filter XML. Even with the old viewport this sample would now miss.
- Post data is not involved: both samples set `GetFeatureGetRequest = true`.
- **Why nobody noticed:** the live server answered, the answer was written to the `bin/` copy, and the test passed.
- **The reference images are blank.** Commit `d3bc1f6ef` (1 September 2025, "Update images") replaced images showing dozens of red points by blank white ones. Both tests still "pass" today with the server down, after about 64 seconds each.
- **Why CI dies:** the test host refreshes data three times per sample (`SampleHelper.cs:28`, `:35`, `:42`). Each refresh waits about 21 seconds for the TCP connection to fail. That is 63 seconds without output, and CI runs with `--blame-hang-timeout:60s` (`.github/workflows/dotnet.yml:97`). The 90-second `HttpClient` timeout in `HttpClientUtil.cs:126` is not even reached.
- The same mechanism can hit every other WMS and WFS sample. Their entries were recorded for viewports of 2022 to 2024. Which of them still hit is unknown until a miss is made visible (first step of the plan).

## Options

### A. One HTTP seam in the library, record/replay handler in the tests

The app injects the `HttpClient`; Mapsui uses it for every request. Tests inject a client whose handler replays recorded responses.

- **Library API:** one new public static setting that holds an `HttpClient` supplied by the app. Each of the thirteen call sites uses it when it is set. When it is not set, the call site does what it does today, so nothing changes.
- **Disposal:** whoever creates the client disposes it. Mapsui only calls it. No Mapsui class becomes disposable because of HTTP.
- **Credentials, proxy, headers:** with an injected client these are the app's configuration, not Mapsui's. The per-provider settings keep working on the old path only.
- **Breaking:** no. Additive in 5.x. Removing the old hooks later is breaking and belongs in version 6.
- **Cache miss in tests:** the replay handler throws at once with method and URL, and records the miss. The test fails with the list of missed URLs. It never reaches the network.
- **Recording:** `MAPSUI_HTTP_MODE=record` plus a test filter. The handler forwards misses to the real server and stores the answer. Re-recording a sample first clears that sample's entries, so nothing goes stale.
- **Covers:** every row in the table except VecTiles.NET.
- **Test rewrite:** `CacheHelper` is replaced by one set-up fixture. The test body gets one assert. About fifteen sample files lose their `DefaultCache` lines. Recordings are converted or re-made once.
- **Cost:** a static in the core, which the architecture principles discourage. It is the only non-breaking way; version 6 adds constructor injection and keeps the static only as the default.

### B. Keep the per-provider hooks, complete and unify them

Add a cache parameter to the paths that lack one (WMS legend and GetFeatureInfo, ArcGIS identify, images, fonts), route all through `CacheExtensions`.

- **Library API:** five or more new optional parameters or statics. Not breaking.
- **Cache miss in tests:** can be made to fail by a test-only `IUrlPersistentCache` whose `Find` throws. Only on hooked paths.
- **Recording:** as today.
- **Does not solve:** the number of hooks grows instead of shrinking; samples keep their statics; sample-owned and third-party HTTP stays outside; tiles keep a second key scheme.
- **Verdict:** more of what "was never built properly". Not recommended.

### C. Samples and tests only, no library change

- **Network guard:** the test assembly sets `HttpClient.DefaultProxy` to a small in-process listener that refuses every request and remembers the host. Every `HttpClient` in the process uses it, including BruTile, sample-owned clients and VecTiles.NET. A request that is not served from a cache fails in milliseconds and the test fails with "uncached request to vogis.cnv.at:443". For HTTPS the guard sees the host only; the full URL is in the Mapsui log line.
- **Replay:** stays on the existing hooks. Paths without a hook cannot be replayed, so those samples must use embedded data or be excluded.
- **Breaking:** no library change at all.
- **Recording:** an environment variable switches the guard off.
- **How far it gets:** "no network, fail fast, clear message": fully. "One clear way to cache": not at all.
- **Rejected variant:** a replaying HTTPS proxy. It needs a trusted root certificate on every developer machine and CI runner.
- **Verdict:** the right first step, not the end state. The guard stays useful under option A as a second line of defence for third-party HTTP.

## Recommended staged plan

### Stage 1: make misses visible (5.x, tests and samples only)

Not breaking. No library change.

1. Add the network guard (option C) to `Mapsui.Rendering.Skia.Tests`, first in report-only mode. Run the full suite once and list every sample that reaches the network.
2. For each sample on that list, choose: re-record with today's URLs (server alive), move to embedded data, or exclude with the reason.
3. Switch the guard to failing. Add a per-test time limit well under the 60-second hang detector.
4. Fail the regression test when the sample logged a fetch error, so a blank map cannot pass.
5. Fix `WmtsMichelinSample`: capabilities from an embedded resource or through the existing cache.
6. Fix `CacheHelper.NullifyCaches` (the missing `WmtsSample`).
7. Document recording in `.agents/skills/regression-tests/SKILL.md` and `docs/`.
8. Reduce `[Retry(5)]` once the suite has run without network for a while.

The two `vogis.cnv.at` samples stay excluded from the tests until the server is back; then record fresh responses and fresh reference images (the current ones are blank). See *Decisions*.

Done on 19 December 2026: the server answered again, so both samples are listed in the sample apps again, recorded, and back in the regression tests with reference images that show the points.

#### Stage 1 progress (18 Dec 2026)

Done, in one pull request together with this plan and the version 6 plan:

- `NetworkGuard` in the test project sends every request through a local proxy that answers 403 and records the URL. The regression test fails with the list of blocked URLs. Steps 1 and 3 went straight to failing, because the report-only run showed only seven samples.
- `MAPSUI_TEST_NETWORK=allow` lifts the guard, for recording. `MapLiveTests` lifts it for its own fixture.
- A 30-second limit per sample; the slowest sample takes 6 seconds. It throws instead of asserting, so `[Retry(5)]` does not repeat a hang.
- `RegressionMapControl.Dispose` now disposes the map, like the real map controls. Before, maps of earlier tests kept fetching: `GpsTrackSample` requested tiles during all later tests, which made the report-only run show 113 failures.
- What reached the network, and the fix:
  - Bing samples (`VirtualEarthSample`, `MbTilesOverlaySample`, `PerformanceWidgetSample`): `KnownTileSources.Create` in BruTile 6.0.0 ignores `persistentCache` for the Bing sources, so these always fetched live although their tiles were cached. The samples now set `PersistentCache` themselves. To report to BruTile.
  - `GpsTrackSample`, `CustomLayerMatrixSample`: 55 OpenStreetMap tiles recorded.
  - `WfsOgcFilterSample`: one GetFeature response recorded.
  - `WmtsMichelinSample` (step 5): the capabilities now go through the existing `Michelin` cache, like `WmtsSample`. The level 0 tile returns a server error at Michelin itself, so it is on a short list of unavailable requests in the test.
- Step 6 done.
- Recording into the sqlite files grew the Git history by about 0.9 MB, measured.

Still open: step 7 for `docs/` beyond the rendering test page, and step 8. Step 8 waits for a record of how often the retries are used; see [Keeping a record of what happens in test runs](../todo/test-run-observations-direction.md).

Step 4 done on 19 December 2026: the regression test fails when the sample logs an error, any error and not only a fetch error. The full suite logged none, apart from the one `LoggingWidgetSample` logs on purpose.

### Stage 2: the HTTP seam (5.x, additive)

Not breaking: new public API only, default behaviour unchanged.

1. Add the public setting in the core and make the thirteen `HttpClient` creations use the injected client when it is set (`Mapsui`, `Mapsui.Nts`, `Mapsui.ArcGIS`, `Mapsui.Tiling`, `Mapsui.Experimental.VectorTiles`). Never dispose the injected client.
2. Test project: one `HttpClient`, created and disposed by the test fixture, over a `DelegatingHandler` with modes replay, record and live. Key: method, URL, hash of the body. Per-host rules strip API keys and rotating subdomains from the key (Bing), so no secret lands in the repository.
3. Storage: plain files instead of sqlite. One index file per sample (request to content hash) and one shared folder of response files named by hash. Shared tiles are stored once, a re-record gives a small readable diff, and unused files can be found by a script.
4. Convert the `UrlCache` rows of the existing sqlite files (they are keyed by URL already). Re-record tiles from the live servers.
5. Remove `CacheHelper`, the sample `DefaultCache` statics and `Samples/Mapsui.Samples.Common/PersistentCaches/`. `Mapsui.Samples.Common` has no package id, so this is not a public API change; verify before removing.
6. Fix the two `SqlitePersistentCache` defects (bug fixes, not breaking).
7. Write the decision record in `docs/decisions/` and a "no network in tests" rule in the architecture principles.

#### Stage 2 progress (18 Dec 2026)

- Step 1: `HttpClientSettings.HttpClient`, in pull request #3470.
- Steps 2 to 5, 7: in the pull request that follows #3470.
  - `HttpRecorder` in the test project, modes replay, record and live through `MAPSUI_TEST_NETWORK`. The network guard stays as the second line.
  - Recordings in `Resources/HttpRecordings`: 95 sample indexes, 712 response files, about 18 MB, mostly OpenStreetMap tiles.
  - Step 4 went further than planned: the tiles were not re-recorded from the live servers but converted from the sqlite files, with the URL that the tile source builds for each tile index. The bytes are the same, so no reference image changed. The converter is in the history of that pull request and removed again.
  - Samples that fetched capabilities themselves use `SampleHttpClient`, which is the app's client when one is set. `WmsSample.sqlite` moved to `Mapsui.Samples.Common/GeoData/Cache`, because `WmsProjectionTilingSample` ships it as its own data.
  - The Bing workaround (setting `PersistentCache` after `KnownTileSources.Create`) is gone with the sample statics.
- Step 6: a separate pull request, because it is a library fix that users of `SqlitePersistentCache` get regardless of the tests.

### After that: version 6

The breaking part is a plan of its own: [HTTP client injection in version 6](../todo/http-client-injection-v6.md).

## Risks and limits

- `HttpClient.DefaultProxy` behaviour is taken from the .NET documentation, not yet tried in this repository. Spike it first; the fallback is a proxy address on a closed port, which fails fast but cannot name the host.
- Recordings identify the sample by a static "current sample". That holds while the regression tests run one at a time, as they do now.
- VecTiles.NET cannot be replayed until the package accepts an `HttpClient` or handler. Only the guard covers it.
- A dead server cannot be re-recorded. Samples in the regression run need a server that is alive on the day the viewport or request format changes, or embedded data.

## Decisions

Taken with the maintainer on 18 December 2026.

- **The two samples on `vogis.cnv.at` stay.** The Windows CI job passed on 15 December 2026, so the server answered then; the outage may be temporary. Revisit if it stays down for weeks. Hiding broken samples from users is separate work, see `plans/todo/hide-samples-per-platform.md` (on its own branch).
- **The HTTP setting of stage 2 is public.** Users get the same means to test and to configure HTTP as Mapsui's own tests.
- **Injection, not ownership.** Mapsui does not create or dispose the `HttpClient` it is given. Avoiding new disposable classes outweighs convenience.
- **Nothing is marked obsolete in 5.x,** because a warning breaks builds that treat warnings as errors. What happens to the old cache hooks is in the version 6 plan.
- **Recordings in the repository are the main mechanism,** for everything a sample fetches, tiles included. Running the tests then calls no outside server, for CI and for anyone who clones the repository. Data embedded in the samples assembly is for small fixed files only.
- **Plain files, not sqlite,** for the recordings.

## Open questions

- None at the moment. Stage 1 produces the list of samples with stale recordings; choices per sample come up then.
