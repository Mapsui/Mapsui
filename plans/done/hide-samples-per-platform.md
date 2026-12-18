---
title: Hide samples from users, optionally per platform
status: done
date: 2026-12-18
---

# Hide samples from users, optionally per platform

## Goal

Keep samples that do not work out of the sample apps, without deleting them and without removing them from the rendering tests. Some samples are broken everywhere (a server is down), some only on one platform.

## What exists today

### How the apps build their list

- Every app calls `AllSamples.GetSamples()` (`Samples/Mapsui.Samples.Common/AllSamples.cs`), which returns everything the source generator registered, ordered by name.
- There are 22 call sites in 12 files, across ten apps: Avalonia12, Blazor (`Index` and `Page1`), Droid, Eto, Maui, Maui.MapView (`MainPage` and `MainPageLarge`), UnoPlatform, WinUI, WindowsForms, Wpf.
- No app filters. The only `Where` clauses select the chosen category. The "Tests" category (23 samples) is shown to users like any other.
- Maui.MapView also registers a second sample assembly (`Mapsui.Samples.MapView`, the `IMapViewSample` classes). Those go through the same `AllSamples` list.

### Existing ways a sample is left out or degraded

- **Compile time:** `VecTilesSample` is wrapped in `#if NET10_0_OR_GREATER`, because its package is only referenced in the net10.0 build. It does not exist in the net8.0 and net9.0 builds at all.
- **Run time, inside the sample:** the same `VecTilesSample` checks `OperatingSystem.IsBrowser()` and returns a map with a "not supported" message. The sample stays in the list. This is the only platform check in `Mapsui.Samples.Common`.

### How the tests see samples

- `MapRegressionTests` and `MapLiveTests` (`Tests/Mapsui.Rendering.Skia.Tests`) call the same `AllSamples.GetSamples()` and subtract their own exclusion lists.
- The regression tests read network responses from a sqlite cache, so a sample whose server is down still passes there. Hiding and test exclusion are therefore different things: a sample can be hidden from users and still be a valid regression test.

### An app is not a platform

Uno, Avalonia, MAUI and Blazor each run on several operating systems from one app project. "The app passes its name" cannot express "Uno on WebAssembly". There are two separate axes:

- **Operating system or runtime** (browser, Android, iOS, Windows, macOS, Linux). Shared code can already ask this itself: `OperatingSystem.IsBrowser()`, `IsAndroid()`, and so on. The .NET base library maintains that list, not Mapsui.
- **UI framework** (Avalonia, MAUI, Uno, WPF, ...). Only the app knows this.

## Samples known not to work

From the exclusion comments in `MapRegressionTests.cs` and a check on 2026-12-18:

| Sample | State | Source |
|---|---|---|
| `WfsPointsSample` | Server `vogis.cnv.at` times out | Checked today (15 s timeout) |
| `Wfs2_0Sample` | Same server | Checked today |
| `CustomSvgColorSample` | "Is currently not functioning and should be fixed with a redesign" | Test exclusion comment |
| `ImageCalloutSample` | "Is currently not functioning and should be fixed with a rewrite of the sample" | Test exclusion comment |
| `WmsBasilicataSample` | "Times out" | Test exclusion comment |
| `ArcGISDynamicServiceSample` | "Not reliable and had no priority to fix" | Test exclusion comment |
| `VecTilesSample` on the browser | Shows a "not supported" message instead of a map | Code in the sample |

Not candidates, although the tests exclude them: the animation samples (`AnimatedPointsSample`, `MutatingTriangleSample`, `ManyMutatingLayersSample`), `RasterizingTileLayerWithDynamicPointsSample` and `ArcGISImageServiceSample` work for users but cannot be compared as images. `WfsGeometryFilterSample` and `RasterizingTileLayerWithThousandsOfPolygonsSample` crash on the build server only; whether they work for users is not known.

The four comment-only rows were not re-tested for this proposal.

## Designs compared

### Design 1: a `HiddenReason` property on the sample (recommended)

`ISampleBase` gets one member with a default implementation, so no existing sample changes:

```csharp
public interface ISampleBase
{
    string Name { get; }
    string Category { get; }
    /// <summary>Null when the sample is shown. Otherwise the reason it is hidden from users.</summary>
    string? HiddenReason => null;
}
```

A sample that is broken everywhere:

```csharp
public string? HiddenReason => "The WFS server vogis.cnv.at is down (2026-12).";
```

A sample that is broken on one platform:

```csharp
public string? HiddenReason => OperatingSystem.IsBrowser()
    ? "VecTiles.NET is not tested on the single-threaded browser runtime."
    : null;
```

`AllSamples` gets a second method; the existing one keeps its meaning:

```csharp
public static IEnumerable<ISampleBase> GetSamples()        // everything, unchanged, used by tests
public static IEnumerable<ISampleBase> GetVisibleSamples() // what an app shows
```

- **For:** the reason lives next to the code that is broken. The condition is ordinary C#, so it is compile-checked and can express anything (OS, runtime, target framework). Shared code contains no list of platforms. A reason is mandatory, because the reason is the switch.
- **Against:** the condition is only known at run time, so nothing can list "hidden on browser" without running on the browser. Hidden samples are scattered; finding them all is a text search for `HiddenReason`.

### Design 2: an attribute with platform names

```csharp
[HideSample("The WFS server is down.")]
[HideSample("Untested on the browser.", On = "Browser")]
```

Each app passes its platform name to `AllSamples.GetVisibleSamples("Browser")`.

- **For:** declarative; a tool or the source generator can read it without running anything.
- **Against:** an attribute cannot hold a condition, so it needs a vocabulary of platform names. As strings, a typo silently hides nothing. As an enum, it is the flags-enum design below. And one name per app cannot say "Uno on WebAssembly", so the name would have to become a combination.

### Design 3: a flags enum of platforms in shared code

```csharp
[Flags] public enum SamplePlatform { Avalonia = 1, Blazor = 2, Maui = 4, ... }
public SamplePlatform HiddenOn => SamplePlatform.Blazor;
```

- **For:** typo-proof and easy to list.
- **Against:** `Mapsui.Samples.Common` names every app and must change whenever an app is added, removed or renamed (Avalonia12 was just such a rename). It mixes the two axes: "Blazor" is a UI framework, but the usual cause is the browser runtime, which Uno and Avalonia also run on. It carries no reason unless a second member is added.

### Design 4, considered and dropped: one central list

A `HiddenSamples.cs` that maps sample types to reasons, like the test exclusion lists. It gives one place to read, but it sits away from the sample and goes stale the same way the test exclusion comments have.

## Recommendation

**Design 1, the `HiddenReason` property, with platform conditions written against `OperatingSystem`.**

- Every platform-specific case known today is an operating system or runtime case, and shared code can answer that without help from the app.
- No list of platforms has to be maintained in Mapsui.
- It replaces the existing "not supported" map in `VecTilesSample` with the same check one level up.

### If a sample ever fails on one UI framework only

Not needed for any known case, so it is not in the first pull request. When it comes up, the app says who it is and the sample checks that in the same property.

One static property in `Mapsui.Samples.Common`:

```csharp
public static class SampleHost
{
    public const string Uno = "Uno"; // A constant is added only when a sample needs it.

    /// <summary>Set by the sample app at startup. Null when the app did not say.</summary>
    public static string? UIFramework { get; set; }
}
```

One line in the app, next to `Common.Samples.Register()`:

```csharp
SampleHost.UIFramework = SampleHost.Uno;
```

The sample, combined with the operating system where needed:

```csharp
public string? HiddenReason => SampleHost.UIFramework == SampleHost.Uno && OperatingSystem.IsBrowser()
    ? "Fails on Uno WebAssembly: no threads."
    : null;
```

An app that sets nothing leaves `UIFramework` null, so no framework check matches and the sample is shown. A new app needs no change in shared code.

### Tests keep seeing every sample

- `GetSamples()` keeps returning everything, so `MapRegressionTests` and `MapLiveTests` need no change and cannot lose a sample by accident.
- The failure direction is safe: an app that forgets to switch to `GetVisibleSamples()` shows a broken sample, which is today's behaviour. Nothing can silently drop a test.
- Optional extra: an explicit test that prints every sample with a `HiddenReason`, as the one place to review what is hidden.

### Seeing hidden samples while fixing them

A hidden sample must still be runnable by whoever repairs it. `SampleConfiguration` already reads `config.json` and the git-ignored `config.local.json` at the repository root for `experimentalRenderer`. Add `showHiddenSamples` there; when true, `GetVisibleSamples()` returns everything. On a deployed app or a device the file is not found, so hidden stays hidden.

### Deep links

The Blazor and Uno apps select a sample from the URL hash (`#/WFS/WfsPoints`). Both already fall back to the first category or sample when the name is not in the list, so a link to a hidden sample opens the default sample. A category whose samples are all hidden disappears from the category list, because the list is derived from the samples.

## Scope of the first pull request

The maintainer agreed to the `HiddenReason` design on 2026-12-18. One pull request, no stages:

- The `HiddenReason` property, `GetVisibleSamples()`, the `showHiddenSamples` setting, and all apps switched over.
- Hidden: `WfsPointsSample` and `Wfs2_0Sample` (server down), and `VecTilesSample` on the browser.
- Not included unless the maintainer says otherwise: the four samples known only from test exclusion comments, the "Tests" category, and `SampleHost.UIFramework`.

## Is it breaking?

No.

- `Mapsui.Samples.Common` is not a published package: `Directory.Build.props` sets `IsPackable` to `false` by default and the samples project does not override it.
- The new interface member has a default implementation, so existing samples, including ones people copied into their own projects, compile unchanged.
- `GetSamples()` keeps its behaviour.

The visible change for users: hidden samples leave the apps and the samples website.

## Files that would change

**Shared**

- `Samples/Mapsui.Samples.Common/ISampleBase.cs`: add `HiddenReason`.
- `Samples/Mapsui.Samples.Common/AllSamples.cs`: add `GetVisibleSamples()`.
- `Samples/Mapsui.Samples.Common/SampleConfiguration.cs`: read `showHiddenSamples`.
- `config.json`: add `"showHiddenSamples": false`.

**Apps, replacing `GetSamples()` with `GetVisibleSamples()`**

- `Samples/Avalonia12/Mapsui.Samples.Avalonia12/Views/MainView.axaml.cs`
- `Samples/Mapsui.Samples.Blazor/Pages/Index.razor.cs` and `Page1.razor.cs`
- `Samples/Mapsui.Samples.Droid/MainActivity.cs`
- `Samples/Mapsui.Samples.Eto/MainForm.cs`
- `Samples/Mapsui.Samples.Maui/ViewModel/MainViewModel.cs`
- `Samples/Mapsui.Samples.Maui.MapView/MainPage.xaml.cs` and `MainPageLarge.xaml.cs`
- `Samples/Mapsui.Samples.UnoPlatform/MainPage.xaml.cs`
- `Samples/Mapsui.Samples.WinUI/Mapsui.Samples.WinUI/MainWindow.xaml.cs`
- `Samples/Mapsui.Samples.WindowsForms/SampleWindow.cs`
- `Samples/Mapsui.Samples.Wpf/Window1.xaml.cs`

**Samples that get a `HiddenReason`** (depends on the answers below)

- `Samples/Mapsui.Samples.Common/Maps/WFS/WfsPointsSample.cs` and `Wfs2_0Sample.cs`
- `Samples/Mapsui.Samples.Common/Maps/Tiles/VecTilesSample.cs` (browser only; the "not supported" map can then go)

**Not changed**

- `Tests/Mapsui.Rendering.Skia.Tests/MapRegressionTests.cs` and `MapLiveTests.cs`.
- The source generator.

**Documentation**

- A short note in `.agents/instructions/repository.md` under sample registration: how to hide a sample and that tests still run it.

## Validation when implemented

Partial checklist: build every sample app touched (including Android), and run the regression tests to confirm the number of test cases is unchanged.

## Questions for the maintainer

1. **Which samples to hide in the first pull request.** The two WFS samples on `vogis.cnv.at` are certain. Four more are only known from test exclusion comments (`CustomSvgColorSample`, `ImageCalloutSample`, `WmsBasilicataSample`, `ArcGISDynamicServiceSample`). Hide those too, or only after someone has run them?
2. **Which samples fail on one platform only.** The only one found in code is `VecTilesSample` on the browser. If you know of a sample that fails on one UI framework rather than one operating system, the extra `SampleHost.UIFramework` string is needed now instead of later.
3. **The "Tests" category.** It holds 23 samples that exist for the regression tests and is shown to users in every app. The same mechanism could hide the whole category. Hide it, or keep it visible?
4. **Hide, or show as unavailable.** This proposal removes a hidden sample from the list. The alternative is to keep it listed and show its reason on the map, as `VecTilesSample` does on the browser today. Removing is simpler and is what was asked; the reason is then only visible in the source.
