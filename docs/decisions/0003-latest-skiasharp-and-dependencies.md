---
title: "0003: Latest SkiaSharp and related dependencies"
status: accepted
---

# 0003: Latest SkiaSharp and related dependencies

Status: accepted for Mapsui 5.4. Supersedes [0002](0002-skiasharp-4-minimum-version.md) on the version choice; its other points (SkiaSharp 4, `SKPathBuilder`, Avalonia 11 and MAUI 8 removed) stand. Its rule that projects do not override versions keeps one exception, the samples that include VecTiles.NET (see below).

## Context

Decision 0002 put Mapsui on the lowest SkiaSharp 4 that every platform accepts (4.151.1, the version `Uno.Sdk` 7.0.5 pins), and kept RichTextKit on 0.4.167 because every newer release needs a higher SkiaSharp. That floor turned out to block libraries built on the current SkiaSharp. VecTiles.NET 0.6 (Charlenni's vector tile stack, with a Mapsui layer) requires SkiaSharp 4.159.0 and RichTextKit 0.7, so it could not be used next to Mapsui, not even in Mapsui's samples.

The reason for the low floor was Uno: the Uno.Sdk pins SkiaSharp and HarfBuzzSharp itself, and a higher version in a dependency makes restore fail. But the Uno.Sdk lets a project override those pins with the `SkiaSharpVersion`, `HarfBuzzSharpVersion` and `SvgSkiaVersion` properties. Even the newest stable Uno.Sdk (7.0.22) pins SkiaSharp 4.156.0, so libraries on the latest SkiaSharp need that override anyway.

## Decision

- Take the **latest** stable versions of HarfBuzzSharp, Svg.Skia (5.2.5), RichTextKit (0.7.178) and Avalonia (12.2.1) when preparing a release, rather than the lowest that would work, unless the latest has a known regression. Do not chase every patch in between.
- SkiaSharp is that exception now: 4.159.0 makes the MAUI `SKGLView` constructor throw (a compiled binding added in mono/SkiaSharp#5320), which breaks Mapsui's MAUI GPU backend. Mapsui takes 4.158.1 (with HarfBuzzSharp 15.0.0.1), the release that Uno.Sdk 7.1 also pins, and moves on once a fixed release exists.
- The `net10.0` build of the samples, which contains the VecTiles.NET sample, and the Uno sample raise SkiaSharp to 4.159.0 themselves, the way an app that uses VecTiles.NET would.
- Keep the `Uno.Sdk` 7.0.5 minimum. Uno apps override the Uno.Sdk pins with the three properties above; the upgrade guide gives the lines.
- Both renderers reference `SkiaSharp.HarfBuzz`, `HarfBuzzSharp` and its Linux native assets directly, so the packages carry the HarfBuzzSharp of our SkiaSharp release. Without that, apps resolve the older HarfBuzzSharp that Svg.Skia and RichTextKit declare; the repository hides this because its transitive pinning lifts the graph.
- Define those three properties in `Directory.Packages.props` and use them for the central package versions, so the repository's own Uno projects follow the same versions without per-project overrides.
- Give builds outside the release workflows a default version (`6.0.0-dev`, in `Directory.Build.props`) instead of the SDK default 1.0.0. Packages built against a released Mapsui, such as VecTiles.Mapsui, ask for that version or higher and fail to load next to a 1.0.0.0 assembly.

## Consequences

- Every Uno app must set `SkiaSharpVersion` and `HarfBuzzSharpVersion` until its Uno.Sdk catches up. Apps that reference SkiaSharp or HarfBuzzSharp directly must raise them to Mapsui's versions.
- RichTextKit 0.7 changes the text layout library of both renderers; the rendering regression tests are the check for each update.
- The default `6.0.0-dev` version must be raised when 6.0 is released.
