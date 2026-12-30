# Mapsui repository instructions

These instructions guide any coding agent working in this repository.

## Critical: Do not make changes without explicit request
- **Never start editing code, creating files unless the user explicitly asks you to do so.**
- **Git and GitHub actions need the user's explicit permission.** Follow *Git and GitHub actions* in `AGENTS.md`.
- When the user asks a question, discusses architecture, or explores options — respond with analysis, explanations, or plans only.
- Wait for clear instructions like "implement this", "make this change", "create this file", or "update the code" before touching any files.
- If unsure whether the user wants changes made, ask first.

## Project overview
- This repository contains the Mapsui project, a .NET/C# mapping and map-rendering toolkit used across multiple app platforms.
- Typical technologies you will see: C#, .NET, build/test via dotnet CLI, sample apps, and cross-platform UI integrations.

## Tech and build
- Primary language: C# (.NET).
- Build and test the affected projects according to the validation policy in `AGENTS.md`; do not use an unscoped solution build as the default validation command.
- Full-checklist validation includes the supported Android projects and therefore requires the Android SDK and .NET Android workloads.
- When a build or restore fails on SDKs, workloads or platform tools, read [Building Mapsui](../../docs/general/markdown/building-mapsui.md) before trying fixes.
- Check formatting with the same `dotnet format ... --verify-no-changes` commands used by CI.
- Respect solution/project configurations and any Directory.Build.props/targets.

## Style and quality
- Follow the repo's .editorconfig and analyzers where present.
- Prefer readable, consistent naming; small, focused methods; early returns where it improves clarity.
- Keep public APIs stable; avoid breaking changes without prior discussion.
- Add/adjust XML doc comments when modifying public-facing types/members.

## Code style
Mapsui prefers a **compact code style**. The repository uses `.editorconfig` to enforce these conventions:

- **Use `var` everywhere** — even for built-in types (`var count = 5;` not `int count = 5;`)
- **Braces are optional** for single-statement blocks (`if (x) DoIt();` is acceptable)
- **Compact object initializers** — members on same line when practical
- **Prefer expression-bodied members** (`=>` syntax) for methods, properties, constructors
- **Private fields**: `_camelCase` prefix (also for consts and statics, no `s_` prefix for statics)
- **File-scoped namespaces**: `namespace Mapsui.Rendering;`

Run `dotnet format` to apply these rules automatically.

## Wording: UI framework and OS
- **UI framework** is one of the ten that Mapsui has a package for: MAUI, Avalonia, WPF, WinUI, Uno, Blazor, Eto, WinForms, .NET for Android and .NET for iOS.
- **OS** (operating system) is where the app runs: Windows, Android, iOS, macOS, Linux or the browser.
- Do not use a bare "platform" for either: it has meant both, and it is part of the name Uno Platform. This holds for docs, comments, labels, issue forms and new identifiers. Existing public identifiers are not renamed for it.
- "Cross-platform", product names, and the SDKs and workloads needed to build are not affected.

## Comments
- **Explain why, not what** — comments should capture the reasoning behind code, not describe what the code does (which is visible from reading it).
- Focus on historical context, edge cases, performance considerations, or workarounds that aren't obvious from the code itself.
- Good: `// Use relative coordinates to avoid float precision loss with large EPSG:3857 values`
- Bad: `// Create path from polygon`

## Contributions agents should optimize for
- Clear, small changes with strong rationale.
- Tests when fixing bugs or adding non-trivial behavior.
- Meaningful comments that explain *why* (see Comments section above).
- Performance awareness in hot paths; avoid allocations and unnecessary LINQ in tight loops. For anything that renders, read [Performance](../../docs/general/markdown/performance.md) first: it says what must be measured and reported.

## What to avoid
- Introducing dependencies without discussion.
- Leaking secrets, API keys, or credentials.
- Generating code that compiles but lacks tests for critical changes.
- Breaking cross-platform behavior or build configurations.

## Input that depends on the device
- The right behaviour for a mouse wheel, touchpad, touch screen or pen differs per device and operating system, and most of these devices are not available to test on. Before designing such behaviour, read how MapLibre GL JS and OpenLayers handle it in their source, and take their rules and numbers instead of inventing thresholds. Record each rule and number with its source, in the code and in a decision record. The wheel zoom in Blazor is the example: `MouseWheelDeviceDetector` and `docs/decisions/0008-guess-the-wheel-device.md`.
- To check zooming in the browser, use the Blazor sample (`Samples/Mapsui.Samples.Blazor`). Its page shows the resolution of the map in the element with id `resolution` and has a checkbox to switch between regular and continuous wheel zoom.

## Testing guidance
- Prefer unit tests near the affected assemblies.
- Use existing test patterns and helpers found in the repo.
- Ensure tests are deterministic and fast; no live network or external service calls unless explicitly mocked.
- Test projects run IDisposableAnalyzers with errors. `Map`, layers and most Mapsui objects are `IDisposable`, so declare them with `using var` in tests; an `IDisposable` returned by a cache needs a `#pragma warning disable IDISP004` with a reason.

### Rendering regression tests — important validation step
Any change that affects rendering (styles, renderers, callouts, widgets, etc.) **must** be validated against the rendering regression tests in `Tests/Mapsui.Rendering.Skia.Tests`. These tests render every sample and compare the output pixel-by-pixel against a stored reference image.

**Run a single sample's regression test** (fastest way to validate a targeted change):
```ps
dotnet test Tests/Mapsui.Rendering.Skia.Tests --filter "FullyQualifiedName~CalloutSample"
```
Replace `CalloutSample` with the class name of the affected sample.

**Run all regression tests:**
```ps
dotnet test Tests/Mapsui.Rendering.Skia.Tests --filter "TestSampleAsync"
```

**Interpret results:**
- `Passed` — output matches the reference image.
- `Inconclusive` — no reference image exists yet; the test generated one in `GeneratedRegression/`.
- `Failed` — pixel difference exceeded the threshold. Compare:
  - Generated: `Tests/Mapsui.Rendering.Skia.Tests/bin/Debug/net9.0/Resources/Images/GeneratedRegression/`
  - Reference: `Tests/Mapsui.Rendering.Skia.Tests/bin/Debug/net9.0/Resources/Images/OriginalRegression/`

**Update reference images** after intentional rendering changes:
```ps
.\Scripts\CopyGeneratedImagesOverOriginalImages.ps1
```
The script copies only the images whose test failed or had no reference image. Never replace the reference image of a passing test: every image version stays in Git history forever. See the rules in `.agents/skills/regression-tests/SKILL.md` under *Keeping reference-image rewrites rare*.

### Sample registration — automatic via source generator
Samples **do not need to be manually registered**. The `Mapsui.Sample.SourceGenerator` (in `SourceGenerators/`) scans all classes that implement `ISample`, `ISampleBase`, `ISampleTest`, or `IMapViewSample` at build time and generates a `Samples.Register()` method in the assembly. Adding a new sample class that implements one of these interfaces is sufficient — no call to `AllSamples.Register()` is needed. The regression tests in `Mapsui.Rendering.Skia.Tests` pick up samples through the same mechanism.

### Hiding a sample from users
A sample that does not work is hidden, not deleted: give it a `HiddenReason` (a member of `ISampleBase` that is null by default). The text is the reason and also the switch. For one platform only, make it conditional, for example `OperatingSystem.IsBrowser() ? "reason" : null`. The sample apps list `AllSamples.GetVisibleSamples()`; tests use `AllSamples.GetSamples()`, which returns every sample, so hiding never removes a test. To run a hidden sample locally, set `"showHiddenSamples": true` in `config.local.json` at the repository root.

### Experimental renderer and text layout
The experimental renderer (`Mapsui.Experimental.Rendering.Skia`) wraps RichTextKit (RTK) inside `SkiaTextLayoutHelper`. RTK remains a required dependency — it provides UAX#14 line breaking, BiDi, and font fallback. When measuring line height, always use `font.Spacing` (ascent + descent + leading) rather than tight glyph bounds. See `.agents/instructions/richtextkit.instructions.md` for full RTK guidance, or load the `.agents/skills/richtextkit/SKILL.md` skill for on-demand reference.

## After making changes — checklist

Before making code changes, use the validation assessment in `AGENTS.md`. Load the checklist skill (`.agents/skills/checklist/SKILL.md`) only for partial or full checklist validation.

## Available skills

| Skill | When to load |
|---|---|
| `.agents/skills/checklist/SKILL.md` | When `AGENTS.md` selects partial or full checklist validation |
| `.agents/skills/create-pull-request/SKILL.md` | When opening a pull request — covers title prefix conventions, PR type label selection, and the correct tool to use |
| `.agents/skills/regression-tests/SKILL.md` | When working with rendering regression tests: running, updating references, diagnosing failures, or adding experimental-renderer samples |
| `.agents/skills/create-release/SKILL.md` | When the maintainer asks to make, prepare or publish a release |
| `.agents/skills/richtextkit/SKILL.md` | When implementing text rendering features involving word wrap, BiDi/RTL, emoji, font fallback, or multi-style text blocks |
| `.agents/skills/status/SKILL.md` | When the maintainer asks for the project status: recent and in-progress work, what is unreleased and what release it calls for, CI health on main |

## Documentation
- Update README or docs when behavior changes or new features are added.
- Keep commit messages and PR descriptions concise and informative (what/why/impact).
- Plans, analyses, designs and other working documents live in [plans/](../../plans/) (`todo/` and `done/`, see its README for the front matter and lifecycle). Decisions live in [docs/decisions/](../../docs/decisions/) as numbered records. Product and architecture documentation lives in `docs/general/markdown/`. A document an agent produces that is not source code or user-facing documentation goes into `plans/todo/`, never into the project root or another location. When a plan finishes, its decisions move to `docs/decisions/` or the architecture principles before the plan moves to `plans/done/`.

### Finding the right documentation file

Every Markdown file under `docs/general/markdown/` has a YAML front matter block at the top with a `title` and a `description` field. To discover what is available and where, read the front matter of all files in that folder. The `description` field is a one-sentence summary of the page's content — use it to decide which file to read in full or to link to.

Example front matter:
```yaml
---
title: Code Quality Standards
description: Generic coding principles for any repository covering architecture, code style, comments, naming conventions, and the quality bar.
---
```

When adding a new documentation file, always include this front matter block with a concise `description`.

## Pull requests
- Keep PRs small and focused; link to any related issues.
- Include before/after context when changing behavior or performance.
- Ensure CI passes; run the builds and tests selected by the validation policy before pushing.

## Security and licensing
- Do not commit secrets.
- Adhere to repository licensing; ensure any copied code is compatible and attributed when needed.

## Contributor guidelines summary

The contributor guidelines are split into three focused documents:

- [Code Quality Standards](../../docs/general/markdown/code-quality-standards.md) — generic coding principles (architecture, style, comments, quality bar)
- [Mapsui Architecture Principles](../../docs/general/markdown/mapsui-architecture-principles.md) — Mapsui-specific decisions (lon/lat, rendering loop, coordinate systems, RenderService)
- [Open Source Contributor Guidelines](../../docs/general/markdown/open-source-contributor-guidelines.md) — PR workflow, issue-first policy, PR titles

### Move problematic code toward the root
In the Mapsui hierarchy (`DataSource → Fetcher → Layer → Map → MapControl`), keep the core clean. Push `IDisposable`, `async/await`, nullable fields, and exception-throwing code toward the root (surface projects / `MapControl`), not into the core. The core should be simple, predictable, and free of these concerns.

### Disposability
- Do not make classes `IDisposable` just to hold a Skia resource (`SKSurface`, `SKPaint`, `SKPath`, etc.).
- Renderer-owned resources whose lifetime is tied to the map should be stored in `RenderService` (already `IDisposable`, owned by `Map`). Use `RenderService.GetPersistentRenderSurface(Func<object?, object> ensure)` as the pattern.
- `RenderService.Dispose()` handles cleanup — the renderer itself stays free of `IDisposable`.

### No rendering in the draw/paint loop
Separate *rendering* (creating platform resources, e.g. `SKPath path = ToSKPath(...)`) from *drawing* (using them on the canvas, e.g. `canvas.DrawPath(...)`). Resources should be prepared before the paint loop, not inside it.

### Threading: the render pipeline owns mutable layer state
A layer's public members may be called from any thread, so they never touch styles, features or animations directly. They publish an immutable state record through `StateHandover<T>` and request a redraw; `UpdateAnimations()` applies the latest record on the render pipeline. `MyLocationLayer` is the worked example. Do not add locks around render state. See the threading section in [Mapsui Architecture Principles](../../docs/general/markdown/mapsui-architecture-principles.md). `Mapsui.UI.MapView` is legacy and is out of scope for this rule.

### lon/lat ordering
Always use **lon, lat** order (consistent with x, y). Example: `SphericalMercator.FromLonLat(lon, lat)`. Prefer named properties (`Longitude`, `Latitude`) when ordering would be ambiguous.

### Extension methods
- Always in an `Extensions` folder, in a class named `{TypeItExtends}Extensions` (drop the `I` for interfaces: `ILayer` → `LayerExtensions`).
- Namespace follows the folder, not the type being extended.
- Collection extensions for a type live in the same class as the individual-type extensions.
