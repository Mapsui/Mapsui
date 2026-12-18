---
title: Take the render loop off the thread pool
status: done
date: 2026-12-15
issues: 3447
pull-requests: 3460
---

# Take the render loop off the thread pool

## Problem

The loop in [RenderController.cs](../../Mapsui.UI.Shared/RenderController.cs) that asks for the next frame runs on the thread pool. When an app fills the pool with tile work, the loop waits in the pool's queue, no frame is requested, and animations freeze and then jump ([#3447](https://github.com/Mapsui/Mapsui/issues/3447), reported with VecTiles.NET on Avalonia). The app-side workaround is `ThreadPool.SetMinThreads(64, 16)`.

The rule this plan applies: nothing in the render path uses the thread pool; the pool is only for preparing data. The long-term design, with no loop at all, is described in [ideas/frame-driven-rendering.md](../../ideas/frame-driven-rendering.md). This plan is the small interim step for 5.4.

## Approach

Give the loop its own thread, in `RenderController` and the `InvalidateLoop` classes next to it. The public API does not change.

- **Dedicated background thread** on platforms that have threads. The loop keeps its order: wait for the previous draw, sleep the minimum times, wait for a refresh request, invalidate.
- **Blocking signals instead of `AsyncAutoResetEvent`.** The async event resumes its waiter through the thread pool, so it would keep the starvation. A lock with `Monitor.Wait` and `Monitor.Pulse` needs no pool and nothing to dispose.
- **`InvalidateCanvas` posts directly to the UI thread on Avalonia and WinUI/Uno.** It went through `Task.Run` there, so the thread alone would not have fixed the stall on Avalonia, where it was reported.
- **Weak reference to the invalidate action.** A running thread keeps what it references in memory. The thread holds the action that leads to the control weakly, and the finalizer of `RenderController` ends the thread when the control is collected. So no timeout is needed and an idle map causes no wake-ups. Without this, a control that an app never disposes would stay in memory with its map. `Mapsui.UI.Maui` relies on collection of undisposed controls (it has a finalizer).
- **Browser keeps today's loop.** Blazor, Uno browser and Avalonia browser are single-threaded and cannot start a thread. `OperatingSystem.IsBrowser()` selects the existing async loop there. The starvation does not apply to a single-threaded runtime in the same way.

## Release order

The fix is medium risk: every UI platform uses this class, the browser needs a second code path, and it is not tested by hand. So it does not go into the first beta.

1. **5.4.0-beta.1 without the fix.** It carries the dependency upgrade (SkiaSharp 4.158.1 and the others). Keeping the two apart keeps the cause of any regression clear, and VecTiles.NET can start using the beta.
2. **Answer #3447:** diagnosis confirmed, workaround stays for now, fix follows in beta.2, with a request to verify it.
3. **Implement on its own branch, one pull request.**
4. **5.4.0-beta.2 with the fix.** Charlenni verifies with the cold-start zoom from the issue, with the `SetMinThreads` workaround removed.
5. **Decide for 5.4.0 stable.** Confirmed and no other reports: it stays. Otherwise revert the pull request; the real solution is then the version 6 design in the idea document.

## Tests

In `Tests/Mapsui.UI.Maui.Tests/RenderLoopTests.cs`.

1. **Frames keep coming when the pool is full.** Block every pool thread, request refreshes, let the invalidate callback call `Render` on another thread, and count frames in a fixed time. Fails on today's code.
2. **An undisposed controller is collected,** and its thread exits afterwards.
3. **Dispose stops the thread** within a short time, also while it is waiting.
4. **Existing behaviour is kept:** one refresh request gives one frame, and a skipped paint (view not laid out) does not stall the loop.

## Validation

Full checklist, because the class is used by every UI platform: all builds including Android, all tests, and the rendering regression tests. Run the Blazor sample once to confirm the browser path still draws and animates.

## Outcome

Implemented and merged in #3460, ships in 5.4.0-beta.2. The rule that nothing in the render path uses the thread pool is in the architecture principles.

Follow-up after the release, not part of this plan: Charlenni verifies beta.2 on #3447 without the `SetMinThreads` workaround, and the fix stays in 5.4.0 stable unless that check or another report shows a problem.
