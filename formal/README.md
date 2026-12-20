# Lean proofs (experiment)

A trial of formal verification with [Lean 4](https://lean-lang.org) and
[Mathlib](https://github.com/leanprover-community/mathlib4), on one small part of Mapsui:
`ViewportLimiterKeepWithinExtent` (`Mapsui/Limiting/ViewportLimiterKeepWithinExtent.cs`).

## What is proven

For a viewport that is not rotated and has a positive width and height:

| Theorem | Meaning |
| --- | --- |
| `limit_keeps_within_panBounds` | After `Limit`, the visible extent lies inside the pan bounds. |
| `limit_respects_zoomBounds` | After `Limit`, the resolution lies inside the zoom bounds, provided the minimum resolution can still show the whole pan bounds. |
| `limit_can_go_below_minZoom` | Without that proviso the zoom bounds can be broken: a 100 × 100 px viewport with 10 × 10 pan bounds and zoom bounds [1, 2] ends at resolution 0.1. The C# only logs an error for this. |
| `limit_idempotent` | Limiting an already limited viewport changes nothing, also when the zoom bounds are misconfigured. |

## Files

- `MapsuiLean/ViewportLimiter.lean`: a model of the C# class, method by method.
- `MapsuiLean/ViewportLimiterProofs.lean`: the theorems and their proofs.

## Limits of the model

- It uses exact real numbers, not `double`: rounding and NaN are not covered.
- Rotation is not modelled; the C# does not support it either and only logs a warning.
- Nothing checks that the model still matches the C#. A change to the limiter needs a matching
  change here, by hand.

## Building

1. Install [elan](https://github.com/leanprover/elan), Lean's version manager.
2. In this folder, run `lake exe cache get` to download the prebuilt Mathlib (about 7 GB in
   `.lake`, which git ignores).
3. Run `lake build`. A successful build means every proof checks.
