---
title: "0005: No formal verification with Lean, for now"
status: accepted
---

# 0005: No formal verification with Lean, for now

Status: accepted, December 2026. The experiment is kept in the closed pull request [#3495](https://github.com/Mapsui/Mapsui/pull/3495).

## Context

Svg.Skia 6.0.0, a Mapsui dependency, added Lean 4 proofs for its whole codebase: a Lean model of every C# method with branches, a theorem per spec sentence, and tooling that ties the models to the C# source. The proofs surfaced about 40 spec bugs, which that release fixed.

To see whether this suits Mapsui, we modelled `ViewportLimiterKeepWithinExtent` in Lean with Mathlib and proved, for a viewport that is not rotated:

- after `Limit`, the visible extent lies inside the pan bounds;
- the resolution stays within the zoom bounds, provided the minimum resolution can still show the whole pan bounds;
- without that proviso the minimum is broken: a 100 × 100 px viewport with 10 × 10 pan bounds and zoom bounds [1, 2] ends at resolution 0.1;
- limiting a limited viewport changes nothing, also when the zoom bounds conflict with the pan bounds.

The model and proofs took one session with an AI assistant and about 200 lines of Lean.

## Decision

Mapsui does not keep Lean proofs in the repository. The trial stays in the closed pull request, outside `main`.

- **They go stale silently.** Nothing checks that the Lean model still matches the C#. After a change to the code the proofs keep passing against the old model.
- **The tooling is heavy.** Lean and Mathlib take about 7 GB, which no contributor or CI job has today.
- **Nobody would maintain them.** Each change to a proven class would need someone who writes Lean.

What the proofs showed goes into ordinary C# tests instead, which do run against the code.

## Consequences

- The pan bounds win over the zoom bounds in `ViewportLimiterKeepWithinExtent`: when the pan bounds are smaller than the viewport at the minimum resolution, it zooms in further than the minimum. This depends on the viewport size, so it can start when a window is enlarged. The C# logs it as an error, at every limit call.
- Reconsider when tooling ties Lean models to C# source automatically, such as the LeanTesting tool Svg.Skia uses, or when a part of Mapsui needs guarantees that tests cannot give.
- To repeat the trial, start from the branch of #3495; its `formal/README.md` has the setup.
