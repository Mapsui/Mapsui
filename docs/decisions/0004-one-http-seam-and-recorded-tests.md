---
title: "0004: One HTTP seam, recorded responses in tests"
status: accepted
---

# 0004: One HTTP seam, recorded responses in tests

Status: accepted for Mapsui 5.x, December 2026. The breaking follow-up for version 6 is in `plans/todo/http-client-injection-v6.md`.

## Context

The rendering regression tests were meant to run without the network, but every cache hook fell through to the live server on a miss, without a warning. Each provider and each sample had its own hook: thirteen `DefaultCache` statics, wired by hand in a test helper, and twelve sqlite files keyed by the exact URL. When the server of two WFS samples went down in December 2026, the CI test run hung, and it turned out that those samples had missed their cache for over a year and compared blank images.

## Decision

- **One seam in the library.** `Mapsui.Fetcher.HttpClientSettings.HttpClient` is a public static setting. When the app sets it, every HTTP request of Mapsui goes through that client. Mapsui never creates or disposes it. It is additive: when it is not set, nothing changes.
- **Recorded responses in the tests.** The rendering test assembly sets that client to a record/replay handler. A request without a recording fails the test with its URL. A network guard on `HttpClient.DefaultProxy` refuses whatever bypasses the handler.
- **Plain files, not sqlite.** One index per sample maps method, URL and body hash to a response file named by the hash of its content. Shared tiles are stored once, a re-record gives a readable diff, and recording a sample replaces its index, so stale entries disappear.
- **Samples carry no test plumbing.** The sample `DefaultCache` statics and `CacheHelper` are gone; samples that fetch something themselves use the app's client too.

## Consequences

- Recording is one environment variable (`MAPSUI_TEST_NETWORK=record`) and a test filter; the files are written to the source folder.
- A server that is down cannot be re-recorded. A sample whose request changes then needs a live server on that day, embedded data, or an exclusion with the reason.
- Third-party packages with their own HTTP stack, such as VecTiles.NET, are only covered by the guard, not by replay.
- The library's own `DefaultCache` statics and cache parameters stay in 5.x and are not marked obsolete; version 6 replaces them.
