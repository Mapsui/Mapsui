# Mapsui open-issue review, December 2026

A review of all issues that were open on 2026-12-12, done with AI assistance. Each issue was checked against the current code, PRs and docs, then kept open or closed with an explanatory comment.

- **Reviewed:** 159 issues (all open issues on 2026-12-12).
- **Closed:** 102. **Kept open:** 57.
- **Order:** by created date, oldest first, in batches of ten.
- **Advice** and **Confidence** are what the review proposed. Confidence was used for the later issues to decide which ones the maintainer reviewed individually (below 80%) and which were acted on directly; the earlier issues were all reviewed individually, so they have none. It says how sure the advice is right (95–100% verified directly, 80–94% strong evidence, 65–79% mixed, 50–64% close to a coin flip).
- **Decision** is what was done, taken from GitHub on 2026-12-13.
- Follow-ups: v6 ownership issues [#3451](https://github.com/Mapsui/Mapsui/issues/3451) (app owns the `Map`, `MapControl` not disposable) and [#2284](https://github.com/Mapsui/Mapsui/issues/2284) (`ILayer` not disposable); PRs [#3450](https://github.com/Mapsui/Mapsui/pull/3450) and [#3452](https://github.com/Mapsui/Mapsui/pull/3452).

## Batch 1: 2017-04-08 to 2018-04-16

Closed 7, kept 3.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2266](https://github.com/Mapsui/Mapsui/issues/2266) | 2017-04-08 | Add Sample to zoom to the extent of a set of points | Your own request for a sample (empty body). The thread drifted to clustering, which became #2265. | `Navigator.ZoomToBox` zooms to any extent; `GeoJsonSample` zooms to the extent of its features, and other samples do the same. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) · milestone Later |
| [#2264](https://github.com/Mapsui/Mapsui/issues/2264) | 2017-05-03 | Add sample showing heatmap | Heatmap layer or sample, like SharpMap's HeatLayer. | **Nothing** for heatmaps in the code or samples. | **Keep.** Could now be done as a sample with a custom layer renderer (#2920). | reviewed individually | 🟢 **Kept open** |
| [#2265](https://github.com/Mapsui/Mapsui/issues/2265) | 2017-05-03 | Add samples to show single icon representing a cluster of points BEFORE Zooming | Clustering of points into one symbol with a count. | `ClusteringSample` with a `ClusteringProvider` (grid-based, cached per level) and a cluster style. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#231](https://github.com/Mapsui/Mapsui/issues/231) | 2017-10-03 | Add HotSpot | Anchor a symbol at a point of the image other than its center. You suggested an offset relative to the symbol size. | `RelativeOffset` on point styles does exactly this, next to `Offset`. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) · milestone 1.X |
| [#261](https://github.com/Mapsui/Mapsui/issues/261) | 2017-12-15 | Widget HorizontalAlignment Stretch option | Let a widget stretch across the map width. | `HorizontalAlignment.Stretch` exists in `Mapsui.Widgets`. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#334](https://github.com/Mapsui/Mapsui/issues/334) | 2018-03-07 | Projection | 2018 discussion on how `Map.CRS`, layer CRS and transformations should relate. | `Map.CRS` and provider `CRS` with `ProjectingProvider`, `Mapsui.Projections`, a projections docs page and nine projection samples. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#346](https://github.com/Mapsui/Mapsui/issues/346) | 2018-03-15 | Redesign of HoverLayers/InfoLayers, and handling user input events | Replace `HoverLayers`/`InfoLayers` with input events, for dragging features. | `HoverLayers`/`InfoLayers` are gone. There is `IsMapInfoLayer` on layers, `Map.Tapped` and `Map.PointerMoved` events, and `EditManager` for editing and dragging. | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) |
| [#362](https://github.com/Mapsui/Mapsui/issues/362) | 2018-03-30 | Overlapping LabelStyles | Ranking and hiding labels that overlap. | No label collision in the core renderer. #383 and #1126 point here. | **Keep.** | reviewed individually | 🟢 **Kept open** |
| [#371](https://github.com/Mapsui/Mapsui/issues/371) | 2018-04-07 | Polygon fill should have fixed offset | Bitmap fill patterns stay fixed on screen while the polygon moves over them. | **Still a bug**: `PolygonRenderer` creates the bitmap shader without a translation to the polygon. Your 2023 fix idea conflicts with paint caching. | **Keep.** | reviewed individually | 🟢 **Kept open** |
| [#378](https://github.com/Mapsui/Mapsui/issues/378) | 2018-04-16 | Adding support for Ali Ashraf's vector tiles | Integrate AliFlux's vector tile renderer. | `Mapsui.Experimental.VectorTiles` builds on VexTile, which includes the renderer derived from AliFlux's work (`VexTile.Renderer.Mvt.AliFlux`). | **Close** as implemented in `Mapsui.Experimental.VectorTiles`. | reviewed individually | ✅ **Closed** (completed) |

## Batch 2: 2018-04-17 to 2019-03-02

Closed 8, kept 2.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#383](https://github.com/Mapsui/Mapsui/issues/383) | 2018-04-17 | Collision detection | Design Q&A about symbol and label collision for vector tiles. | No collision detection. `LabelStyle.CollisionDetection` was a dead flag that no renderer reads. | **Closed**, pointing to #362. The flag is marked obsolete in PR [#3450](https://github.com/Mapsui/Mapsui/pull/3450). | reviewed individually | ✅ **Closed** (completed). `LabelStyle.CollisionDetection` marked obsolete in PR [#3450](https://github.com/Mapsui/Mapsui/pull/3450). |
| [#387](https://github.com/Mapsui/Mapsui/issues/387) | 2018-04-18 | DataSource informing Layer about DataChanged | Let a provider tell its layer that its data changed. | `IDynamicProvider` (`IProvider` + `IDynamic`) exists since 2022; `Layer` subscribes to its `DataChanged`. | **Closed** as implemented. The 2024 request for change details needs a new issue. | reviewed individually | ✅ **Closed** (completed) |
| [#394](https://github.com/Mapsui/Mapsui/issues/394) | 2018-04-23 | TileLayer - surface worker count | Make the 4 tile fetch workers configurable. | Per-layer `FetchMachine` replaced by the central `DataFetcher` (#3032). | **Closed** as obsolete. | reviewed individually | ✅ **Closed** (completed) |
| [#2263](https://github.com/Mapsui/Mapsui/issues/2263) | 2018-04-23 | MapInfo | Window-relative click position for a Xamarin.iOS popover. | `ScreenPosition` only; built-in callouts exist. | **Closed** as not planned. | reviewed individually | ✅ **Closed** (completed) |
| [#411](https://github.com/Mapsui/Mapsui/issues/411) | 2018-05-14 | Fetching strategy | FYI on .NET Framework's connection limit and stale requests. | No such limit in .NET (Core); `DataFetcher` cancels stale fetches. | **Closed**. | reviewed individually | ✅ **Closed** (completed) |
| [#418](https://github.com/Mapsui/Mapsui/issues/418) | 2018-05-18 | Add spatial index | Spatial index for in-memory features. | `IndexedMemoryProvider` and `GeoJsonProvider` use STRtree. | **Closed** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#518](https://github.com/Mapsui/Mapsui/issues/518) | 2018-09-25 | World Wrap | Scroll endlessly around the date line. | Not implemented; asked for in 2023, 2024, 2025. | **Kept**. | reviewed individually | 🟢 **Kept open** |
| [#533](https://github.com/Mapsui/Mapsui/issues/533) | 2018-11-05 | Changing SVG Bitmaps from object type Stream to String | SVG detection missed files starting with `<?xml`. | `ImageSource` with `svg-content://` (#2894); `<?xml` is detected. | **Closed** as resolved. | reviewed individually | ✅ **Closed** (completed) |
| [#598](https://github.com/Mapsui/Mapsui/issues/598) | 2019-02-08 | How to draw layers with ordering priority? | Insert layers at a stable spot. | `LayerCollection` groups plus `AddOnTop`/`Move*` (#2762). | **Closed** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#621](https://github.com/Mapsui/Mapsui/issues/621) | 2019-03-02 | Question : how do you save the map? | Save and restore layers and user content. | Not supported. | **Kept** as a long-term idea. | reviewed individually | 🟢 **Kept open** |

## Batch 3: 2019-03-13 to 2021-08-07

Closed 7, kept 3.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#635](https://github.com/Mapsui/Mapsui/issues/635) | 2019-03-13 | Callouts | 2019 design discussion on what a built-in callout should offer: title/subtitle, owner-drawn content, arrow position, rounded corners. | `CalloutStyle` exists in core, with `CalloutStyleRenderer` in both Skia renderers. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#673](https://github.com/Mapsui/Mapsui/issues/673) | 2019-07-02 | Expose a way to change number of tile fetch workers | Same request as #394: more than 4 tile fetch workers. | Per-layer workers are gone; all fetching goes through the central `DataFetcher` (#3032). | **Close** as obsolete, like #394. | reviewed individually | ✅ **Closed** (completed) |
| [#695](https://github.com/Mapsui/Mapsui/issues/695) | 2019-09-09 | Owner drawn bitmap type | Let users draw a symbol themselves at render time. Your comment pointed to a generic custom-renderer mechanism. | `MapRenderer.RegisterStyleRenderer`, `RegisterPointStyleRenderer` and custom layer renderers (#2920) exist, with samples (`CustomStyleSample`, `CustomPointStyle*Sample`, `CustomLayerRendererSample`). | **Close** as implemented via custom renderers. | reviewed individually | ✅ **Closed** (completed) |
| [#783](https://github.com/Mapsui/Mapsui/issues/783) | 2020-01-25 | Refactor callout | Thread on moving callouts from Xamarin.Forms into Mapsui, drawn directly with Skia. | Done: `CalloutStyle` is drawn by the Skia renderer, not by a Forms view. | **Close** as done. | reviewed individually | ✅ **Closed** (completed) |
| [#967](https://github.com/Mapsui/Mapsui/issues/967) | 2020-07-23 | Enabling margin in GetMapInfo | Larger hit area for tapping small features on a tablet. You called it "a common request" in 2023. | **Still not done.** `GetMapInfo` takes a `margin` parameter, documented as "Extra hit area radius in pixels", but the Skia renderer **ignores it** and checks a single pixel. `MapControl` never passes a margin either. | **Keep.** Also fix the misleading doc comment, or implement the margin. | reviewed individually | 🟢 **Kept open** |
| [#976](https://github.com/Mapsui/Mapsui/issues/976) | 2020-08-11 | Mouse Wheel Zoom support on iPadOS | Zoom with a mouse wheel on an iPad. | `Mapsui.UI.iOS` has no scroll-wheel handling. The MAUI control zooms on SkiaSharp's `WheelChanged`, but it's unclear whether SkiaSharp raises that on iOS. | **Keep**, low priority. Small native fix: a `UIPanGestureRecognizer` with `AllowedScrollTypesMask`. | reviewed individually | 🟢 **Kept open** |
| [#1031](https://github.com/Mapsui/Mapsui/issues/1031) | 2020-12-11 | support for graticules | Show a grid when no background map is available, e.g. a 10 km grid. | `GridLayer` (added 2026-04) draws a reference grid in the map's CRS that zooms and pans with the map; there's a `GridLayerSample`. It's not a lat/lon graticule, but it covers the stated need. | **Close** as implemented by `GridLayer`. | reviewed individually | ✅ **Closed** (completed) |
| [#1072](https://github.com/Mapsui/Mapsui/issues/1072) | 2021-02-13 | WFS support | Check and update `WfsProvider` and the WFS sample. | `WFSProvider` in Mapsui.Nts, with `WfsSample`, `WfsGeometryFilterSample` and `WfsOgcFilterSample`. "Full support" has no concrete open item. | **Close**; specific WFS problems can get their own issues. | reviewed individually | ✅ **Closed** (completed) |
| [#1126](https://github.com/Mapsui/Mapsui/issues/1126) | 2021-05-10 | Labeling Streets | Labels rotated along the direction of a street. | Not supported in `LabelStyle`. Only the experimental vector-tile renderer draws text along a path. | **Keep.** Real feature gap, related to label placement (#362). | reviewed individually | 🟢 **Kept open** |
| [#1171](https://github.com/Mapsui/Mapsui/issues/1171) | 2021-08-07 | Consider making the library strong named | Strong-name the assemblies so strong-named projects can use them. | Mapsui now targets only `net8.0`/`net9.0`. Strong naming has no effect on .NET (Core); it only matters on .NET Framework, which Mapsui no longer supports. | **Close** as not planned. | reviewed individually | ✅ **Closed** (completed) |

## Batch 4: 2021-08-30 to 2022-01-23

Closed 9, kept 1.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#1184](https://github.com/Mapsui/Mapsui/issues/1184) | 2021-08-30 | ImageLayer: load multi-layer Geotiff files, SkiaRender slowly | Several GeoTIFF `ImageLayer`s were slow with the Skia renderer but fine with the WPF renderer. No sample data or follow-up. | The WPF renderer is gone and the Skia renderer has been largely rewritten since 2021. `GeoTiffProvider` and `GeoTiffSample` exist. | **Close** as stale. Ask for a new issue with a reproduction on the current version. | reviewed individually | ✅ **Closed** (completed) |
| [#1264](https://github.com/Mapsui/Mapsui/issues/1264) | 2021-10-10 | Implement cross-platform rectangle zoom | Your own request: ctrl+drag a rectangle to zoom, on all platforms, with a configurable key. | **Not implemented anywhere.** Even the WPF rectangle zoom is gone. `Navigator.ZoomToBox` exists, so only the drag interaction and the rectangle drawing are missing. | **Keep.** | reviewed individually | 🟢 **Kept open** · milestone 5.0 |
| [#1322](https://github.com/Mapsui/Mapsui/issues/1322) | 2021-10-31 | [XForms] MapView and MapControl inherit directly from Layout | Make the Xamarin.Forms `MapView` derive from `Layout` so its content can't be replaced. | Xamarin.Forms support is gone. The MAUI `MapView` now derives from `MapControl`. | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) |
| [#1329](https://github.com/Mapsui/Mapsui/issues/1329) | 2021-11-02 | Add equality operators to Point geometry | `==` and `!=` on `Mapsui.Geometries.Point`. You noted `MPoint` would benefit too. | `Mapsui.Geometries` was replaced by NTS. `MPoint` implements `IEquatable<MPoint>` and has `==`/`!=`. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#1360](https://github.com/Mapsui/Mapsui/issues/1360) | 2021-11-07 | What to make nullable and what not? | Your design notes for enabling nullable reference types. | `<Nullable>enable</Nullable>` is set repo-wide and the decisions are applied, e.g. nullable `CRS`. | **Close** as decided and done. | reviewed individually | ✅ **Closed** (completed) |
| [#1370](https://github.com/Mapsui/Mapsui/issues/1370) | 2021-11-10 | Remove CalloutStyle toggling samples and replace with Layer.Info toggling | A Xamarin.Forms sample bug (callout toggled twice) and a proposal for a per-layer `Info` event. | Xamarin.Forms samples are gone. Tapping is now handled cross-platform with `Map.Tapped` (`Map.Info` is kept for compatibility). | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) · milestone 5.0 |
| [#1400](https://github.com/Mapsui/Mapsui/issues/1400) | 2021-12-02 | Design proposal for animations | 2021 design for central, render-driven animations. | Implemented: `Mapsui.Animations` with `Animation` and `IAnimatable`, used by layers and the `Navigator`. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#1409](https://github.com/Mapsui/Mapsui/issues/1409) | 2021-12-06 | Add compiled code samples to the documentation | Include compiled sample code in the docs so it can't get outdated. | Done: `docs/codesamples/` has 159 pages generated by `Scripts/BuildSampleCodePages.ps1`, each including the compiled sample source with `[!code-csharp]`. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) |
| [#1448](https://github.com/Mapsui/Mapsui/issues/1448) | 2022-01-21 | Separate rendering process in two parts | Split rendering (create `SKPath` etc. once) from drawing (paint each frame). | Implemented: `IDrawable`, `DrawableCache`, `ITwoStepStyleRenderer` and `IDrawableStyleRenderer` in `Mapsui/Rendering`. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) · milestone 6.0 |
| [#1450](https://github.com/Mapsui/Mapsui/issues/1450) | 2022-01-23 | How to name the 'Layers'? | v4 naming for the projects then called `Mapsui.Layers.xxx`. | Decided long ago: the projects are now `Mapsui.Tiling`, `Mapsui.Nts`, `Mapsui.ArcGIS`, `Mapsui.Extensions`; no `Mapsui.Layers.*` remain. | **Close** as decided. | reviewed individually | ✅ **Closed** (completed) |

## Batch 5: 2022-02-09 to 2022-06-13

Closed 7, kept 3.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#1471](https://github.com/Mapsui/Mapsui/issues/1471) | 2022-02-09 | Further improvements to Mapsui.Nts | Felix Obermaier's NTS review: don't mutate coordinates directly (use `IEntireCoordinateSequenceFilter`), create geometries through `NtsGeometryServices`/`GeometryFactory` instead of constructors. | **Still applies.** `Geomorpher` and `CoordinateExtensions` set `X`/`Y` directly and call `GeometryChanged()` by hand; no `NtsGeometryServices` setup. | **Keep.** Concrete, still-valid to-do list. | reviewed individually | 🟢 **Kept open** |
| [#1478](https://github.com/Mapsui/Mapsui/issues/1478) | 2022-02-12 | Vector tile layers | charlenni asking for feedback on his VectorTileLayers project (2022). | Vector tiles now live in `Mapsui.Experimental.VectorTiles` (VexTile-based). | **Close**: the request for feedback was answered, and vector tile support has its own project now. | reviewed individually | ✅ **Closed** (completed) |
| [#1493](https://github.com/Mapsui/Mapsui/issues/1493) | 2022-02-15 | track and pins order on map | Xamarin.Forms 3.0.2: pins drawn under a track layer. | The reporter solved it with `Layers.Insert`. Xamarin.Forms is gone; layer groups exist now. | **Close** as resolved. | reviewed individually | ✅ **Closed** (completed) |
| [#1510](https://github.com/Mapsui/Mapsui/issues/1510) | 2022-02-18 | Offline map and zoom/unzoom causes app crash | NullReferenceException in `Mapsui.UI.Forms.MapView.HandlerTap`, 3.0.2. No answer to the follow-up question. | The Xamarin.Forms `MapView` no longer exists. | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) |
| [#1546](https://github.com/Mapsui/Mapsui/issues/1546) | 2022-03-15 | [Regression] Pin callout is not shown when user clicks on the pin | Xamarin.Forms pin callouts broken in 4.0 betas. | Xamarin.Forms is gone; the MAUI `MapView` has its own pin and callout code. | **Close** as outdated; ask for a new issue if it happens with the MAUI `MapView`. | reviewed individually | ✅ **Closed** (completed) |
| [#1575](https://github.com/Mapsui/Mapsui/issues/1575) | 2022-03-25 | Small polygon does not show up | A 1×1 world-unit polygon disappears when zoomed out, even its outline. | Not verified: it needs a render test. Nothing in the code clearly skips tiny polygons. | **Keep** for now. It's quick to check with a regression-test sample; close it if it renders. | reviewed individually | 🟢 **Kept open** |
| [#1577](https://github.com/Mapsui/Mapsui/issues/1577) | 2022-03-27 | Blank map on Xamarin Android using "Mapsui for Xamarin.Forms getting started" | Blank map with the Xamarin.Forms getting-started and the MvvmCross sample. | Both are gone; you removed the MvvmCross reference in 2022. | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) |
| [#1594](https://github.com/Mapsui/Mapsui/issues/1594) | 2022-04-27 | Proposal: Rename IProvider to IDataSource | Rename for clarity; breaks almost every user. One vote in favour. | Not done: `IProvider` and `IProviderExtended` remain. | **Your call.** My lean: close as not planned, because the break is large for a naming gain. Keep it if you want it for v6. | reviewed individually | ✅ **Closed** (not planned). Not renaming `IProvider`; new interfaces would be the better way. |
| [#1639](https://github.com/Mapsui/Mapsui/issues/1639) | 2022-06-10 | Trouble with Navigator.NavigateTo and Map.Home | 4.0 betas: initial navigation ignored on iOS, or wrong zoom on Android together with `MyLocationLayer`. | `Map.Home` is gone. `Navigator` now queues navigation calls until the viewport has a size (`AddToInitialization`). | **Close** as outdated; ask for a new issue if initial navigation still fails on v5. | reviewed individually | ✅ **Closed** (completed) |
| [#1640](https://github.com/Mapsui/Mapsui/issues/1640) | 2022-06-13 | Style bug: Style of writablelayer is invalid | In the editing sample, a selected polygon gets no red outline. You reproduced it in 2023. | **Still a bug in the sample, and I found the cause.** `EditingSample` uses a `SymbolStyle` for the selected style. On a polygon, `SymbolStyleRenderer` draws a symbol at each vertex instead of an outline. | **Keep**, and fix: make `_selectedStyle` a `VectorStyle`. A small sample-only change. | reviewed individually | 🟢 **Kept open** |

## Batch 6: 2022-06-29 to 2023-07-16

Closed 6, kept 4.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#1654](https://github.com/Mapsui/Mapsui/issues/1654) | 2022-06-29 | The data source of the layer is projectingprovider, and labelstyle is invalid | Labels were placed wrongly for layers with a `ProjectingProvider`. | Fixed in PR [#1683](https://github.com/Mapsui/Mapsui/pull/1683), merged October 2022; the thread says so. | **Close** as fixed. | reviewed individually | ✅ **Closed** (completed) |
| [#1656](https://github.com/Mapsui/Mapsui/issues/1656) | 2022-06-29 | Map is not rendering higher level tiles when the optimal tiles are not available using Bing map tile | Bing returns a "no imagery" picture at high zoom in some places, so Mapsui shows it instead of a lower-level tile. | Depends on BruTile issue [#210](https://github.com/BruTile/BruTile/issues/210), which is **still open**. You wrote in 2023 that it needs a BruTile release. | **Keep.** Blocked on BruTile. | reviewed individually | 🟢 **Kept open** |
| [#1677](https://github.com/Mapsui/Mapsui/issues/1677) | 2022-07-20 | WPF MapControl - Info event NumTaps is always 1 | 4.0 beta: `NumTaps` on the WPF `Info` event was always 1, so double clicks couldn't be detected. | `NumTaps` no longer exists. Taps now go through one cross-platform tap tracker, and event args carry a `GestureType` (`SingleTap`, `DoubleTap`, …). | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) |
| [#1682](https://github.com/Mapsui/Mapsui/issues/1682) | 2022-07-29 | PinClicked is called 3 times when a pin is clicked | MAUI 4.0 beta: `PinClicked` raised 3 times per click. | Input handling was rewritten: `MapView` now handles one call per tap from the shared tap tracker, and `PinClickedEventArgs` has a `GestureType`. A double tap legitimately gives a `SingleTap` and a `DoubleTap`. Not tested on a device. | **Close** as likely fixed by the input rewrite; ask for a new issue if it still happens on v5. | reviewed individually | ✅ **Closed** (completed) |
| [#2010](https://github.com/Mapsui/Mapsui/issues/2010) | 2023-05-31 | Drawable.ZIndex has no effect | `Drawable.ZIndex` in `Mapsui.UI.MapView` is never used. | **Still true**: `ZIndex` is declared in `Drawable.cs` and read nowhere. Same kind of dead property as `LabelStyle.CollisionDetection`. | **Keep.** Either implement it or mark it `[Obsolete]`, like `CollisionDetection`. | reviewed individually | 🟢 **Kept open** |
| [#2033](https://github.com/Mapsui/Mapsui/issues/2033) | 2023-06-07 | Highly sensitive zoom when using touchpad on Mac in Blazor | A Mac touchpad sends many small wheel events, and each one zooms a full level. | **Likely still present.** Blazor's `OnMouseWheel` passes `(int)e.DeltaY` per event, and `MouseWheelAnimation` stacks a level on each event during an animation. The fix used for Avalonia (#1984), accumulating the delta, was never applied to Blazor. `UseContinuousMouseWheelZoom` may soften it. | **Keep.** A plausible fix exists; needs a Mac to verify. | reviewed individually | 🟢 **Kept open** · milestone 5.0 |
| [#2074](https://github.com/Mapsui/Mapsui/issues/2074) | 2023-06-18 | GPS Animation sample | Your request for a sample animating a recorded GPS track. | Done: `GpsTrackSample` uses `GeoData/GpsTracks/gps_luckydaxiang.csv`, the track luckydaxiang provided in this thread. | **Close** as implemented. | reviewed individually | ✅ **Closed** (completed) · milestone 5.0 |
| [#2085](https://github.com/Mapsui/Mapsui/issues/2085) | 2023-06-23 | Mapsui.Samples.Forms.iOS does not properly ask for location permission | The Xamarin.Forms iOS sample didn't request location permission. | The Xamarin.Forms samples are gone. | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) |
| [#2096](https://github.com/Mapsui/Mapsui/issues/2096) | 2023-06-30 | AnimatedPointSample doesn't stop work | After switching samples, animated samples keep running (timers keep firing). | **Partly fixed.** The animated samples implement `IDisposable`, and the MAUI sample app disposes the previous sample. The WPF sample app only calls `Layers.Clear()` and never disposes the old sample. | **Keep.** Small fix: dispose the previous sample in the WPF sample app (and check the other sample apps). | reviewed individually | 🟢 **Kept open** · milestone 5.0 |
| [#2115](https://github.com/Mapsui/Mapsui/issues/2115) | 2023-07-16 | Centering the map doesn't work after a WMS map was loaded | `Map.Home = n => n.CenterOn(...)` failed with some WMS sources (Xamarin, 4.0). The reporter found a workaround. | `Map.Home` is gone. `Navigator` now queues navigation calls until the viewport has a size. | **Close** as outdated. | reviewed individually | ✅ **Closed** (completed) · milestone 4.1 |

## Batch 7: 2023-07-26 to 2023-11-13

Closed 4, kept 6.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2122](https://github.com/Mapsui/Mapsui/issues/2122) | 2023-07-26 | MapControl WPF: Overridable IsInBoxZoomMode method | Make the WPF box-zoom key check and select rectangle overridable. | `IsInBoxZoomMode` and the WPF select rectangle were removed when WPF moved to `ManipulationTracker` (commit 1bdbfdcd6, 2024); WPF has no box zoom any more. | ✅ Closed. **Close** as outdated: the API it asks to open up no longer exists. | 85% — someone may still want box zoom as a feature, but that is a new request. | ✅ **Closed** (completed) · milestone 5.0 |
| [#2164](https://github.com/Mapsui/Mapsui/issues/2164) | 2023-09-05 | GeometryFeature does not render StyleCollection in WPF | `StyleCollection` in `IFeature.Styles` is ignored. | `VisibleFeatureIterator` still logs "The IFeature.Styles can not contain a StyleCollection" and skips it; a "Todo before the v6 release" comment there plans the fix. | 🟢 Kept open. **Keep**: still unsupported, fix is planned. | 95% | 🟢 **Kept open** · milestone 5.0 |
| [#2213](https://github.com/Mapsui/Mapsui/issues/2213) | 2023-10-11 | Design for render quality instructions | Way to configure Skia quality options (antialias, filter quality) per style/layer. | No quality setting exists; renderers hardcode `IsAntialias = true` and fixed `SKSamplingOptions` (e.g. `BitmapRenderer`). | **Keep**: undecided and still unbuilt. | 60% — could equally be closed as not planned; depends on whether the maintainer still wants it. | 🟢 **Kept open** |
| [#2226](https://github.com/Mapsui/Mapsui/issues/2226) | 2023-10-19 | Avalonia MapControl Hangs App if no Internet Connection | App hang with Bing tile layer offline (4.1.0). | Maintainer could not reproduce (built a repro); reporter never followed up after Nov 2023. Fetching has since been rewritten in `DataFetcher` (PR #3032). | ✅ Closed. **Close** as stale: no repro, old version, fetch code replaced. | 80% — not re-tested offline on current version. | ✅ **Closed** (completed) |
| [#2250](https://github.com/Mapsui/Mapsui/issues/2250) | 2023-11-06 | Let the user fetch the feature info of the MapInfoEventArgs | Replace eager MapInfo with a method the user calls, with layers as parameter. | `BaseEventArgs` (base of `MapInfoEventArgs`, `MapEventArgs`, `WidgetEventArgs`) has `GetMapInfo(layers)` and `GetRemoteMapInfoAsync(layers)`; `IsMapInfoLayer` was removed. | ✅ Closed. **Close** as implemented. | 95% | ✅ **Closed** (completed) |
| [#2254](https://github.com/Mapsui/Mapsui/issues/2254) | 2023-11-07 | Dispose the samples | Sample apps should dispose the previous sample if it is `IDisposable`. | Only the MAUI sample app does it (`SampleScene`: `(sample as IDisposable)?.Dispose()`); WPF `Window1` and other sample apps just clear layers and call `SetupAsync`. | **Keep**: done for MAUI only. | 75% — small remaining scope. | 🟢 **Kept open** · milestone 5.0. Status comment added: still wanted (done for MAUI only). |
| [#2258](https://github.com/Mapsui/Mapsui/issues/2258) | 2023-11-09 | Make rasterizing (a performance optimization) the responsibility of the Renderer | Move rasterizing from wrapper layers into the renderer. | `RasterizingLayer` and `RasterizingTileLayer` wrappers still exist. `plans/todo/rendering-engine-plan.md` (proposed, Mapsui 6) makes chunk preparation and raster fallback a renderer concern, not built yet. | **Keep**: direction chosen but not built. | 70% — could be closed in favour of the rendering engine plan. | 🟢 **Kept open** · milestone 6.0. Status comment added: still wanted, milestone 6.0. |
| [#2259](https://github.com/Mapsui/Mapsui/issues/2259) | 2023-11-10 | Memory leak WinUI 3 | Mapsui objects remain after disposing maps (4.1.1). | Most listed survivors are gone (`BitmapRegistry` removed in PR #2632, `FetchWorker` replaced by `DataFetcher`, PR #3032); the rest are static `Color`/`Easing` instances and lambda caches, which the maintainer explained are not a leak. | **Close** as stale/outdated: listed types no longer exist; ask for a new report with retention paths if pages still leak. | 75% — page-retention claim not re-verified on current WinUI. | ✅ **Closed** (not planned) · milestone 4.1 |
| [#2282](https://github.com/Mapsui/Mapsui/issues/2282) | 2023-11-13 | Add support for GeoParquet | Add a GeoParquet provider (maybe via Parquet.Net). | No parquet code or package reference anywhere in the repo. | **Keep**: valid help-wanted feature request. | 75% — no sign of active interest since 2023. | 🟢 **Kept open** · milestone 6.0 |
| [#2284](https://github.com/Mapsui/Mapsui/issues/2284) | 2023-11-13 | Make Map dispose a layer when create function is used | `Map.Layers.Add(Func<ILayer>)` so the Map owns and disposes those layers. | No such overload; `Map.Dispose` still does not dispose layers (only unsubscribes, clears groups, disposes `RenderService` and `DataFetcher`). | **Keep**: still an open ownership problem. | 65% — design choice; may be folded into broader dispose work. | 🟢 **Kept open** · milestone 6.0. Rewritten as "v6: Make ILayer non-disposable", milestone 6.0, linked to #3451. |

## Batch 8: 2023-11-21 to 2024-01-07

Closed 5, kept 5.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2303](https://github.com/Mapsui/Mapsui/issues/2303) | 2023-11-21 | Add option to keep symbol size relative to the scale, not static | Symbols that scale with the map (world units). | `SymbolStyle.UnitType` with `UnitType.WorldUnit` exists but no renderer reads it; `PointInWorldUnitsSample` exists but the option has no effect. | 🟢 Kept open. **Keep**: feature still missing (API stub unused). | 85% | 🟢 **Kept open** |
| [#2305](https://github.com/Mapsui/Mapsui/issues/2305) | 2023-11-22 | Calling layer's DataHasChanged in Avalonia only sometimes triggers map redrawing | Avalonia redraws only dirty rect of overlapping controls, map refresh lost. | Avalonia `MapControl` still refreshes via `InvalidateVisual` and a custom draw op, the same mechanism as in 4.x; no fix referencing this issue; a second user confirmed it in 2024. | **Keep**: unverified current-platform bug. | 70% — needs a run of the repro on current Avalonia. | 🟢 **Kept open** |
| [#2328](https://github.com/Mapsui/Mapsui/issues/2328) | 2023-12-10 | Add Map extensions to allow users to easily add functionality composed of several core components | Fluent one-line map configuration. | Built as `Mapsui.MapBuilder` (fluent `WithZoomButtons`, `WithLayer`, `WithWidget`, `Build()`), plus `WithOpenStreetMapLayer`/`WithScaleBarWidget` extensions in Mapsui.Tiling and `MapBuilderSample` (2024). | ✅ Closed. **Close** as implemented (as `MapBuilder`). | 80% — built as a builder rather than the `Map` extensions the last update proposed. | ✅ **Closed** (completed) · milestone 5.0 |
| [#2333](https://github.com/Mapsui/Mapsui/issues/2333) | 2023-12-11 | Make all sample code copy-paste-able | Samples should compile when pasted into a user project. | Samples still implement `ISample` (not in NuGet) and use helper classes in other files; no compile check exists. | **Keep**: not done. | 70% | 🟢 **Kept open** |
| [#2359](https://github.com/Mapsui/Mapsui/issues/2359) | 2023-12-18 | Add LayerListWidget | Cross-platform widget to toggle layers. | No layer list widget in `Mapsui/Widgets`. | 🟢 Kept open. **Keep**: valid feature request. | 80% | 🟢 **Kept open** |
| [#2362](https://github.com/Mapsui/Mapsui/issues/2362) | 2023-12-21 | Custom IViewportLimiter's Limit function is not called | Custom limiter never invoked on MAUI/iOS. | Every viewport change in `Navigator` (`SetViewport`, `Manipulate`, animations, size changes) goes through `SetViewportWithLimit` → `Limiter.Limit`; samples rely on custom limiters. No repro, no version given. | ✅ Closed. **Close** as stale/cannot reproduce. | 80% — not run on iOS. | ✅ **Closed** (completed) |
| [#2364](https://github.com/Mapsui/Mapsui/issues/2364) | 2023-12-27 | MAUI Flyout Locks Map (regression) | Map stops responding after a MAUI flyout opens on iOS. | Root cause is SkiaSharp touch events (mono/SkiaSharp #2493 and #2722, both still open); `Mapsui.UI.Maui` still uses SkiaSharp `Touch` events. | 🟢 Kept open. **Keep**: upstream bug still open and still in the code path. | 85% | 🟢 **Kept open** |
| [#2372](https://github.com/Mapsui/Mapsui/issues/2372) | 2023-12-29 | Make the MapControl disposable and not the Map | Move dispose responsibility from Map to MapControl. | Opposite decision was taken: `docs/decisions/0001-render-cache-ownership.md` makes `RenderService` (owned by `Map`) own and dispose caches, and the `DataFetcher` lives in `Map`; `Map` stays `IDisposable`. | ✅ **Closed** as not planned, superseded by v6 design #3451 (app owns and disposes the `Map`; `MapControl` creates no map and is not disposable). | 75% | ✅ **Closed** (not planned) · milestone 6.0. Superseded by the v6 issue [#3451](https://github.com/Mapsui/Mapsui/issues/3451). |
| [#2386](https://github.com/Mapsui/Mapsui/issues/2386) | 2024-01-04 | BitmapRegistry.Unregister() doesn't remove bitmap from lookup array | Bug in `BitmapRegistry.Unregister`. | `BitmapRegistry` was removed (PR #2632); images now use `ImageSource` URIs (PR #2894). | ✅ Closed. **Close** as outdated. | 98% | ✅ **Closed** (completed) |
| [#2395](https://github.com/Mapsui/Mapsui/issues/2395) | 2024-01-07 | More shared touch/mouse handling over all platforms | Map platform events to shared handlers. | Built: `Mapsui.Manipulations` (`ManipulationTracker`, `TapGestureTracker`, `FlingTracker`) used by all MapControls except WinUI, and shared `OnMapPointerPressed/Moved/Released/Tapped` in `Mapsui.UI.Shared/MapControl.cs`. | ✅ Closed. **Close** as implemented. | 85% — WinUI still uses its own handling. | ✅ **Closed** (completed) |

## Batch 9: 2024-01-08 to 2024-04-01

Closed 4, kept 6.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2396](https://github.com/Mapsui/Mapsui/issues/2396) | 2024-01-08 | When touching and holding a long press, mapControl becomes blank | Avalonia on Linux (v4.1): a touch long-press blanks the map with "Unexpected error in skia renderer" from BruTile `GetNearestLevel`; a second user saw similar on MAUI Android in Oct 2024. | Touch input was rewritten (`ManipulationTracker`, `ClearTouchState` on capture lost), but `ManipulationState.GetScaleFactor` still divides by the previous radius with no zero guard, so two pointers at one spot can still give an Infinity/NaN resolution. | **Keep**, plausible divide-by-zero path remains and a second, newer report exists. | 60%, not reproducible from code; a repro on the current Avalonia sample would settle it. | 🟢 **Kept open** |
| [#2421](https://github.com/Mapsui/Mapsui/issues/2421) | 2024-01-13 | Add feature sorting mechanism | Design discussion: replace `ZOrder` with a user-supplied sort function. | PR #2438 (merged) added `ILayer.SortFeatures` (`Func<IEnumerable<IFeature>, IEnumerable<IFeature>>`), used by `VisibleFeatureIterator`; `ZOrder` no longer exists. | ✅ Closed. **Close** as implemented by PR #2438. | 95% | ✅ **Closed** (completed) |
| [#2452](https://github.com/Mapsui/Mapsui/issues/2452) | 2024-01-20 | Replace ILayer.Style with a ILayer.Styles like IFeature.Styles | Proposal to make the layer style a collection like `IFeature.Styles`, empty by default, with a no-style warning. | `ILayer.Style` is still a single `IStyle?`; no `Styles` collection or `LogNoStyleWarning`. | **Keep**, still an unbuilt enhancement. | 70%, design choice the maintainer may have dropped. | 🟢 **Kept open** · milestone 5.0 |
| [#2480](https://github.com/Mapsui/Mapsui/issues/2480) | 2024-01-30 | Any way to draw different colors along the normal direction of the line using an offset value? | Question on drawing multi-colour/offset lines (boundaries, two-way traffic). | Answered in 2024 (stack two styles, dash patterns via `PenStyle`); custom style renderers via `MapRenderer.RegisterStyleRenderer` now allow full Skia control. | ✅ Closed. **Close** as answered question. | 90% | ✅ **Closed** (completed) |
| [#2486](https://github.com/Mapsui/Mapsui/issues/2486) | 2024-02-09 | Updating DataSource in Layer has no effect if Layer is wrapped in a RasterizingTileLayer | Changing `Layer.DataSource` after wrapping it in `RasterizingTileLayer` is ignored. | Still present: `RasterizingTileSource` copies `DataSource` into a readonly `_dataSource` field in its constructor and always reads from that. | 🟢 Kept open. **Keep**, bug still in code. | 95% | 🟢 **Kept open** · milestone 5.0 |
| [#2525](https://github.com/Mapsui/Mapsui/issues/2525) | 2024-03-08 | UserControl on a pin | Question on showing a platform UserControl when a pin is tapped. | Answered: use the Info/Tapped event screen position to place your own overlay, or use `CalloutStyle` (Info \| SingleCallout sample). | ✅ Closed. **Close** as answered question. | 90% | ✅ **Closed** (completed) |
| [#2546](https://github.com/Mapsui/Mapsui/issues/2546) | 2024-03-12 | Add ZoomToBoxWidget | Cross-platform zoom-to-box (shift-drag) as a widget. | No ZoomToBox widget exists; only a platform-specific `_selectRectangle` remains in the WinUI MapControl. | 🟢 Kept open. **Keep**, not built. | 85% | 🟢 **Kept open** · milestone 5.0 |
| [#2547](https://github.com/Mapsui/Mapsui/issues/2547) | 2024-03-12 | Add SliderWidget | Platform-independent slider widget so rotation samples need no platform slider. | No slider widget; the Avalonia and Eto sample apps still use a native `RotationSlider`. | 🟢 Kept open. **Keep**, not built. | 80% | 🟢 **Kept open** · milestone 5.0 |
| [#2566](https://github.com/Mapsui/Mapsui/issues/2566) | 2024-03-27 | Documentation improvements for v5 | Tracking issue for docs work before the v5 release (mkdocs site, upgrade guide, samples). | v5 shipped long ago (5.0 through 5.2, 5.3 in beta); the markdown/mkdocs docs under `docs/general/markdown` are in use. | ✅ Closed. **Close** as outdated; open specific issues for remaining doc gaps. | 90% | ✅ **Closed** (completed) |
| [#2575](https://github.com/Mapsui/Mapsui/issues/2575) | 2024-04-01 | Add WidgetEventargs.KeyModifiers | Pass Shift/Alt/Control/Meta to widget events. | Only `WidgetEventArgs.ShiftPressed` exists, and it is always `false` on Android, Blazor and MAUI. | **Keep**, only Shift covered and only on some platforms. | 70%, partially done. | 🟢 **Kept open** · milestone 5.0 |

## Batch 10: 2024-04-01 to 2024-07-04

Closed 8, kept 2.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2576](https://github.com/Mapsui/Mapsui/issues/2576) | 2024-04-01 | Allow adding EventHandlers | Public pointer/tap events for the MapControl and widgets. | Exists: `Map.Tapped/PointerPressed/PointerMoved/PointerReleased`, `MapControl.MapTapped/MapPointerPressed/...`, and the same four events on `BaseWidget`/`IWidget`. | ✅ Closed. **Close** as implemented. | 95% | ✅ **Closed** (completed) · milestone 5.0 |
| [#2588](https://github.com/Mapsui/Mapsui/issues/2588) | 2024-04-12 | Animations freeze in WPF under heavy load. | v4.1.3: `System.Threading.Timer` invalidate callbacks ran in parallel, so animation steps repeated and stopped early. | The timer is gone; `RenderController` runs one serialized invalidate loop (waits for `_isDrawingDone`) and advances `Navigator.UpdateAnimations` inside the render call on the draw thread. | ✅ Closed. **Close** as fixed by the render-loop rewrite. | 85%, not run with the reporter's repro. | ✅ **Closed** (completed) |
| [#2595](https://github.com/Mapsui/Mapsui/issues/2595) | 2024-04-16 | Can use RasterizingLayer and open IsMapInfoLayer=true,performance degradation | One-line report of slowness with `IsMapInfoLayer` on a rasterizing layer. | No repro given; the maintainer could not reproduce it and the reporter never replied. Map info now goes through `ILayerFeatureInfo` on `RasterizingTileLayer`. | ✅ Closed. **Close** as stale. | 85% | ✅ **Closed** (completed) |
| [#2605](https://github.com/Mapsui/Mapsui/issues/2605) | 2024-04-22 | Performance collapse with many Refresh calls and zooming out | Massive `Map.Refresh` calls kill performance at low zoom; blamed on FetchWorker start/stop churn. | Fetching moved to `DataFetcher` (PR #3032), which just overwrites the latest fetch info and signals a channel; `FetchMachine` uses fixed channel consumers, so no worker churn. | ✅ Closed. **Close** as fixed by the `DataFetcher` rewrite. | 80%, not re-run with the sample. | ✅ **Closed** (completed) |
| [#2615](https://github.com/Mapsui/Mapsui/issues/2615) | 2024-05-02 | Viewport.Rotation could get to 360 ° or more | Rotation is not normalized to 0–360. | Unchanged by deliberate design: the maintainer explained why and suggested normalizing at a higher level (`RotationSnapper.NormalizeRotation`). | ✅ Closed. **Close** as not planned (by design). | 80%, contributor disagreed. | ✅ **Closed** (completed) |
| [#2627](https://github.com/Mapsui/Mapsui/issues/2627) | 2024-05-10 | Improve RasterStyle | Add options to `RasterStyle`, such as tile effects and an outline. | `RasterStyle.Outline` was added (commit "Add RasterStyle.Outline"); other effects are possible with a custom style renderer via `MapRenderer.RegisterStyleRenderer`. | **Close** as implemented (outline) and covered by custom renderers. | 75%, effects were not added. | ✅ **Closed** (completed) |
| [#2649](https://github.com/Mapsui/Mapsui/issues/2649) | 2024-05-25 | IDisposable guidelines | Discussion on IDisposable ownership and the analyzer. | Guidelines now written: code-quality-standards ("push IDisposable to the surface"), architecture principles (`RenderService` owns Skia resources), ADR 0001 on render cache ownership. `IDisposableAnalyzers` kept. | **Close** as decided and documented. | 70%, analyzer question not explicitly closed. | ✅ **Closed** (completed) · milestone 5.0 |
| [#2677](https://github.com/Mapsui/Mapsui/issues/2677) | 2024-06-19 | Memory Leak | Avalonia (v4.1.2): a disposed `MapControl` is never collected, so the visual tree leaks; a repro app is attached. | Not verifiable from code. The Avalonia `MapControl` has no detach-from-visual-tree cleanup; the maintainer said in Nov 2025 it is still worth looking into. | **Keep**, repro available, maintainer wants to check. | 70% | 🟢 **Kept open** · milestone Later |
| [#2700](https://github.com/Mapsui/Mapsui/issues/2700) | 2024-07-02 | WPF: Zoom is laggy after MapControl is re-created | Recreating a WPF `MapControl` in a TabControl (sharing one `Map`) makes zoom slower each time; disposing fixes it. | The WPF `MapControl` still only hooks `Loaded`, with no `Unloaded` cleanup, so XAML-hosted controls are never disposed. The suggested instance-count metric does not exist. | **Keep**, a real pitfall for XAML hosting with a repro. | 65%, the maintainer leaned towards "just dispose". | 🟢 **Kept open** · milestone Later |
| [#2701](https://github.com/Mapsui/Mapsui/issues/2701) | 2024-07-04 | RasterizingLayer performance and display | Question: 50k–100k lines in `RasterizingLayer`/`RasterizingTileLayer` are slow; a custom style was not shown. | Answered in the thread (re-tessellation cost, use a custom Skia renderer with cached paths). Custom style renderers are now registered statically, so the rasterizer also uses them. | ✅ Closed. **Close** as answered question. | 80% | ✅ **Closed** (completed) · milestone Later |

## Batch 11: 2024-07-06 to 2025-01-15

Closed 6, kept 4.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2703](https://github.com/Mapsui/Mapsui/issues/2703) | 2024-07-06 | Let Map be Disposable but not the MapControl | Design discussion on who disposes what: Map should own its caches (RenderService), MapControl should not dispose a user-supplied Map. | `Map` is `IDisposable` and disposes `RenderService` and `DataFetcher` (RenderService moved to Map, commit f55860d16). `MapControl` wraps a user-assigned Map in `DisposableWrapper(..., false)`, so it only disposes a Map it created itself. MapControl stays disposable, which was the listed alternative. | **Close** as implemented: the ownership questions were decided and built. | 75%, Map property is still non-nullable, unlike the proposal | ✅ **Closed** (duplicate) · milestone Later. Closed as duplicate of the v6 issue [#3451](https://github.com/Mapsui/Mapsui/issues/3451). |
| [#2704](https://github.com/Mapsui/Mapsui/issues/2704) | 2024-07-08 | WPF: Shape layer performance issue | Small shapefiles in a `RasterizingTileLayer` make WPF laggy; `ShapeFile` re-reads geometry on every fetch. | `GeometrySimplifyAndClippingProvider` (contributor's provider) and `BigShapefilesSample`, which uses the reporter's own shapefiles and loads them once into a `MemoryLayer`, were merged in PR #3228. Fetching was centralised in `DataFetcher`. The `ShapeFile` provider itself still reads from disk on each fetch. | **Close** as addressed: the sample shows the recommended setup (load once, rasterize). | 70%, no measurement that the lag is gone; provider still re-reads | ✅ **Closed** (completed) · milestone 6.0 |
| [#2714](https://github.com/Mapsui/Mapsui/issues/2714) | 2024-07-16 | Country reappears after it gets back into the viewport | `Layer` replaces its cache with features from the current extent only, so while panning, features outside it pop in late. | `Layer.FetchAsync` now grows the fetch extent by `VisibilityMargin` (default 64 px), which users can raise as a workaround. The default behaviour (cache replaced per fetch) is unchanged; the maintainer noted DataFetcher makes a proper fix easier. | **Keep**: default behaviour unchanged; mention `VisibilityMargin` as workaround. | 65%, could also close with `VisibilityMargin` as the answer | 🟢 **Kept open** · milestone Later |
| [#2724](https://github.com/Mapsui/Mapsui/issues/2724) | 2024-07-24 | Features are not in the right namespace | `BaseFeature`, `PointFeature`, `RasterFeature` live in `Mapsui.Layers` though in the Features folder. | Unchanged: files are in `Mapsui/Features/` but declare `namespace Mapsui.Layers`; `IFeature` in `Mapsui`. Maintainer postponed it because of the breaking change. | **Keep**: still valid, a candidate for a major version. | 70%, maintainer may prefer "not planned" | 🟢 **Kept open** · milestone Later |
| [#2732](https://github.com/Mapsui/Mapsui/issues/2732) | 2024-08-14 | Feature export problem with RenderToBitmapStream | Layer with custom `PictureStyle` features missing from `RenderToBitmapStream` export. | Reporter solved it: the custom style renderer must be registered on the new `MapRenderer`. Custom style renderers are now registered globally via static `MapRenderer.RegisterStyleRenderer`, so a fresh renderer picks them up. | ✅ Closed. **Close** as resolved by reporter. | 95% | ✅ **Closed** (completed) · milestone 4.1 |
| [#2772](https://github.com/Mapsui/Mapsui/issues/2772) | 2024-10-25 | Rapid clicking zoom in/out widget buttons behaves strangely | Rapid +/- clicks should accumulate zoom steps (like Google Maps); each click restarts from the current resolution instead. | `ZoomInOutWidget` calls `Navigator.ZoomIn(500)`, which still computes from `Viewport.Resolution`, not the target of the running animation. Only mouse wheel tracks the target (`MouseWheelAnimation`). | 🟢 Kept open. **Keep**: still present. | 95% | 🟢 **Kept open** · milestone Later |
| [#2791](https://github.com/Mapsui/Mapsui/issues/2791) | 2024-11-11 | PIN ORDER WORKING NOT CORRECT | Question: last-added Pin in MAUI MapView not drawn on top. | Maintainer answered: use `ILayer.SortFeatures` (exists on `BaseLayer`). No follow-up from reporter. | ✅ Closed. **Close** as answered. | 85%, not verified whether default pin order is wrong | ✅ **Closed** (completed) · milestone 5.0 |
| [#2819](https://github.com/Mapsui/Mapsui/issues/2819) | 2024-12-07 | Request: Add OGR Provider for More Vector Data Formats | Feature request for a GDAL/OGR provider. | No OGR provider exists. Maintainer said he has no time but someone else could. | **Keep**: still-valid feature request, open for contributors. | 70%, could be closed as not planned | 🟢 **Kept open** · milestone Later |
| [#2836](https://github.com/Mapsui/Mapsui/issues/2836) | 2025-01-03 | Custom TileLayer from Stadia maps | Stadia tiles not loading in `HttpTileSource`. | Reporter solved it by adding the `Stadia-Auth` header; others documented the `api_key` URL parameter. Retina `{r}` answered (fill in the value in the URL). Configuration question, nothing for Mapsui to change. | ✅ Closed. **Close** as answered. | 85%, maintainer offered to investigate further | ✅ **Closed** (completed) · milestone 5.0 |
| [#2852](https://github.com/Mapsui/Mapsui/issues/2852) | 2025-01-15 | Outdated map | Bing hybrid imagery is outdated. | The reporter confirmed bing.com shows the same imagery: a data-provider matter, not Mapsui. | ✅ Closed. **Close** as not a Mapsui issue. | 97% | ✅ **Closed** (completed) · milestone 5.0 |

## Batch 12: 2025-01-29 to 2025-07-09

Closed 5, kept 5.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#2861](https://github.com/Mapsui/Mapsui/issues/2861) | 2025-01-29 | Multiline for Widget TextBox Text | `TextBoxWidget` can't show newlines (shown as squares). | `TextBoxWidgetRenderer` (both Skia renderers) still uses a single `canvas.DrawText` call with no line splitting. | 🟢 Kept open. **Keep**: still missing. | 95% | 🟢 **Kept open** · milestone Later |
| [#2918](https://github.com/Mapsui/Mapsui/issues/2918) | 2025-03-17 | MVVM pattern for WPF | WPF `MapControl.Map` could not be bound in XAML. | WPF `MapControl` now has a `MapProperty` `DependencyProperty` (PR #3193), so `Map="{Binding ...}"` works. | ✅ Closed. **Close** as implemented. | 95% | ✅ **Closed** (completed) · milestone 5.0 |
| [#2939](https://github.com/Mapsui/Mapsui/issues/2939) | 2025-03-26 | RasteringLayer Display Not Updating After Data Source Changed | `MapControl.Refresh()` did not re-rasterize `RasterizingLayer` if the viewport was unchanged. | `RasterizingLayer` was rewritten on `DataFetcher`: `Map.Refresh` → `DataFetcher.ViewportChanged` → `RasterizingLayer.ViewportChanged` → `RasterizeAsync`, with no "viewport unchanged" check. | ✅ Closed. **Close** as fixed by the DataFetcher rewrite. | 85%, not run | ✅ **Closed** (completed) · milestone 5.0 |
| [#2958](https://github.com/Mapsui/Mapsui/issues/2958) | 2025-04-02 | Beta 12 Blazor map control exception in AOT mode | "Linked away" exception from JS interop in `OnAfterRenderAsync` under WASM AOT. | Fixed in beta.13 with a try/catch around `InitializingInteropAsync` in Blazor `MapControl`; reporter confirmed. The website samples are now built AOT nightly. | ✅ Closed. **Close** as fixed. | 88%, underlying interop exception is caught, not removed | ✅ **Closed** (completed) · milestone 5.0 |
| [#2970](https://github.com/Mapsui/Mapsui/issues/2970) | 2025-04-13 | ExecutionEngineException at app start following quickstart in MAUI 9 | SkiaSharp GPU view crash in new MAUI 9 Windows apps; workaround `UseGPU = false`. | Upstream SkiaSharp issue mono/SkiaSharp#3233 is still open. MAUI still defaults to `RenderBackend.Gpu`; docs don't mention this crash. | **Keep**: tracking an open upstream bug that hits the default setup. | 70%, unknown if still reproducible with SkiaSharp 3.119 | 🟢 **Kept open** · milestone 5.0 |
| [#3024](https://github.com/Mapsui/Mapsui/issues/3024) | 2025-06-10 | MapControl Binding to ViewModel's Map Property in Uno WinUI 3 | Binding `Map` in Uno/WinUI throws `ArgumentNullException` in `set_Map`. | WinUI `MapControl` still has no `MapProperty` dependency property (WPF, MAUI, Avalonia do); shared setter still throws on null. | 🟢 Kept open. **Keep**: still present. | 90% | 🟢 **Kept open** · milestone 5.0 |
| [#3027](https://github.com/Mapsui/Mapsui/issues/3027) | 2025-06-12 | Map is blank in Avalonia Web Application in Edge and Chrome | Avalonia WASM app on Azure static apps shows no OSM tiles in Chromium browsers. | Investigation showed OSM tile servers reject the requests (CORS error from that origin); works in Firefox and locally. Not a Mapsui code issue; maintainer suggested custom domain, caching or a paid tile service. Labelled awaiting reply. | ✅ Closed. **Close** as not a Mapsui bug (OSM tile policy). | 80% | ✅ **Closed** (completed) · milestone 4.1 |
| [#3047](https://github.com/Mapsui/Mapsui/issues/3047) | 2025-07-01 | Blazor - add 'read only' mode to map control | Let a locked Blazor map pass touch input to the page so it can scroll. | Blazor `MapControl` has no such parameter; the interop that stops touch propagation still runs. Maintainer kept it as a feature request. | 🟢 Kept open. **Keep**: valid feature request. | 90% | 🟢 **Kept open** · milestone 6.0 |
| [#3048](https://github.com/Mapsui/Mapsui/issues/3048) | 2025-07-01 | Bug in ZoomToBox when boundaries exceed zoom levels | `ZoomToBox` to a box smaller than the max zoom allows ends up at the wrong location. | Still present: `ZoomToBox` → `CenterOnAndZoomTo` → `Limit`, where `LimitXYProportionalToResolution` pulls the center back toward the old center when `ZoomBounds` clamps the resolution. | 🟢 Kept open. **Keep**: still a bug. | 90% | 🟢 **Kept open** · milestone 4.1 |
| [#3052](https://github.com/Mapsui/Mapsui/issues/3052) | 2025-07-09 | [WinUI] Zoom causes ViewportChanged events on non-UI thread | Zoom animations advanced in the background invalidate loop, so `ViewportChanged` fired off the UI thread. | PR #3428 (merged 2026-11-22) moved animation updates into `RenderController.Render` on the draw thread, which is the UI thread on WinUI. | ✅ Closed. **Close** as fixed. | 88%, not run on WinUI | ✅ **Closed** (completed) · milestone 6.0 |

## Batch 13: 2025-07-18 to 2025-09-17

Closed 7, kept 3.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#3060](https://github.com/Mapsui/Mapsui/issues/3060) | 2025-07-18 | ImageStyle does not work when rendering to a bitmap | `RenderToBitmapStream` renders no `ImageStyle` symbols because the image cache is never filled; maintainer kept it open as a request for an async "fetch then render" path. | `Map.RefreshDataAsync()` (PR #3302) awaits all fetches, and `Map` registers `ImageSourceCache` and `FontSourceCache` as fetchable sources in the `DataFetcher`. `docs/general/markdown/static-image-generation.md` documents "await RefreshDataAsync, then RenderToBitmapStream". | ✅ Closed. **Close** as implemented: `Map.RefreshDataAsync()` + static image docs. | 85%, not run; covers the `Map` overload, not a bare layer list with a new `RenderService` | ✅ **Closed** (completed) · milestone 6.0 |
| [#3067](https://github.com/Mapsui/Mapsui/issues/3067) | 2025-07-29 | IllegalArgumentException: Invalid PointerIndex -1 in MotionEvent During Zoom on Mapsui.Uno.WinUI (Beta 5.0.16) | Uno Android crash on pinch zoom when the MapControl is inside a `FlipView`. | Mapsui only uses Uno manipulation events; maintainer and Uno contributor think it is an Uno bug. Uno asked for a repro in Sept 2025; no reply since. | ✅ Closed. **Close** as stale: awaiting a repro for 15 months, likely an Uno `FlipView` issue. | 80%, cannot verify from code | ✅ **Closed** (completed) · milestone 5.0 |
| [#3068](https://github.com/Mapsui/Mapsui/issues/3068) | 2025-07-30 | App crashes when adding pin bitmaps in .NET MAUI using Mapsui (no exception shown) | Mapsui 4.1.8 MAUI Android crash when SVG pins are registered with `BitmapRegistry` and used via `SymbolStyle.BitmapId`; PNGs work. | `BitmapRegistry`/`BitmapId` no longer exist; v5 uses `ImageStyle` with `Image` source URIs (PR #2894) and a newer Svg.Skia. | ✅ Closed. **Close** as outdated: v4 API removed. | 90%, SVG crash on v5 not tested | ✅ **Closed** (completed) · milestone 4.1 |
| [#3069](https://github.com/Mapsui/Mapsui/issues/3069) | 2025-07-31 | Nuget version conflict on Mapsui.Avalonia 4.1.9 | HarfBuzzSharp version conflict between Mapsui.Avalonia 4.1.9 and Avalonia.Skia 11.3.2. | Same as #3094. v5 Mapsui.Avalonia references Avalonia 11.3.9 / HarfBuzzSharp 8.3.1.5 with no pinned <8.0 range; current release is 5.2.0. | ✅ Closed. **Close** as outdated: fixed in v5, duplicate of #3094. | 95% | ✅ **Closed** (completed) · milestone 4.1 |
| [#3094](https://github.com/Mapsui/Mapsui/issues/3094) | 2025-08-28 | Mapsui.Avalonia 4.1.9 does not work with Avalonia 11.3.4 | Mapsui.Avalonia 4.1.9 pins HarfBuzzSharp <8.0, which conflicts with Avalonia 11.3.x. | v5 (Directory.Packages.props) uses Avalonia 11.3.9 and HarfBuzzSharp 8.3.1.5; maintainer advised moving to v5. | ✅ Closed. **Close** as outdated: v5 Mapsui.Avalonia works with Avalonia 11.3.x. | 95% | ✅ **Closed** (completed) · milestone 4.1 |
| [#3105](https://github.com/Mapsui/Mapsui/issues/3105) | 2025-09-05 | Blazor iOS tile fetch crash | On Blazor/iPad (AOT), after panning with a rotated map, the tile count explodes (>2000) and the map slows to a crawl; reproduces on the OSM sample, only with rotation not snapped. | `FetchTracker` still caps at `MaxTilesInOneRequest` and logs a warning; PR #3155 (rotation tweak) did not help according to the reporter. No fix for the rotation/extent mismatch is identifiable. | **Keep**: still-present rotation-related tile-count bug. | 75%, cannot reproduce from code; no fix found | 🟢 **Kept open** · milestone 5.0 |
| [#3115](https://github.com/Mapsui/Mapsui/issues/3115) | 2025-09-10 | Scroll wheel zooming ignores every other scroll event | Uno Desktop zooms only on every other wheel event. | Maintainer could not reproduce on main with the Uno sample and asked whether performance caused it; no reply since Sept 2025. | ✅ Closed. **Close** as stale: not reproducible, no reply. | 80% | ✅ **Closed** (completed) · milestone 5.0 |
| [#3119](https://github.com/Mapsui/Mapsui/issues/3119) | 2025-09-13 | Blazor Server Side 'Rendering' | Design discussion on making the Blazor MapControl work with server-side (interactive server) Blazor. | Not implemented: `Mapsui.UI.Blazor` is WebAssembly-only; listed on the Mapsui 6 roadmap (`docs/general/markdown/roadmap.md`). | 🟢 Kept open. **Keep**: open roadmap item. | 95% | 🟢 **Kept open** · milestone 6.0 |
| [#3122](https://github.com/Mapsui/Mapsui/issues/3122) | 2025-09-14 | Centralized Projection for IProvider | Design proposal to project data centrally in the data fetcher based on `IProvider.CRS` and `Map.CRS`. | Not implemented: projection still via `ProjectingProvider`; `DataFetcher` has no projection. Listed on the Mapsui 6 roadmap. | 🟢 Kept open. **Keep**: open roadmap item. | 95% | 🟢 **Kept open** · milestone Later |
| [#3126](https://github.com/Mapsui/Mapsui/issues/3126) | 2025-09-17 | Tiles are lost when customizing map data | User wants to show a non-standard game map tile service (token-protected, custom JSON config) with `HttpTileSource`; tiles come out wrong or 404. | Not a Mapsui bug: requires a custom BruTile `TileSchema` for an undocumented service. Maintainer asked what the levels/resolutions mean; reporter could not say and parked it (Jan 2026). | ✅ Closed. **Close** as not planned: support question for a proprietary tile scheme. | 85% | ✅ **Closed** (completed) · milestone Later |

## Batch 14: 2025-10-02 to 2025-12-26

Closed 7, kept 3.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#3159](https://github.com/Mapsui/Mapsui/issues/3159) | 2025-10-02 | Create a sample where a custom font is used for labels | Request for a sample showing a custom font on labels. | `CustomFontSample` (Styles) and `CustomFontWidgetSample` exist, using `Font.FontSource = "embedded://...OpenSans-Regular.ttf"` (PR #3308, PR #3335); documented in `docs/general/markdown/fontsource.md`. | ✅ Closed. **Close** as implemented: `CustomFontSample`. | 90%, `FontSource` documented for the experimental renderer only | ✅ **Closed** (completed) · milestone Later |
| [#3192](https://github.com/Mapsui/Mapsui/issues/3192) | 2025-10-16 | Configuration of MapBuilder. | Design idea (from a comment) to let `MapBuilder` read `IConfiguration`/JSON for layers, widgets and CRS per environment. | Not implemented: `MapBuilder` is still delegate-based (`WithLayer`, `WithWidget`, `WithMapCRS`); no `IConfiguration` support. Not on the roadmap. | **Keep**: undecided design discussion. | 65%, could equally be closed as not planned | ✅ **Closed** (not planned) · milestone Later |
| [#3207](https://github.com/Mapsui/Mapsui/issues/3207) | 2025-10-21 | Collapse problem, always collapse when drawing graphics | Intermittent crash on Avalonia 5.0.0-rc.2 when calling `GetMapInfo` in `PointerMoved`. | Maintainer could not reproduce (also with a `PointerMoved` variant of the MapInfo sample); reporter could not reproduce in the samples; follow-up questions unanswered since Oct 2025. | **Close** as stale: no repro, no reply for over a year. | 70%, a real race cannot be ruled out | ✅ **Closed** (not planned) · milestone 5.0 |
| [#3223](https://github.com/Mapsui/Mapsui/issues/3223) | 2025-11-06 | LabelStyle displays errors on Linux and Windows | Labels show dots or garbled Chinese text on Avalonia Windows/Linux. | Cause was the chosen font lacking glyphs. `Font.FontSource` (PR #3308) now loads a font from `embedded://`/`file://`, the solution the maintainer proposed in the thread. | ✅ Closed. **Close** as answered: font issue; use `FontSource`. | 80%, Linux case not fully explained | ✅ **Closed** (completed) · milestone 5.0 |
| [#3229](https://github.com/Mapsui/Mapsui/issues/3229) | 2025-11-17 | Realtime update feature style | Question on changing a feature's (later: a cluster's) style at runtime. | Answered with `ThemeStyle`/custom `IThemeStyle` examples; `ClusteringSample` exists. Maintainer's follow-up question unanswered since Nov 2025. | ✅ Closed. **Close** as answered. | 85% | ✅ **Closed** (completed) |
| [#3244](https://github.com/Mapsui/Mapsui/issues/3244) | 2025-11-26 | Add Icons on specific location on the map | Question on showing custom PNG icons with `ImageStyle` in MAUI; second user's icons missing with `RenderToBitmapStream`. | Answered with `ImageStyle` source schemes and `ThemeStyle` samples. The render-to-bitmap case is solved by awaiting `Map.RefreshDataAsync()` before rendering (PR #3302, static image docs). | ✅ Closed. **Close** as answered. | 85% | ✅ **Closed** (completed) |
| [#3258](https://github.com/Mapsui/Mapsui/issues/3258) | 2025-12-08 | NullReferenceException when using animation | NRE in `Animation.UpdateAnimations` from `Mapsui.UI.Objects.MyLocationLayer` when calling `UpdateMyLocation(..., animated: true)` every second; map freezes. | Code unchanged: `UpdateMyLocation` stops/replaces `_animationMyLocation` and mutates `_animations` from the caller's thread while the render loop runs `UpdateAnimations`; a race is plausible. Maintainer confirmed it is probably a bug. | 🟢 Kept open. **Keep**: still-present bug. | 90% | 🟢 **Kept open** |
| [#3263](https://github.com/Mapsui/Mapsui/issues/3263) | 2025-12-17 | 如何支持鼠标右键点击事件 | Request to handle right-click (to get map info). | Not implemented: `MapEventArgs`/`BaseEventArgs` have no mouse button property. Maintainer called it a logical future addition. | 🟢 Kept open. **Keep**: valid feature request. | 90% | 🟢 **Kept open** |
| [#3264](https://github.com/Mapsui/Mapsui/issues/3264) | 2025-12-25 | Navigating to a page that contains a Mapsui Control makes the app hang up (.NET 10, iOS) | MAUI app on .NET 10 / iOS 26 deadlocks when a Mapsui page is shown. | Reporter reproduced it with a plain `SKCanvasView`: a SkiaSharp bug, tracked upstream in mono/SkiaSharp#4130 (still open). Workaround: `UIDesignRequiresCompatibility = true`. | **Close** as upstream: SkiaSharp issue, not Mapsui. | 75%, could stay open as a tracker until SkiaSharp ships a fix | ✅ **Closed** (not planned) |
| [#3265](https://github.com/Mapsui/Mapsui/issues/3265) | 2025-12-26 | WMS maps are not displayed | Many WMS services fail with `WmsProvider` on MAUI: missing extents, EPSG:0/900913/CRS:84 not handled, layer names with ":" rejected; asks for a supported-CRS list. | `WmsProvider.GetExtent` only uses an exact CRS bounding-box match; there is no CRS alias handling and no public supported-CRS list; `AddLayer` still throws for unknown names. No WMS fixes since. | 🟢 Kept open. **Keep**: real WMS compatibility gaps with a test list from the reporter. | 80%, some failures may be configuration | 🟢 **Kept open** |

## Batch 15: 2025-12-31 to 2026-02-27

Closed 5, kept 5.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#3268](https://github.com/Mapsui/Mapsui/issues/3268) | 2025-12-31 | Crash with MAUI Android 7.0 | Getting-started MAUI app built for net10.0-android crashes on Android 7 (API 24) with a JNI local-reference-table overflow full of HTTP header strings; does not happen when built for net9.0-android. | `Mapsui.UI.Maui` targets `net9.0;net9.0-android`. The overflow is in the .NET 10 Android HTTP handler copying response headers, not in Mapsui code; reducing `TileFetchPlanner.DefaultNumberOfSimultaneousFetches` did not help. | **Close** as not planned: .NET 10 Android runtime problem on a very old Android version; suggest reporting to dotnet/android. | 70%, cause is outside Mapsui but not proven; a newer SDK may already fix it | ✅ **Closed** (not planned) |
| [#3270](https://github.com/Mapsui/Mapsui/issues/3270) | 2026-01-07 | Performance issue when using ObservableMemoryLayer | WPF flight track appended to an `ObservableMemoryLayer` slows down as points grow since 5.0.0-beta14. | `ObservableMemoryLayer` unchanged since. The reporter switched to `WritableLayer` and got a steady 120 fps; the maintainer asked for a minimal repro (2026-01-13), which never came. | **Close** as stale: no repro, and the reporter has a working alternative. | 75%, the slowdown itself was never explained | 🟢 **Kept open** |
| [#3278](https://github.com/Mapsui/Mapsui/issues/3278) | 2026-01-18 | GraphicsRefresh for smaller area to preserve battery life | Redraw only the old and new GPS position instead of the full map. | Implemented: `RefreshRequest` with `DirtyRect` and `Map.RefreshGraphics(dirtyRect)`, persistent surface (PR #3305, #3330); `MyLocationLayer` requests dirty-rect refreshes. | ✅ Closed. **Close** as implemented by the partial-refresh work. | 92%, verified the code path but not measured battery use | ✅ **Closed** (completed) |
| [#3284](https://github.com/Mapsui/Mapsui/issues/3284) | 2026-01-27 | Change ObservableMemoryLayer.ObservableCollection type to INotifyCollectionChanged | Accept any `INotifyCollectionChanged` instead of `ObservableCollection<T>`. | Still `ObservableCollection<T>` in `ObservableMemoryLayer` and `ObservableCollectionLayer`. The maintainer explained that a custom interface would be needed and suggested copying `ObservableCollectionLayer`. | ✅ Closed. **Close** as not planned, with the copy-the-layer workaround. | 80%, the maintainer already declined it in a comment | ✅ **Closed** (completed) |
| [#3290](https://github.com/Mapsui/Mapsui/issues/3290) | 2026-02-03 | Performance issue when pointer move | Avalonia: moving the mouse over the map re-renders everything, so the UI lags with thousands of features. | The main cause (explicit `RefreshGraphics` on pointer move) was removed in PR #3293 (merged). PR #3295 (merged) improved rendering performance. Remaining redraws when overlaid Avalonia controls change are Avalonia's invalidation behaviour. | **Close** as fixed by PR #3293. | 75%, the leftover Avalonia-triggered redraws were not addressed | ✅ **Closed** (completed) |
| [#3291](https://github.com/Mapsui/Mapsui/issues/3291) | 2026-02-04 | Allow developers to choose what SQLite implementation they use | Make `Mapsui.Extensions` depend only on `SQLitePCLRaw.core` so apps can bring SQLCipher etc. | `Mapsui.Extensions.csproj` still references `SQLitePCLRaw.config.e_sqlite3` and `SourceGear.sqlite3`. The maintainer was undecided (or split the package) but did not reject it. | **Keep**: valid, still open packaging request. | 65%, the maintainer said it is not short-term; Close as not planned would also be reasonable | 🟢 **Kept open** |
| [#3296](https://github.com/Mapsui/Mapsui/issues/3296) | 2026-02-11 | Pass PointFeature data to AnimatedPointFeature | `AnimatedPointLayer` drops the target feature's `Data`. | `AnimatedPointLayer.SetAnimationTarget` now copies `Fields` and `Styles`, but not `IFeature.Data`. The maintainer agreed it should be added. | 🟢 Kept open. **Keep**: `Data` is still not copied; small PR. | 85%, fields are already copied, which may cover part of the need | 🟢 **Kept open** |
| [#3297](https://github.com/Mapsui/Mapsui/issues/3297) | 2026-02-19 | MapControl Leaks with missing cleanup for OpenInBrowser | Disposed MapControl leaks via the static `PlatformUtilities.SetOpenInBrowserFunc(OpenInBrowser)` and the RenderController callback. | Unchanged: `Mapsui.UI.Shared/MapControl.cs` still calls `PlatformUtilities.SetOpenInBrowserFunc(OpenInBrowser)` (instance method into a static), and `RenderController` holds `InvalidateCanvas`. | 🟢 Kept open. **Keep**: leak still present. | 95% | 🟢 **Kept open** |
| [#3299](https://github.com/Mapsui/Mapsui/issues/3299) | 2026-02-25 | Mapsui.Avalonia throws System.TypeLoadException in Render method when using Avalonia 12.0.0-preview1 | Mapsui.Avalonia (built for Avalonia 11) breaks in Avalonia 12 apps. | A separate `Mapsui.Avalonia12` package and project exist (commit "Add support for Avalonia 12"), and the docs tell Avalonia 12 users to install it. | ✅ Closed. **Close** as implemented: use `Mapsui.Avalonia12`. | 95% | ✅ **Closed** (completed) |
| [#3300](https://github.com/Mapsui/Mapsui/issues/3300) | 2026-02-27 | Windows Forms set 'LoggingWidget.ShowLoggingInMap = ActiveMode.No' Invalid,Debugging information always displays. | The logging widget still shows text in WinForms debug builds despite `ShowLoggingInMap = No`. | `ShowLoggingInMap` is only checked when an entry is logged; `LoggingWidgetRenderer` draws any entries already in the queue, so entries logged before the setting changed stay visible. A user workaround (`Enabled = false`) is in the comments. | **Keep**: small fix (check `ShowLoggingInMap` in the renderer or clear on change). | 70%, root cause inferred from code, not reproduced | 🟢 **Kept open**. Fix in PR [#3452](https://github.com/Mapsui/Mapsui/pull/3452), which closes it on merge. |

## Batch 16: 2026-03-20 to 2026-12-09

Closed 7, kept 2.

| # | Created | Title | What it is about | Current state in code | Advice | Confidence | Decision |
|---|---|---|---|---|---|---|---|
| [#3310](https://github.com/Mapsui/Mapsui/issues/3310) | 2026-03-20 | Label collision detection & line-following rotation | A user shares a custom renderer for label collision culling and line-following labels. | No collision is implemented: `LabelStyle.CollisionDetection` exists but no renderer uses it. The feature request itself is tracked in open #362. | ✅ Closed. **Close** as a shared approach rather than an actionable issue; the request is tracked in #362. | 80%, could be kept as reference, but it duplicates #362 | ✅ **Closed** (completed) |
| [#3341](https://github.com/Mapsui/Mapsui/issues/3341) | 2026-04-29 | Add a group layer | A container/group layer for tree-style layer management (toggle a group at once). | `LayerCollection` has ordering groups (PR #2762, documented under layer groups) but no hierarchical container layer. The maintainer said not soon; charlenni showed toggling by `Layer.Group`. | **Close** as not planned: groups plus filtering on `Group` cover toggling; hierarchy belongs in the app's tree. | 70%, a valid feature request that is not built | ✅ **Closed** (not planned) |
| [#3348](https://github.com/Mapsui/Mapsui/issues/3348) | 2026-05-10 | Blank window Avalonia in blank new project | Blank map when following the quickstart with an Avalonia 12 template. | Resolved in the comments: Avalonia 12 needs `Mapsui.Avalonia12`; the reporter confirmed. The docs (`docs/general/markdown/index.md`) now say to install `Mapsui.Avalonia12` for Avalonia 12. | ✅ Closed. **Close** as fixed (docs updated, correct package confirmed). | 95% | ✅ **Closed** (completed) |
| [#3363](https://github.com/Mapsui/Mapsui/issues/3363) | 2026-05-19 | Persistent cache in WmsProvider | How to get a persistent cache with `WmsProvider` on MAUI. | `WmsProvider.CreateAsync` accepts an `IUrlPersistentCache` (and has `WmsProvider.DefaultCache`) and uses it when fetching. The reporter passes their own `DefaultCache` property, which is never assigned, so it is null. `SqlitePersistentCache` in `Mapsui.Extensions` implements `IUrlPersistentCache`. | ✅ Closed. **Close** as answered: pass a `SqlitePersistentCache` instance. | 90%, a usage question; the existing code supports it | ✅ **Closed** (completed) |
| [#3376](https://github.com/Mapsui/Mapsui/issues/3376) | 2026-07-01 | Upgrade SkiaSharp to 4.X | Move to SkiaSharp 4 for performance and compatibility. | PR #3390 "Support SkiaSharp 4 in MAUI and Avalonia 12 consumers" was merged and released in 5.2.0-beta.1. Core still builds against 3.119.4 but rolls forward to 4.x; Uno uses SkiaSharp 4. A full move is blocked by Avalonia. | ✅ Closed. **Close** as implemented: SkiaSharp 4 consumers are supported since 5.2.0-beta.1. | 85%, the build still pins 3.x by design | ✅ **Closed** (completed) |
| [#3385](https://github.com/Mapsui/Mapsui/issues/3385) | 2026-08-19 | Could consideration be given to supporting asynchronous rendering of vector layers | UI freezes with 10k+ polygons; asks for background rendering. | `RasterizingTileLayer` already rasterizes vector layers on a background thread (sample `RasterizingTileLayerWithThousandsOfPolygonsSample`). The reporter says it is still slow at full extent but gave no sample. | **Close** as implemented (`RasterizingTileLayer`); invite a new issue with a sample. | 70%, the reporter's remaining slowness is unexplained | ✅ **Closed** (not planned) |
| [#3411](https://github.com/Mapsui/Mapsui/issues/3411) | 2026-10-22 | Support Uno Platform 7 | Build `Mapsui.Uno.WinUI` for Uno 7 / net10.0. | PR #3412 "feat: support Uno Platform 7" merged; `global.json` pins `Uno.Sdk` 7.0.5 and the project targets `net10.0;net10.0-windows10.0.19041`. | ✅ Closed. **Close** as implemented by PR #3412. | 97% | ✅ **Closed** (completed) |
| [#3447](https://github.com/Mapsui/Mapsui/issues/3447) | 2026-12-06 | Animation hangs when to many threads running | The render invalidate loop runs on the thread pool, so animations stall when tile work saturates the pool. | Unchanged: `RenderController` still starts `Catch.TaskRun(InvalidateLoopAsync)` with `AsyncAutoResetEvent`s and `Thread.Sleep`. | 🟢 Kept open. **Keep**: still present, and the issue proposes a concrete fix. | 95% | 🟢 **Kept open** |
| [#3449](https://github.com/Mapsui/Mapsui/issues/3449) | 2026-12-09 | Mapsui.UI.Uno: map renders blurry on displays with RasterizationScale > 1 (pixel density hardcoded to 1f) | Uno software path renders at 1x and is stretched at fractional scaling. | Unchanged: `SKCanvasElementRenderControl.GetPixelDensity() => 1` in `Mapsui.UI.WinUI/RenderControl.cs` (linked into the Uno project). | 🟢 Kept open. **Keep**: open bug with an analysis. | 95% | 🟢 **Kept open** |

## Comments posted

The comments posted during the review, by issue number.

### #231: Add HotSpot

> Closing as implemented: point styles have `RelativeOffset`, which moves the anchor point by a fraction of the symbol's width and height, in addition to `Offset` in pixels.

### #261: Widget HorizontalAlignment Stretch option

> Closing as implemented: widgets support `HorizontalAlignment.Stretch`.

### #334: Projection

> Closing as implemented: the map has a `CRS`, providers can declare their own `CRS`, and `ProjectingProvider` converts between them. See the projections page in the documentation and the projection samples.

### #346: Redesign of HoverLayers/InfoLayers, and handling user input events

> Closing as outdated: `HoverLayers` and `InfoLayers` were removed. Layers now opt in with `IsMapInfoLayer`, the map has `Tapped` and `PointerMoved` events, and editing (including dragging) is handled by `EditManager`.

### #378: Adding support for Ali Ashraf's vector tiles

> Closing: vector tile support is available in `Mapsui.Experimental.VectorTiles`, which builds on VexTile and its renderer derived from AliFlux's work. Thanks for the original work!

### #383: Collision detection

> Closing this one. It was a design discussion about symbol and label placement for vector tiles. The open question of overlapping labels is tracked in #362.
>
> Note: `LabelStyle.CollisionDetection` is still in the API, but no renderer reads it, so setting it has no effect.

### #387: DataSource informing Layer about DataChanged

> Closing as implemented. Since 2022 a data source can notify its layer of changes: implement `IDynamicProvider` (which combines `IProvider` with `IDynamic`) and call `DataHasChanged()` to raise `DataChanged`. `Layer` subscribes to that event automatically when its `DataSource` implements `IDynamic`. See `GpsTrackSample` and `AnimatedBusSample` for examples.
>
> The 2024 request for details of what changed (added, removed or modified features) is not covered. Please open a new issue for it if it's still needed.

### #394: TileLayer - surface worker count

> Closing because the fetching was redesigned. `TileLayer` no longer has its own `FetchMachine`: all layers are now fetched through one central `DataFetcher` (#3032). If you need to configure the number of concurrent fetches, please open a new issue.

### #411: Fetching strategy

> Closing. Thanks for the detailed write-up, and both points have since been addressed:
> - The default limit of 2 connections per host came from .NET Framework's `ServicePointManager`. Modern .NET does not have this limit.
> - Fetching is now central (#3032). It works on the latest viewport and cancels fetches that are no longer needed.

### #418: Add spatial index

> Closing as implemented. `Mapsui.Nts` has `IndexedMemoryProvider`, and `GeoJsonProvider` uses a spatial index too. Both use the NTS `STRtree`.

### #533: Changing SVG Bitmaps from object type Stream to String

> Closing as resolved by the image redesign (#2894). `BitmapRegistry` is gone. Images are now specified with an `ImageSource` URI, and there is an explicit `svg-content://` scheme for SVG strings. SVG detection on bytes also handles files that start with `<?xml`.

### #598: How to draw layers with ordering priority?

> Closing as implemented in #2762. `LayerCollection` now supports ordering groups: `Add(layer, group)` and `Insert(index, layer, group)`. A layer in a higher group is always drawn above layers in lower groups, which is the 'Level' idea from this discussion. There are also `AddOnTop`, `AddOnBottom`, `MoveUp`, `MoveDown`, `MoveToTop` and `MoveToBottom`.

### #635: Callouts

> Closing as implemented: Mapsui has a built-in `CalloutStyle`, drawn by the Skia renderer.

### #673: Expose a way to change number of tile fetch workers

> Closing because fetching was redesigned (#3032). Layers no longer have their own fetch workers; all fetching goes through the central `DataFetcher`. Please open a new issue if you need to configure the number of concurrent fetches.

### #695: Owner drawn bitmap type

> Closing as implemented: you can draw your own symbols with a custom style renderer (`MapRenderer.RegisterStyleRenderer` or `RegisterPointStyleRenderer`), and whole layers with a custom layer renderer (#2920). See `CustomStyleSample`, the `CustomPointStyle*` samples and `CustomLayerRendererSample`.

### #783: Refactor callout

> Closing: the callout refactor is done. `CalloutStyle` is part of Mapsui and drawn directly by the Skia renderer, not by a Xamarin.Forms view.

### #967: Enabling margin in GetMapInfo

> Status update (December 2026): this is still open. `IMapRenderer.GetMapInfo` now has a `margin` parameter, documented as "Extra hit area radius in pixels", but the Skia renderer ignores it and still checks only the single pixel under the pointer. `MapControl` also never passes a margin. So setting a margin currently has no effect.
>
> The workaround from earlier in this thread still applies: use larger symbols with a semi-transparent (not fully transparent) edge.

### #976: Mouse Wheel Zoom support on iPadOS

> Status update (December 2026): the native `Mapsui.UI.iOS` control has no scroll-wheel handling. A possible implementation is a `UIPanGestureRecognizer` with `AllowedScrollTypesMask` set, available since iOS 13.4, translating the scroll delta into `Navigator.MouseWheelZoom`.
>
> The MAUI `MapControl` already zooms on SkiaSharp's `WheelChanged` touch event. I haven't verified whether SkiaSharp raises that event on iPadOS.

### #1031: support for graticules

> Closing as implemented: `GridLayer` draws a reference grid that zooms and pans with the map, which is useful when there is no background map. See `GridLayerSample`. It draws the grid in the map's coordinate system, not as lat/lon graticules; please open a new issue if you need those.

### #1072: WFS support

> Closing: `WFSProvider` (in Mapsui.Nts) is maintained and has several samples: `WfsSample`, `WfsGeometryFilterSample` and `WfsOgcFilterSample`. Please open a specific issue for any WFS problem you run into.

### #1126: Labeling Streets

> Status update (December 2026): `LabelStyle` still cannot rotate labels or place them along a line.
>
> What is possible now:
> - A custom style renderer (`MapRenderer.RegisterStyleRenderer`) can draw text along a line with SkiaSharp's `DrawTextOnPath`. See `CustomStyleSample` for how to register one.
> - The experimental vector tile renderer (`Mapsui.Experimental.VectorTiles`) already draws text along paths for vector tile data.
>
> Related: overlapping labels are tracked in #362.

### #1171: Consider making the library strong named

> Closing as not planned. Mapsui now targets only .NET 8 and later, where strong naming has no effect: the runtime does not validate strong-name signatures. It only mattered on .NET Framework, which Mapsui no longer supports.

### #1184: ImageLayer: load multi-layer Geotiff files, SkiaRender slowly

> Closing as stale. Since 2021 the WPF renderer was removed and the Skia renderer was largely rewritten. If loading several GeoTIFFs is still slow on the current version, please open a new issue with sample files to reproduce it.

### #1322: [XForms] MapView and MapControl inherit directly from Layout

> Closing as outdated: Xamarin.Forms is no longer supported. The MAUI `MapView` now derives directly from `MapControl`.

### #1329: Add equality operators to Point geometry

> Closing as implemented. `Mapsui.Geometries` was replaced by NTS, and `MPoint` implements `IEquatable<MPoint>` with `==` and `!=`.

### #1360: What to make nullable and what not?

> Closing: nullable reference types are enabled across the repository and these decisions have been applied.

### #1370: Remove CalloutStyle toggling samples and replace with Layer.Info toggling

> Closing as outdated: the Xamarin.Forms samples are gone. Taps are now handled cross-platform with `Map.Tapped`.

### #1400: Design proposal for animations

> Closing as implemented: animations live in `Mapsui.Animations` (`Animation`, `IAnimatable`) and are updated from the render loop.

### #1409: Add compiled code samples to the documentation

> Closing as implemented: `docs/codesamples/` contains a page per sample, generated by `Scripts/BuildSampleCodePages.ps1`, that includes the compiled sample source.

### #1448: Separate rendering process in two parts

> Closing as implemented: rendering now has a separate step that creates drawables (`IDrawable`, `DrawableCache`, `ITwoStepStyleRenderer`) before they are drawn.

### #1450: How to name the 'Layers'?

> Closing: this was decided for v4. The projects are now named `Mapsui.Tiling`, `Mapsui.Nts`, `Mapsui.ArcGIS` and `Mapsui.Extensions`.

### #1478: Vector tile layers

> Closing: thanks for sharing back then. Vector tile support now has its own project, `Mapsui.Experimental.VectorTiles`.

### #1493: track and pins order on map

> Closing as resolved: as found in this thread, use `Layers.Insert` to put the track below the pins. Mapsui now also has layer groups (`Map.Layers.Add(layer, group)`) for this.

### #1510: Offline map and zoom/unzoom causes app crash

> Closing as outdated: the crash was in the Xamarin.Forms `MapView`, which is no longer part of Mapsui. Please open a new issue if you see something similar with the current version.

### #1546: [Regression] Pin callout is not shown when user clicks on the pin

> Closing as outdated: Xamarin.Forms is no longer supported. If pin callouts don't show with the MAUI `MapView`, please open a new issue.

### #1577: Blank map on Xamarin Android using "Mapsui for Xamarin.Forms getting started"

> Closing as outdated: the Xamarin.Forms getting-started guide and the MvvmCross sample no longer exist. Please follow the current getting-started guide on mapsui.com and open a new issue if the map stays blank.

### #1594: Proposal: Rename IProvider to IDataSource

> Closing as not planned. Renaming `IProvider` would break almost every user for a naming improvement. If the data source abstraction needs to change, a better route is to introduce new interfaces next to `IProvider`, so existing code keeps working.

### #1639: Trouble with Navigator.NavigateTo and Map.Home

> Closing as outdated: `Map.Home` was removed, and `Navigator` now waits until the map has a size before running navigation calls made during startup. Please open a new issue if the initial viewport is still wrong on the current version.

### #1654: The data source of the layer is projectingprovider, and labelstyle is invalid

> Closing: this was fixed in #1683 (October 2022).

### #1677: WPF MapControl - Info event NumTaps is always 1

> Closing as outdated: `NumTaps` no longer exists. Tap events now carry a `GestureType` (`SingleTap`, `DoubleTap`, …), handled the same way on all platforms.

### #1682: PinClicked is called 3 times when a pin is clicked

> Closing: input handling was rewritten since 4.0, and `PinClicked` should now be raised once per tap. `PinClickedEventArgs.GestureType` tells a single tap from a double tap. Please open a new issue if you still see repeated events on the current version.

### #2074: GPS Animation sample

> Closing as implemented: `GpsTrackSample` animates the GPS track that luckydaxiang shared in this thread. Thanks!

### #2085: Mapsui.Samples.Forms.iOS does not properly ask for location permission

> Closing as outdated: the Xamarin.Forms samples are no longer part of the repository.

### #2115: Centering the map doesn't work after a WMS map was loaded

> Closing as outdated: `Map.Home` was removed, and `Navigator` now waits until the map has a size before running navigation calls made during startup. Please open a new issue if centering still fails on the current version.

### #2122: MapControl WPF: Overridable IsInBoxZoomMode method

> Thanks for the request. The WPF `MapControl` was rewritten on top of the shared `ManipulationTracker`, and the box zoom with `IsInBoxZoomMode` and the select rectangle was removed in that rewrite, so there is no longer a method to make overridable. If you need box zoom or configurable key handling on the current version, please open a new issue describing the use case.

### #2226: Avalonia MapControl Hangs App if no Internet Connection

> Closing this as stale. We could not reproduce the hang (see the minimal repro linked above), and data fetching has since been completely rewritten in the centralized `DataFetcher` (PR #3032). If the app still hangs without internet on the current version, please open a new issue with a reproducible sample.

### #2250: Let the user fetch the feature info of the MapInfoEventArgs

> This is implemented. The event args (`MapInfoEventArgs`, `MapEventArgs` and `WidgetEventArgs`, through `BaseEventArgs`) now have `GetMapInfo(layers)` and `GetRemoteMapInfoAsync(layers)`, so feature info is only fetched when the user asks for it and for the layers passed in. `IsMapInfoLayer` was removed.

### #2254: Dispose the samples

> Status from a review of the open issues (AI-assisted, December 2026): still wanted. The MAUI sample app already disposes the previous sample (`SampleScene` calls `(sample as IDisposable)?.Dispose()`). The WPF sample app (`Window1`) and the other sample apps only clear the layers, so they still need the same change. Note that #2284 (make `ILayer` non-disposable in 6.0) will reduce how many samples need disposing at all.

### #2258: Make rasterizing (a performance optimization) the responsibility of the Renderer

> Status from a review of the open issues (AI-assisted, December 2026): still wanted, and on the 6.0 milestone. `RasterizingLayer` and `RasterizingTileLayer` are still wrapper layers. The rendering engine plan for Mapsui 6 (`plans/todo/rendering-engine-plan.md`) makes raster fallback a renderer concern, which is the direction of this issue; it is not built yet.

### #2259: Memory leak WinUI 3

> Thanks for the detailed analysis. Since 4.1.1 much of this code has been replaced: `BitmapRegistry` was removed (PR #2632) and the `FetchWorker` was replaced by the centralized `DataFetcher` (PR #3032). The remaining `Color` and `Easing` instances are static and do not grow with the number of maps.
>
> Closing this for now. If you still see pages kept in memory on the current version, leave a comment here with a sample and the retention path from the memory profiler, and we'll reopen it.

### #2263: MapInfo

> Closing as not planned. `MapInfo.ScreenPosition` is relative to the map control. To get a window position, add the control's position in the window. Mapsui also has built-in callouts now (`CalloutStyle`), so for many uses you no longer need a native popover.

### #2265: Add samples to show single icon representing a cluster of points BEFORE Zooming

> Closing as implemented: see `ClusteringSample`, which uses a `ClusteringProvider` and a cluster style that shows the point count.

### #2266: Add Sample to zoom to the extent of a set of points

> Closing: use `map.Navigator.ZoomToBox(extent)` with the extent of your features (e.g. `layer.Extent`). `GeoJsonSample` and several other samples show this.

### #2328: Add Map extensions to allow users to easily add functionality composed of several core components

> This has been built as `MapBuilder` in the Mapsui package, with fluent methods like `WithZoomButtons()`, `WithLayer(...)` and `WithWidget(...)` and a `Build()` call, plus `WithOpenStreetMapLayer(...)` and `WithScaleBarWidget(...)` extensions in Mapsui.Tiling. See the MapBuilder sample. Suggestions for more builder methods are welcome in a new issue.

### #2362: Custom IViewportLimiter's Limit function is not called

> Closing this because we cannot reproduce it from the current code: every viewport change in the `Navigator` (gestures, animations, navigation calls and resizes) goes through `Navigator.Limiter.Limit`, and several samples use a custom limiter. If your custom limiter is still not called on the current version, please open a new issue with a small sample and the Mapsui version.

### #2372: Make the MapControl disposable and not the Map

> Closing as superseded by #3451.
>
> The direction has turned the other way from this proposal. The render cache ownership decision (`docs/decisions/0001-render-cache-ownership.md`) put the caches in the map's `RenderService`, so the `Map` is the object that owns the expensive resources. For 6.0 we go one step further: the app creates and disposes the `Map`, and the `MapControl` creates no map, disposes no map, and is not disposable itself. Its own cleanup (redraw loop, surfaces, event handlers) moves to attach/detach, because WPF, Avalonia, WinUI and MAUI never call `Dispose` on a control anyway. Details in #3451.

### #2386: BitmapRegistry.Unregister() doesn't remove bitmap from lookup array

> `BitmapRegistry` no longer exists. It was removed in PR #2632, and images are now referenced by `ImageSource` URIs (PR #2894), so this bug can no longer occur. If you run into a similar problem with the image cache, please open a new issue.

### #2395: More shared touch/mouse handling over all platforms

> This has been done. Touch and mouse handling is now shared through `ManipulationTracker`, `TapGestureTracker` and `FlingTracker` in `Mapsui.Manipulations`, and the platform MapControls call the shared `OnMapPointerPressed/Moved/Released/Tapped` handlers in the shared `MapControl` code. Specific problems on a platform can go in new issues.

### #2421: Add feature sorting mechanism

> Thanks for the discussion. This was implemented in PR #2438: every layer now has `ILayer.SortFeatures`, a function that receives the features and returns them in the order they should be drawn, so you can sort on any field you like. Closing this. Please open a new issue if something is missing.

### #2480: Any way to draw different colors along the normal direction of the line using an offset value?

> Thanks for the question. As suggested above, you can get two colours by adding two styles to the feature (a solid line underneath and a dashed line on top). For full control, for example lines offset along the normal, you can now write your own Skia style renderer and register it with `MapRenderer.RegisterStyleRenderer`. Closing this as answered. Feel free to open a new issue if you run into a specific limitation in the current version.

### #2525: UserControl on a pin

> Thanks for the question. To recap: you can use the screen position from the Info/Tapped event to place your own control over the map, or use a `CalloutStyle` (see the Info \| SingleCallout sample). Closing this as answered. Please open a new issue if you need something more specific in the current version.

### #2566: Documentation improvements for v5

> v5 has been released (we are now at 5.2), and the docs have moved to the new markdown site. Closing this tracking issue. If you notice a specific gap in the documentation, please open a new issue for it.

### #2576: Allow adding EventHandlers

> This has been implemented. `Map` now has `Tapped`, `PointerPressed`, `PointerMoved` and `PointerReleased` events, the MapControl exposes `MapTapped`, `MapPointerPressed`, `MapPointerMoved` and `MapPointerReleased`, and every widget (`BaseWidget`/`IWidget`) has `Tapped`, `PointerPressed`, `PointerMoved` and `PointerReleased`. Closing.

### #2588: Animations freeze in WPF under heavy load.

> Thanks again for the detailed analysis. The `System.Threading.Timer` based invalidation you identified has since been replaced: a single, serialized render loop (`RenderController`) now advances the navigator animations inside the render call, so steps can no longer run in parallel or back-to-back. Closing as fixed. If you still see animations stop early on the current version, please open a new issue with a repro.

### #2595: Can use RasterizingLayer and open IsMapInfoLayer=true,performance degradation

> Closing this because we could not reproduce it and there is not enough information to investigate. Rasterizing layers and map info have changed a lot since then. If you still see the slowdown on the current version, please open a new issue with a small sample that shows it.

### #2605: Performance collapse with many Refresh calls and zooming out

> The fetch machinery was rewritten. Fetching now goes through the `DataFetcher` (PR #3032), which only stores the latest viewport and signals a channel instead of starting and stopping fetch workers on every refresh. That was the churn identified as the cause here. Closing. Please open a new issue if the many-refreshes scenario is still slow on the current version.

### #2615: Viewport.Rotation could get to 360 ° or more

> Thanks for raising this and for the discussion. We are keeping rotation unnormalized on purpose: it keeps the animation logic simple and still allows any rotation. If you need a 0–360 heading, normalize it in your own code, for instance with `RotationSnapper.NormalizeRotation`, or with `rotation %= 360` before calling `RotateTo`. Closing as by design.

### #2627: Improve RasterStyle

> `RasterStyle` now has an `Outline` property. For more advanced raster effects you can write a custom style renderer and register it with `MapRenderer.RegisterStyleRenderer`, so we don't plan to add more options to `RasterStyle` itself now. If we need a specific option later we'll pick it up then. Closing.

### #2649: IDisposable guidelines

> Closing this discussion as decided. The guidelines are in the docs: keep `IDisposable` out of the core and push it to the surface (code quality standards), Skia resources are owned by the `Map`'s `RenderService` rather than by renderers (architecture principles and decision 0001 on render cache ownership). We keep `IDisposableAnalyzers`.
>
> The next steps are planned for 6.0: the app creates and disposes the `Map` and the `MapControl` is not disposable (#3451), and `ILayer` stops being disposable (#2284).

### #2701: RasterizingLayer performance and display

> Thanks for the detailed questions. As discussed above, drawing tens of thousands of constantly changing lines is expensive because each line is converted to a Skia path again when a tile is rendered. For that scale, a custom style renderer that caches the paths (registered with `MapRenderer.RegisterStyleRenderer`, which the rasterizing layers also use) is the way to go. Closing as answered. Please open a new issue with a sample if you hit a specific problem on the current version.

### #2703: Let Map be Disposable but not the MapControl

> The first half of this is built: `Map` owns and disposes its `RenderService` and `DataFetcher`. The `MapControl` half is not finished: it still creates a default `Map`, and on Avalonia and MAUI it even disposes a `Map` the app assigned.
>
> For 6.0 we decided to go all the way, as proposed here: the `MapControl` creates no map, disposes no map, and is not disposable itself; the app creates and disposes the `Map`. That is tracked in #3451, so closing this one in favour of it.

### #2704: WPF: Shape layer performance issue

> Thanks for the detailed analysis and the sample files. They are now part of the samples as `BigShapefilesSample` (PR #3228), which loads the shapefile once into a `MemoryLayer` and rasterizes it. Your `GeometrySimplifyAndClippingProvider` is also included. Since then, fetching has been centralised in a new `DataFetcher`. Closing this. If you still see poor performance with that setup on the current version, please open a new issue.

### #2732: Feature export problem with RenderToBitmapStream

> Glad you found the cause: the custom style renderer must be registered with the renderer used for the export. In current versions custom style renderers are registered globally with `MapRenderer.RegisterStyleRenderer`, so a new `MapRenderer` picks them up as well. Closing this as resolved.

### #2791: PIN ORDER WORKING NOT CORRECT

> As mentioned above, you can control the draw order of features with the `SortFeatures` function on the layer. Closing this since there was no follow-up. If the order of pins is still wrong in the current version, please open a new issue with a small sample.

### #2836: Custom TileLayer from Stadia maps

> Thanks for sharing the solution: Stadia tiles load once the API key is sent with the `Stadia-Auth` header (or as the `api_key` URL parameter). For retina tiles you can fill in the `{r}` part of the URL yourself before creating the tile source. Closing this, as it is a configuration matter and not something to change in Mapsui.

### #2852: Outdated map

> As you found, Bing Maps shows the same imagery in the browser. Mapsui only displays the tiles that the provider serves, so the age of the imagery is up to the tile provider. Issue #2836 has an example of adding another provider (Stadia Maps). Closing this.

### #2918: MVVM pattern for WPF

> The WPF `MapControl` now has a `Map` dependency property (PR #3193), so you can bind it from XAML, for example `Map=\"{Binding Map}\"`, to a non-static property on your view model. Closing this as implemented. If binding still gives problems on the current version, please open a new issue.

### #2939: RasteringLayer Display Not Updating After Data Source Changed

> The `RasterizingLayer` has been reworked on top of the new centralised `DataFetcher`. A call to `Map.Refresh()` / `MapControl.Refresh()` now always re-rasterizes the layer for the current viewport; the check that skipped this when the viewport was unchanged is gone. Closing this as fixed. If you still see it on the current version, please open a new issue with a small sample.

### #2958: Beta 12 Blazor map control exception in AOT mode

> This was fixed in beta.13: the interop call is now wrapped in a try/catch, so it no longer brings the page down in AOT mode. Closing this. If you run into AOT problems with the Blazor control on the current version, please open a new issue.

### #3027: Map is blank in Avalonia Web Application in Edge and Chrome

> The investigation showed that the OpenStreetMap tile servers reject the tile requests from this site in Chromium browsers (a CORS error in the developer tools). It works locally and in Firefox, so this comes from the OSM tile usage policy and not from Mapsui. A custom domain, caching or a commercial tile provider may help. Closing this. If you find something Mapsui does wrong in the requests, please open a new issue.

### #3052: [WinUI] Zoom causes ViewportChanged events on non-UI thread

> As of PR #3428, animations, including zoom animations, are advanced in the render pipeline on the draw thread. On WinUI that is the UI thread, so `ViewportChanged` during a zoom is no longer raised on a background thread. Closing this as fixed. If you still see it on the current version, please open a new issue.

### #3060: ImageStyle does not work when rendering to a bitmap

> Thanks again for the clear report and the workaround. Mapsui now has `Map.RefreshDataAsync()` (PR #3302). It awaits all pending fetches for the viewport, including the images in the `ImageSourceCache`. So the pattern for rendering to a bitmap is: await `map.RefreshDataAsync()`, then call `MapRenderer.RenderToBitmapStream(map)`. This is described on the 'Generating Static Images' documentation page. I'm closing this as implemented. If symbols still go missing with this pattern on the current version, please open a new issue.

### #3067: IllegalArgumentException: Invalid PointerIndex -1 in MotionEvent During Zoom on Mapsui.Uno.WinUI (Beta 5.0.16)

> Closing this because there has been no reproduction sample since the last request. Mapsui only uses Uno's manipulation events and does not handle pointer indexes itself, so this looks like an issue with `FlipView` in Uno. If it still happens with the current Mapsui and Uno versions, please open a new issue with a small repro, ideally also reported to Uno.

### #3068: App crashes when adding pin bitmaps in .NET MAUI using Mapsui (no exception shown)

> This was reported for Mapsui 4.1.8 with `BitmapRegistry` and `SymbolStyle.BitmapId`. Those APIs no longer exist in v5. Images, including SVGs, are now assigned through `ImageStyle` with an image source URI such as `embedded://` or `file://` (see the ImageSource documentation). I'm closing this as outdated. If an SVG still crashes on the current version, please open a new issue and attach the SVG.

### #3069: Nuget version conflict on Mapsui.Avalonia 4.1.9

> Thanks for reporting. This HarfBuzzSharp conflict was in Mapsui.Avalonia 4.1.9. Mapsui v5 depends on current Avalonia 11.3.x and HarfBuzzSharp 8.x, so this conflict no longer applies. It is also tracked in #3094. Closing as outdated. Please open a new issue if you see a package conflict with the current version.

### #3094: Mapsui.Avalonia 4.1.9 does not work with Avalonia 11.3.4

> The HarfBuzzSharp conflict came from Mapsui.Avalonia 4.1.9 pinning HarfBuzzSharp below 8.0. Mapsui v5 (now 5.2.0) uses Avalonia 11.3.x and HarfBuzzSharp 8.x, so the two can be used together. Closing as outdated. Please open a new issue if you run into a dependency conflict with the current version.

### #3115: Scroll wheel zooming ignores every other scroll event

> I could not reproduce this with the Uno desktop sample on main, and there was no reply to the follow-up question. Closing for now. If you still see every other wheel event ignored with the current version, please open a new issue with your setup, ideally reproducible in the Mapsui samples.

### #3126: Tiles are lost when customizing map data

> Thanks for investigating. This service uses its own tiling scheme and its configuration is not documented, so there is no Mapsui bug to fix here. If you work out the levels, resolutions and URL pattern, you can describe it with a custom BruTile `TileSchema` and an `HttpTileSource`. Closing this. Feel free to open a new issue if you get stuck on a specific Mapsui problem with it.

### #3159: Create a sample where a custom font is used for labels

> This is done: there is now a `CustomFontSample` (Styles category) and a `CustomFontWidgetSample`. Both load an embedded font through `Font.FontSource` (PR #3308, PR #3335). See the 'Custom Fonts' documentation page.

### #3192: Configuration of MapBuilder.

> Thanks for the idea. Configuring `MapBuilder` from `IConfiguration`/JSON is not something we plan to work on, and it's unclear whether `MapBuilder` will move in that direction at all. Closing as not planned.

### #3207: Collapse problem, always collapse when drawing graphics

> Closing this because we could not reproduce it: not in the Mapsui samples, and not with a `PointerMoved` variant of the MapInfo sample. The follow-up questions also had no reply. If the crash still happens on the current version, please open a new issue with a minimal reproducible example.

### #3223: LabelStyle displays errors on Linux and Windows

> As discussed, this came from the font not having the glyphs for the text. Mapsui now has `Font.FontSource` (PR #3308), so a font can be loaded directly from an `embedded://` or `file://` source instead of relying on fonts installed on the system. See the 'Custom Fonts' documentation and the `CustomFontSample`. Closing this. If labels still do not render with an explicitly loaded font, please open a new issue.

### #3229: Realtime update feature style

> Closing as answered: for runtime style changes, use a `ThemeStyle` (or your own `IThemeStyle`) on the layer, as shown above. If you still have a question about styling cluster features, please open a new issue that describes how your clusters are created.

### #3244: Add Icons on specific location on the map

> Closing as answered. For custom icons, use an `ImageStyle` whose image source points to the file (`file://`, `embedded://`, etc., see the ImageSource docs), preferably through a `ThemeStyle` on the layer. On missing symbols with `RenderToBitmapStream`: images are fetched asynchronously. Await `map.RefreshDataAsync()` before rendering, as described on the 'Generating Static Images' documentation page. Please open a new issue if something still doesn't work on the current version.

### #3264: Navigating to a page that contains a Mapsui Control makes the app hang up (.NET 10, iOS)

> Thanks for tracking this down. Since it also happens with a plain `SKCanvasView`, this is a SkiaSharp issue, tracked in mono/SkiaSharp#4130. The workaround you found is setting `UIDesignRequiresCompatibility` to true. Closing here because there is nothing to fix in Mapsui. If it still happens after a SkiaSharp fix, please open a new issue.

### #3268: Crash with MAUI Android 7.0

> Thank you for the report and the testing. The crash log shows a JNI local-reference overflow while response headers are copied in the .NET 10 Android HTTP stack. It only happens with net10.0-android on Android 7, not with net9.0-android, so it points to the .NET for Android runtime rather than Mapsui. Android 7 is quite old, so we won't pursue this. If it still happens with a newer .NET SDK or on a newer Android version, please open a new issue. It may also be worth reporting it to dotnet/android.

### #3278: GraphicsRefresh for smaller area to preserve battery life

> This has been implemented. `Map.RefreshGraphics` now accepts a dirty rectangle (`RefreshRequest`), and the renderer keeps a persistent surface so that only that area is redrawn (PRs #3305 and #3330). `MyLocationLayer` uses this for GPS position updates.

### #3284: Change ObservableMemoryLayer.ObservableCollection type to INotifyCollectionChanged

> Thanks for the suggestion. As explained above, supporting any `INotifyCollectionChanged` would also need an enumerable contract, so we'd have to introduce a custom interface. We don't plan to change this. The easiest route is to copy `ObservableCollectionLayer` (Mapsui.Experimental) into your project and adapt it to your collection type.

### #3290: Performance issue when pointer move

> Thanks for the sample, which made this easy to find. The redraw on every pointer move was removed in PR #3293, and rendering performance improved further in PR #3295. Some remaining redraws come from Avalonia invalidating the map when controls overlaid on it change, which is outside Mapsui's control. If you still see Mapsui-triggered redraws on the current version, please open a new issue.

### #3299: Mapsui.Avalonia throws System.TypeLoadException in Render method when using Avalonia 12.0.0-preview1

> Thanks for the report. Avalonia 12 is now supported through a separate package, `Mapsui.Avalonia12`. `Mapsui.Avalonia` stays on Avalonia 11. Please use `Mapsui.Avalonia12` in Avalonia 12 apps.

### #3310: Label collision detection & line-following rotation

> Thank you for sharing this approach, it's a useful reference. Mapsui doesn't have built-in label collision detection yet, and that feature request is tracked in #362, so I'm closing this one to keep the discussion in one place. Feel free to link this approach there, or open a PR if you want to contribute it.

### #3341: Add a group layer

> Thanks for the request. We don't plan to add a hierarchical group layer in the short run. Layers do have a `Group` property in `LayerCollection` (see https://mapsui.com/v5/working-with-layers/#layer-groups), and you can toggle all layers of a group with something like `foreach (var l in map.Layers.Where(l => l.Group == 1)) l.Enabled = false;`. A tree structure can be built on top of that in your layer-tree control.

### #3348: Blank window Avalonia in blank new project

> Thanks for confirming. Avalonia 12 apps need the `Mapsui.Avalonia12` package, and the getting-started documentation now says so.

### #3363: Persistent cache in WmsProvider

> `WmsProvider` does support a persistent cache. In your snippet, `DefaultCache` is never assigned, so `null` is passed. Pass an `IUrlPersistentCache` implementation instead, for example `new SqlitePersistentCache(\"wms-cache\")` from the `Mapsui.Extensions` package, or set `WmsProvider.DefaultCache`. If it still doesn't cache with that, please open a new issue.

### #3376: Upgrade SkiaSharp to 4.X

> SkiaSharp 4 consumers are supported since PR #3390, released in 5.2.0-beta.1. Mapsui's renderer builds against SkiaSharp 3.119.4 using only APIs that exist in both versions, so it rolls forward when your app references SkiaSharp 4. Moving the build itself to 4.x is blocked by Avalonia, which is still on 3.x. Thanks to everyone who investigated this.

### #3385: Could consideration be given to supporting asynchronous rendering of vector layers

> Closing this. For most cases `RasterizingTileLayer` is the answer (see the earlier comment and `RasterizingTileLayerWithThousandsOfPolygonsSample`). For very large polygon sets at full extent, the approach charlenni describes above is the way to go: a custom renderer that tessellates the polygons once into `SKVertices` and redraws those, as done in [VecTiles.NET](https://github.com/charlenni/VecTiles.NET). It's not something we plan to build into the core now.

### #3411: Support Uno Platform 7

> Implemented in PR #3412: `Mapsui.Uno.WinUI` now builds with Uno.Sdk 7 for net10.0. Thanks for the detailed proposal.
