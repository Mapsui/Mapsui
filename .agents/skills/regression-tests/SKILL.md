---
name: regression-tests
description: >
  Authoritative guide for working with Mapsui's rendering regression tests — running, interpreting,
  updating reference images, diagnosing failures, and adding new samples that require the
  experimental renderer. Load this skill whenever a task involves regression tests or rendering changes.
---

# Rendering Regression Tests

Tests live in `Tests/Mapsui.Rendering.Skia.Tests`. They render every sample to a PNG and compare it pixel-by-pixel against a stored reference image.

---

## Running

```powershell
# All regression tests
dotnet test Tests/Mapsui.Rendering.Skia.Tests --filter "TestSampleAsync"

# Single sample (fastest for targeted changes)
dotnet test Tests/Mapsui.Rendering.Skia.Tests --filter "FullyQualifiedName~CalloutSample"
```

---

## Results

| Result | Meaning |
|---|---|
| **Passed** | Generated image matches the reference. |
| **Inconclusive** | No reference image exists yet — the test generated one. **Visually inspect it** before promoting it to a reference. |
| **Failed** | Pixel difference exceeded the threshold. Compare generated vs. reference (paths printed in the failure message). |

Image paths:
- Generated: `Tests/Mapsui.Rendering.Skia.Tests/bin/Debug/net9.0/Resources/Images/GeneratedRegression/`
- Reference:  `Tests/Mapsui.Rendering.Skia.Tests/Resources/Images/OriginalRegression/`

---

## No network in tests

The tests may not reach outside servers. `Helpers/HttpRecorder.cs` is the app client of `HttpClientSettings.HttpClient` for the whole test assembly: it serves every request from the recordings in `Tests/Mapsui.Rendering.Skia.Tests/Resources/HttpRecordings/`, and a request without a recording fails the test with its URL. `Helpers/NetworkGuard.cs` is the second line: it refuses any request that bypasses the recorder, such as one from a third-party package with its own `HttpClient`.

The recordings are plain files: one index per sample in `Index/<SampleClass>.json`, mapping method, URL and a body hash to a response file in `Responses/`, named by the hash of its content. API keys (`key`, `token` and similar query parameters) and Bing's rotating subdomains are left out of the key.

The environment variable `MAPSUI_TEST_NETWORK` selects the mode: unset or `replay` serves recordings only; `record` sends unrecorded requests to the real server and stores the answers; `live` sends everything to the real server and stores nothing.

When a test fails with missing recordings:

1. Check that the request goes through `HttpClientSettings.HttpClient`. A sample that fetches something itself uses `SampleHttpClient` in `Mapsui.Samples.Common/Utilities`.
2. Record the sample again. Recording replaces that sample's index, so requests it no longer makes disappear from it.
   ```powershell
   $env:MAPSUI_TEST_NETWORK = "record"
   dotnet test Tests/Mapsui.Rendering.Skia.Tests --filter "FullyQualifiedName~MapRegressionTests&Name~MySample"
   Remove-Item Env:MAPSUI_TEST_NETWORK
   ```
3. Run the test again without the variable. It must pass. Commit the changed index and the new response files.
4. If the server cannot answer at all, there is nothing to record: exclude the sample with the reason, or, for a single request that fails at the server too, add it to `_unavailableRequests` in `MapRegressionTests.cs`.

A sample that logs anything at `LogLevel.Error` while it is rendered also fails, with the messages: Mapsui logs a failed fetch and carries on, so without this check a map with missing data could pass. Fix the cause; do not update the reference image. Only an error that a sample logs on purpose goes in `_expectedErrors` in `MapRegressionTests.cs`, with the reason.

Each sample also has a 30-second time limit, so a hang fails that sample instead of the whole run. `MapLiveTests` lifts the recorder and the guard on purpose: those tests check the live servers.

---

## Updating reference images after intentional changes

> **Only run this script when you have made a deliberate functional rendering change** (e.g. fixing a visual bug, changing a style default, adding a new rendering feature).
> Do **not** run it to "fix" failures caused by renderer differences — if the experimental renderer produces different output for a standard sample, that is a bug to be fixed in the renderer, not papered over with new reference images.
> There is only **one** set of reference images. The experimental renderer is expected to produce pixel-identical output to the standard renderer for all samples that are not in `ExperimentalOnlySamples`.

```powershell
.\Scripts\CopyGeneratedImagesOverOriginalImages.ps1
```

The script copies only the images whose test **failed** or was **Inconclusive** in the last run. The test writes those to `bin/Debug/net9.0/Resources/Images/ChangedRegression/`; a passing test removes its image from there. Then run `git status` and check that every changed image belongs to your change.

Alternatively, copy a single image manually:
```powershell
Copy-Item "Tests\Mapsui.Rendering.Skia.Tests\bin\Debug\net9.0\Resources\Images\GeneratedRegression\MySample.Regression.png" `
          "Tests\Mapsui.Rendering.Skia.Tests\Resources\Images\OriginalRegression\MySample.Regression.png" -Force
```

---

## Keeping reference-image rewrites rare

Every new version of a reference image stays in the Git history forever and makes every clone bigger. Reference images are the largest part of the history of `main`, at about 330 MB. So:

1. **A green test means hands off.** Never replace the reference image of a passing test, even when the new image differs slightly: the comparison tolerance (99.5% of the pixels within one colour step) exists to absorb those differences.
2. **A failure is not a reason to update.** First decide whether the difference is intended. If it is not, fix the code or the test, not the image.
3. **Update once, at the end of a pull request.** Not after each iteration: intermediate versions stay in history after a normal merge.
4. **Name the changed images in the pull request description**, with the reason for each. A reviewer reverts any image that is unexplained.
5. **No update for platform or machine differences.** An image that differs only on another operating system or machine shows a determinism problem; fix that instead.

Make a sample's image stable before it gets a reference image:

- **No live data.** A test that fetches from a live server changes whenever the server's data or style changes. Serve it from the recordings in `Tests/Mapsui.Rendering.Skia.Tests/Resources/HttpRecordings/`.
- **No time, measurements or randomness in the picture.** Give random generators a fixed seed and keep clocks, timing figures and performance widgets out of the image.
- **Embedded fonts rather than system fonts** where text matters, because system fonts differ between machines.
- **Keep the image no bigger than the test needs.** Large photographic or raster-heavy images cost several MB per version.
- **Bundle dependency upgrades that shift many images** (SkiaSharp, for example) into one pull request with one image update.

---

## Standard vs. experimental renderer

The test suite can run with **either** renderer. The active renderer is determined by config files at the **repository root**, searched in priority order:

1. `config.local.json` at the repository root (git-ignored, per-machine override)
2. `config.json` at the repository root (committed — default `experimentalRenderer: false`)

**CI always runs with the standard renderer** (`experimentalRenderer: false`). Do not assume CI uses the experimental renderer.

To run locally with the experimental renderer, create `config.local.json` at the **repository root**:
```json
{ "experimentalRenderer": true }
```
This file is git-ignored.

---

## Samples that require the experimental renderer

The standard renderer does **not** support `Font.FontSource`, RichTextKit BiDi, or emoji rendering. Samples that require any of these must be added to `ExperimentalOnlySamples` in `MapRegressionTests.cs`:

```csharp
public static ISampleBase[] ExperimentalOnlySamples =>
[
    new CalloutWrapAroundSample(),   // FontSource + Chinese text
    new CustomFontWidgetSample(),    // FontSource for Arabic and Chinese widgets
    new RightToLeftSample(),         // FontSource for Arabic
    new EmojiSample(),               // RTK emoji/font-fallback
];
```

When `IsExperimentalRenderer = false` (CI), these samples are excluded from the test run. When `IsExperimentalRenderer = true`, they are included and their reference images must have been generated with the experimental renderer.

**If you add a sample that uses `FontSource`, RTK, or emoji — always add it to `ExperimentalOnlySamples`.**

---

## FontSource — common pitfalls

`FontSource` allows embedding custom fonts. Several things can silently fail:

### TTF vs OTF
`SKTypeface.FromStream` only works with **TTF** (`0x00 0x01 0x00 0x00` magic bytes). OTF/CFF files (magic `OTTO` = `0x4F 0x54 0x54 0x4F`) return `null` silently. Variable fonts in TTF format work fine.

Always verify font format before embedding:
```powershell
$bytes = [System.IO.File]::ReadAllBytes("MyFont.ttf")
"Magic: 0x{0:X2} 0x{1:X2} 0x{2:X2} 0x{3:X2}" -f $bytes[0], $bytes[1], $bytes[2], $bytes[3]
# Must be: 0x00 0x01 0x00 0x00 (TTF) or 0x74 0x72 0x75 0x65 (truetype)
# NOT:     0x4F 0x54 0x54 0x4F (OTF/CFF — won't work with SKTypeface.FromStream)
```

### FetchAllFontDataAsync in tests
Regression tests call `await map.RenderService.FontSourceCache.FetchAllFontDataAsync()` **before** rendering (see `MapRegressionTests.cs`). This populates the font cache synchronously. In production the cache is populated by `DataFetcher` on viewport change — there is no need to call it manually outside tests.

### Renderer must support FontSource
Only `Mapsui.Experimental.Rendering.Skia` honours `Font.FontSource`. The standard renderer (`Mapsui.Rendering.Skia`) ignores it and falls back to `FontFamily` / system font. If glyphs render as boxes with the standard renderer, that is expected — add the sample to `ExperimentalOnlySamples`.

**Why Arabic may appear correct while Chinese shows boxes (standard renderer):** Windows ships with system Arabic fonts (e.g. Segoe UI, Arial Unicode MS) so the standard renderer's `FontFamily` fallback accidentally finds a matching glyph. It does *not* ship with a CJK font by default, so Chinese characters render as boxes. This asymmetry can mask the fact that `FontSource` is being ignored — the Arabic "works" for the wrong reason. If a sample uses `FontSource` for any script, add it to `ExperimentalOnlySamples` regardless of whether individual scripts appear to render correctly on the standard renderer.

### Embedded resource path
The URI must exactly match the fully-qualified assembly resource name:
```
embedded://Mapsui.Samples.Common.Resources.Fonts.NotoSansArabic-Regular.ttf
```
The project `.csproj` must have a matching `<EmbeddedResource>` entry. Mismatch produces null bytes with no error.

---

## Diagnosing a broken rendering test

1. **Check which renderer is active**: read `Tests/Mapsui.Rendering.Skia.Tests/bin/Debug/net9.0/config.local.json` and `config.json`.
2. **Visually compare** the generated image against the reference image — the failure message prints both paths.
3. **Font issues**: if text is boxes, the typeface is null. Check: (a) TTF magic bytes, (b) `FetchAllFontDataAsync` was awaited, (c) `Font.FontSource` URI matches the embedded resource name, (d) renderer is experimental.
4. **Experimental renderer failures**: the experimental renderer must produce pixel-identical output to the standard renderer for all samples **not** in `ExperimentalOnlySamples`. If a sample fails only with the experimental renderer, that is a bug in the experimental renderer — investigate and fix it. Common causes: a custom style renderer registered only on `Mapsui.Rendering.Skia.MapRenderer` but not on `Mapsui.Experimental.Rendering.Skia.MapRenderer` (fix: add the registration call for both); or a genuine rendering difference in a two-step drawable renderer.

---

## Adding a new sample with a regression test

1. Implement the sample (see `.agents/instructions/repository.md` for auto-registration via source generator).
2. Run `dotnet test Tests/Mapsui.Rendering.Skia.Tests --filter "FullyQualifiedName~MySample"`.
3. Result should be **Inconclusive** (no reference yet).
4. **Visually inspect** the generated image in `GeneratedRegression/`.
5. Copy it to `OriginalRegression/` (manually or via `CopyGeneratedImagesOverOriginalImages.ps1`, which copies only failed and new images). Check first that the image is stable; see *Keeping reference-image rewrites rare*.
6. Re-run — should now be **Passed**.
7. If the sample uses `FontSource` / RTK / emoji, add it to `ExperimentalOnlySamples` in `MapRegressionTests.cs` and generate the reference with the experimental renderer.
