# Frame-driven rendering

**Status:** idea / exploration. Nothing here is decided.
**Scope:** how Mapsui decides *when* to draw a frame. Not how a frame is drawn;
for that see [rendering-performance.md](rendering-performance.md).

## 1. The bottom line

Panning, zooming and drawing what is available must always come first.
Preparing new data (fetching and decoding tiles, building renderables) never
comes first.

One rule follows from that, and it is easy to check in code:

> Nothing in the render path uses the thread pool. The thread pool is only for
> preparing data.

Today one piece breaks this rule: the loop that asks for the next frame. The
idea in this document is to remove that loop and let the platform's own frame
timing drive the drawing.

## 2. Where we are today

[RenderController.cs](../Mapsui.UI.Shared/RenderController.cs) runs a loop
(`InvalidateLoopAsync`) that:

1. waits until the previous draw is done,
2. sleeps a few milliseconds, so the process is never fully busy drawing,
3. waits until someone has asked for a refresh,
4. asks the platform to redraw the control.

The draw itself, and the animation update inside it, run in the platform's paint
callback on the UI thread.

Why it is built this way: the architecture before it had fixed render moments.
When a draw took longer than one tick, the next tick was skipped, sometimes
several. The current loop replaced that with "wait for the draw to complete,
then continue", so no frame is dropped and the frame rate adapts to slow draws.

What is wrong with it:

- **It runs on the thread pool.** The loop is started with `Task.Run`, and each
  wake-up of its `AsyncAutoResetEvent` is queued to the pool. When an app fills
  the pool with tile work, the loop waits in that queue, no frame is requested,
  and animations stand still and then jump. This is
  [#3447](https://github.com/Mapsui/Mapsui/issues/3447). Raising the pool's
  minimum thread count hides it, but only moves the limit, and Mapsui cannot
  throttle work that the app itself puts on the pool.
- **It blocks a pool thread** with `Thread.Sleep` in every frame.
- **It is hard to reason about.** Two signals, a reset that must not swallow a
  dispose, and a loop that keeps itself alive while animating. It was hard to
  get right and is hard to change safely.

## 3. The idea

Do what browsers, Android, iOS, the desktop UI frameworks and map libraries
such as MapLibre do: have no loop of our own.

1. **Request a frame.** When something changes, mark the control as needing a
   redraw. This can come from any thread. Many requests before the next frame
   give one frame.
2. **The platform calls paint**, on the UI thread, at its next frame moment.
3. **Paint draws what is available.** It advances animations by the clock time
   that has passed, then draws.
4. **Paint requests the next frame** if an animation is still running.

A draw that takes longer than one screen refresh needs no special handling:

- There are no ticks of our own to miss. Paint runs on one thread, so a second
  frame cannot start while the first is drawing. The next frame comes at the
  first frame moment after the slow one finishes.
- Animations follow the clock, not the frame count, so a slow frame gives a
  bigger step, not a slower animation. Mapsui's animations already work this
  way.
- Neither skip logic (the old architecture) nor wait logic (the current one) is
  needed. The single thread provides both.

What would go away: the loop, its two signals, the sleeps and the dependency on
the thread pool. What stays: `RefreshGraphics` as "request a frame", and the
paint callback that advances animations and draws, which exists today.

This only gives smooth interaction together with the second half of the
principle: paint draws only what is already prepared. A long draw still blocks
touch handling, because both run on the UI thread. Keeping frames short is the
subject of [rendering-performance.md](rendering-performance.md).

## 4. Options

1. **Platform-driven frames** (section 3). The simplest model and the fewest
   moving parts. It touches the control of every UI platform, so it fits a major
   version and the wider rendering refactoring.
2. **Keep the loop, give it its own thread.** Suggested in #3447. It follows the
   rule in section 1 with a change inside `RenderController` only. Its cost: a
   running thread keeps the controller, the control and the map in memory, so
   controls that an app never disposes would leak unless the thread holds the
   controller through a weak reference. More machinery in the class that is
   already the hardest to reason about. A possible interim step, not the end
   state.
3. **Do nothing for now.** The stall only shows when an app floods the thread
   pool, and the `ThreadPool.SetMinThreads` workaround exists. Acceptable only
   as a stopgap, because it does not hold on devices with few cores.

## 5. Open questions

1. **Does a redraw requested from inside paint wait for the next frame moment on
   every platform?** Expected for Android, iOS, Avalonia and the browser. To be
   tested for WPF, WinForms, WinUI, Uno, MAUI on Windows and Eto. A platform
   that redraws immediately would need a small throttle, so that touch input
   still gets time.
2. **Is the "never fully busy drawing" sleep still needed** once the platform
   paces the frames, or was it only compensating for our own loop?
3. **Where does "request a frame" live?** In each platform's control, or in a
   small shared piece with one platform call behind it.
4. **How do we test it?** A test that fills the thread pool with blocking work
   and checks that frames keep coming fails on today's code and would guard any
   of the options.
5. **Do we want the interim step (option 2) in a 5.x release**, or go straight to
   option 1 in version 6?
6. **Can the fixed minimum times go?** `_minimumTimeBetweenInvalidates` and
   `_minimumTimeBetweenStartOfDrawCall` cap the frame rate at roughly 60 to 120
   frames per second. With platform pacing, high-refresh screens would get their
   own rate.
