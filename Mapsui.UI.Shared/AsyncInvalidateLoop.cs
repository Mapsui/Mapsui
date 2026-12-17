#pragma warning disable IDE0005 // Using directive is unnecessary. Some of the projects that include this file have implicit usings.
using Mapsui.Extensions;
using Mapsui.Utilities;
using System;
using System.Threading.Tasks;
#pragma warning restore IDE0005 // Using directive is unnecessary.

namespace Mapsui.Rendering;

/// <summary>The loop for the browser, which has one thread and cannot start another.</summary>
internal sealed class AsyncInvalidateLoop : InvalidateLoop
{
    private readonly Action _invalidateCanvas;
    private readonly AsyncAutoResetEvent _isDrawingDone = new(true);
    private readonly AsyncAutoResetEvent _needsRefresh = new(true);
    private volatile bool _isRunning = true;

    public AsyncInvalidateLoop(Action invalidateCanvas)
    {
        _invalidateCanvas = invalidateCanvas;
        Catch.TaskRun(RunAsync);
    }

    public override void RequestFrame() => _needsRefresh.Set();

    public override void CancelRequest()
    {
        _needsRefresh.Reset();
        if (!_isRunning)
            _needsRefresh.Set(); // Stop signalled the loop to end; do not swallow that.
    }

    public override void DrawDone() => _isDrawingDone.Set();

    public override void Stop()
    {
        _isRunning = false;
        _needsRefresh.Set();
        _isDrawingDone.Set();
    }

    private async Task RunAsync()
    {
        while (_isRunning)
        {
            await _isDrawingDone.WaitAsync().ConfigureAwait(false);
            SleepBetweenDraws();
            await _needsRefresh.WaitAsync().ConfigureAwait(false);
            if (_isRunning) // Stop also ends the waits above.
                _invalidateCanvas();
        }
    }
}
