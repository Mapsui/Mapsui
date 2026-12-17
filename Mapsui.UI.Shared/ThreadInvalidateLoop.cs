#pragma warning disable IDE0005 // Using directive is unnecessary. Some of the projects that include this file have implicit usings.
using Mapsui.Logging;
using System;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Threading;
#pragma warning restore IDE0005 // Using directive is unnecessary.

namespace Mapsui.Rendering;

/// <summary>The loop on a thread of its own, so that work on the thread pool cannot hold up the frames.</summary>
/// <remarks>
/// A running thread keeps everything it references alive, and many apps never dispose their MapControl. So this class
/// must not reference the RenderController or the MapControl. It holds the action that leads to them weakly. When they
/// are collected, the finalizer of the RenderController calls <see cref="Stop"/>, which ends the thread.
/// </remarks>
[UnsupportedOSPlatform("browser")]
internal sealed class ThreadInvalidateLoop : InvalidateLoop
{
    private readonly WeakReference<Action> _invalidateCanvas;
    private readonly object _lock = new(); // Guards the fields below. The loop is the only one that waits for it.
    private bool _isDrawingDone = true;
    private bool _isFrameRequested = true;
    private bool _isStopped;

    /// <param name="invalidateCanvas">Held weakly, so the caller has to keep this action alive.</param>
    public ThreadInvalidateLoop(Action invalidateCanvas)
    {
        _invalidateCanvas = new WeakReference<Action>(invalidateCanvas);
        // UnsafeStart does not capture the execution context, which could keep objects of the app alive.
        new Thread(Run) { IsBackground = true, Name = "Mapsui invalidate loop" }.UnsafeStart();
    }

    public override void RequestFrame() => Signal(ref _isFrameRequested);

    public override void CancelRequest()
    {
        lock (_lock)
            _isFrameRequested = false;
    }

    public override void DrawDone() => Signal(ref _isDrawingDone);

    public override void Stop() => Signal(ref _isStopped);

    private void Run()
    {
        while (WaitFor(ref _isDrawingDone))
        {
            SleepBetweenDraws();
            if (!WaitFor(ref _isFrameRequested) || !TryInvalidate())
                return;
        }
    }

    private void Signal(ref bool signal)
    {
        lock (_lock)
        {
            signal = true;
            Monitor.Pulse(_lock);
        }
    }

    /// <summary>Waits for the signal and resets it. Returns false when the loop has to end.</summary>
    private bool WaitFor(ref bool signal)
    {
        lock (_lock)
        {
            while (!signal && !_isStopped)
                Monitor.Wait(_lock);
            signal = false;
            return !_isStopped;
        }
    }

    // Not inlined, so that the strong reference to the action is gone while the loop waits.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private bool TryInvalidate()
    {
        if (!_invalidateCanvas.TryGetTarget(out var invalidateCanvas))
            return false;

        try
        {
            invalidateCanvas();
        }
        catch (Exception e)
        {
            // An exception that leaves the thread would end the app. The loop goes on after the next paint.
            Logger.Log(LogLevel.Error, $"Exception while invalidating the canvas: {e.Message}", e);
        }
        return true;
    }
}
