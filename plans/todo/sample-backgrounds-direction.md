---
title: Backgrounds for samples and tests (direction)
status: proposed
date: 2026-12-19
pull-requests: https://github.com/Mapsui/Mapsui/pull/3472 (adds this document and the recordings it wants to shrink)
---

# Backgrounds for samples and tests

This is a direction, not a staged plan. It says where the samples and their tests should move, and leaves the concrete choices open. When work starts, it becomes a plan with stages, and the rules that come out of it go into `docs/general/markdown/working-with-samples.md`.

## Summary

- About 80 samples show an OpenStreetMap background that is not what the sample is about. The rendering tests therefore need recorded tiles for all of them: 506 files, 11.5 MB, of the 712 recorded responses.
- Direction: samples whose subject is not the background use either **one shared, stored tile set** or **no tiles at all**. Recorded responses stay for the samples that are about a real service (WMS, WFS, WMTS, ArcGIS, Bing).
- This changes how many samples look, so the maintainer reviews the result sample by sample.

## How it came about

1. The rendering tests render each sample to an image and compare it with a reference image.
2. Samples that use real servers change when the server's data changes, so their responses were stored: first in sqlite caches, then as plain-file recordings (#3472).
3. Each step was logical, but the result is a folder with hundreds of tiles that most tests do not care about. A new contributor would not expect it.

## Direction

### One shared tile set

- A fixed set of OpenStreetMap tiles in the repository, stored as plain files, not sqlite, so that it also works in WebAssembly.
- OpenStreetMap, not another imagery set, because the samples show OpenStreetMap when users run them. The tests then look like the real thing.
- In the tests, the samples get the stored set. In the sample apps and on the website they keep using the live OpenStreetMap servers. The swap belongs in the test set-up, for example in the HTTP recorder, not in the sample code.
- **Samples do not zoom in beyond the deepest stored level.** No stretched, blurry tiles in reference images. Samples that zoom in further today are zoomed out, or move to the option below.
- How deep the set goes is open. The whole world costs four times as much per level: levels 0 to 4 are 341 tiles, 0 to 5 are 1365, 0 to 6 are 5461. A variant to weigh: the whole world to a modest level, and a deeper pyramid for one chosen area that samples zoom in on, which costs few tiles per level.

### No tiles where the sample is not about tiles

- A sample about a widget, a style or a layer collection does not need a tile background. The recent observable layer collection samples already have none.
- Such samples get a plain reference background. What that is, is open: nothing, a grid, or a simple polygon of the world from data that is already embedded.
- New samples start without a tile background unless tiles are part of what they show.

### What keeps recorded responses

- Samples that demonstrate a real service or format: WMS, WFS, WMTS, ArcGIS, Bing, tiled WMS, TMS.
- For those, the recording is the test data, and the record/replay handler of #3472 stays the mechanism.

## What it gives

- The recordings shrink from about 700 files to about 200.
- Tests stop depending on data they do not test.
- A new contributor sees one small tile set with a clear purpose, and recordings only where a real service is the subject.

## Open points

- Depth and area of the shared tile set, and its size in the repository.
- The plain reference background: nothing, a grid, or a world polygon.
- Which samples go to which group. This needs the maintainer's eye: every moved sample gets a new reference image.
- OpenStreetMap's licence and tile usage policy for storing a tile set in the repository: attribution, and how the set is produced.
- Whether the sample apps also get an offline mode that uses the stored set.
- Removing the recorded OpenStreetMap tiles afterwards does not shrink the Git history; see [shrink repository binary history](shrink-repository-binary-history.md).
