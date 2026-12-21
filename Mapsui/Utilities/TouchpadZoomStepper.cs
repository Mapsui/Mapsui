using System;

namespace Mapsui.Utilities;

/// <summary>
/// Turns the small zoom deltas of a touchpad gesture into whole zoom steps, for the wheel zoom that goes from one
/// resolution to the next. The deltas are added up and there is one step for every whole zoom level.
/// </summary>
internal sealed class TouchpadZoomStepper
{
    /// <summary>
    /// Events further apart than this, in milliseconds, belong to different gestures. The same value as in
    /// <see cref="Manipulations.MouseWheelDeviceDetector"/>.
    /// </summary>
    public const long GesturePauseInMilliseconds = 400;

    private double _zoomLevels; // Zoom levels of the running gesture that were not yet used for a step.
    private long _previousEventTime = long.MinValue;

    /// <summary>
    /// Adds a zoom delta and returns the zoom step to make.
    /// </summary>
    /// <param name="zoomLevels">The zoom delta in zoom levels. Positive zooms in.</param>
    /// <param name="timeInMilliseconds">The time of the event.</param>
    /// <returns>1 to zoom in one level, -1 to zoom out one level and 0 for no zoom.</returns>
    public int GetStep(double zoomLevels, long timeInMilliseconds)
    {
        if (zoomLevels == 0 || !double.IsFinite(zoomLevels))
            return 0;

        var isNewGesture = _previousEventTime == long.MinValue
            || timeInMilliseconds - _previousEventTime > GesturePauseInMilliseconds
            || timeInMilliseconds < _previousEventTime; // The clock went back, do not trust the state.
        _previousEventTime = timeInMilliseconds;

        // What is left of an earlier gesture, or of the other direction, should not count for this one.
        if (isNewGesture || Math.Sign(_zoomLevels) != Math.Sign(zoomLevels))
            _zoomLevels = 0;

        _zoomLevels += zoomLevels;
        if (Math.Abs(_zoomLevels) < 1.0)
            return 0;

        var step = Math.Sign(_zoomLevels);
        // Keep less than one level so a fast swipe cannot build up steps that go on after the swipe ends.
        _zoomLevels = Math.Clamp(_zoomLevels - step, -0.99, 0.99);
        return step;
    }
}
