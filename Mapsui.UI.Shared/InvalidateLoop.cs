#pragma warning disable IDE0005 // Using directive is unnecessary. Some of the projects that include this file have implicit usings.
using System;
using System.Diagnostics;
using System.Threading;
#pragma warning restore IDE0005 // Using directive is unnecessary.

namespace Mapsui.Rendering;

/// <summary>
/// Decides when the next frame is requested from the platform. It waits until the previous draw is done, so a draw
/// that takes long lowers the frame rate instead of piling up frames. Then it waits for a short time, so the process
/// is never fully busy drawing. Then it waits until a frame is requested and invalidates the canvas.
/// </summary>
/// <remarks>
/// Nothing between the request for a frame and the paint may use the thread pool: an app that fills the pool, for
/// instance with work on tiles, would stop the frames. The browser is the exception, it has only one thread.
/// </remarks>
internal abstract class InvalidateLoop
{
    private const int _minimumTimeBetweenInvalidates = 4; // The minimum time between the end of a draw and the next invalidate in ms.
    private const int _minimumTimeBetweenStartOfDrawCall = 8; // The minimum time between the start of two draws in ms.
    private int _timestampStartDraw = GetTimestampInMilliseconds();

    public static InvalidateLoop Start(Action invalidateCanvas)
        => OperatingSystem.IsBrowser() ? new AsyncInvalidateLoop(invalidateCanvas) : new ThreadInvalidateLoop(invalidateCanvas);

    /// <summary>Asks for a frame. Requests that arrive before the next invalidate give one frame. Can be called from any thread.</summary>
    public abstract void RequestFrame();

    /// <summary>Forgets the request for a frame, because the draw that is starting includes it.</summary>
    public abstract void CancelRequest();

    /// <summary>Must be called after every paint, also when nothing was drawn. Otherwise no next frame is requested.</summary>
    public abstract void DrawDone();

    /// <summary>Ends the loop. Does not wait for it, because the loop may be waiting for the calling thread.</summary>
    public abstract void Stop();

    public void DrawStarted() => Volatile.Write(ref _timestampStartDraw, GetTimestampInMilliseconds());

    protected void SleepBetweenDraws()
    {
        Thread.Sleep(_minimumTimeBetweenInvalidates);
        // Depends on how long the draw took, and includes the sleep above.
        var timeSinceStartDraw = GetTimestampInMilliseconds() - Volatile.Read(ref _timestampStartDraw);
        Thread.Sleep(Math.Max(_minimumTimeBetweenStartOfDrawCall - timeSinceStartDraw, 0));
    }

    private static int GetTimestampInMilliseconds() => (int)(Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency);
}
