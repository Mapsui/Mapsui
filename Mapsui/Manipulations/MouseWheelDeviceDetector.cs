using System;

namespace Mapsui.Manipulations;

/// <summary>
/// Guesses whether a stream of wheel events comes from a mouse wheel or from a touchpad.
/// </summary>
/// <remarks>
/// <para>
/// Why guess: a mouse wheel and a touchpad arrive as the same wheel event, and the browser does not tell which
/// device it was. They need different handling. One notch of a mouse wheel is one event and should zoom one step.
/// One touchpad gesture is dozens of small events, which together should zoom about as far as the fingers moved.
/// Treating every event as a notch made a touchpad zoom far too fast (issue #2033).
/// </para>
/// <para>
/// The rules are those of MapLibre GL JS (src/ui/handler/scroll_zoom.ts) and OpenLayers
/// (src/ol/interaction/MouseWheelZoom.js), which have used them for years. They are calibrated for the pixel deltas
/// of browser wheel events, so use this class for those only. A platform that knows the device should not guess.
/// The reasoning, the differences with the two libraries and what was not tested are in
/// docs/decisions/0008-guess-the-wheel-device.md. Read that before changing a rule or a number here.
/// </para>
/// <para>The rules, in this order:</para>
/// <list type="number">
/// <item>A delta that is a multiple of 4.000244140625 is a mouse wheel. This is what a notch of a mouse wheel gives
/// on macOS. (MapLibre)</item>
/// <item>A delta smaller than 4 pixels is a touchpad. A mouse wheel never sends less. (MapLibre and
/// OpenLayers)</item>
/// <item>Any other first event after a pause of more than 400 milliseconds is taken as a mouse wheel, for now.
/// (OpenLayers decides the same way. MapLibre waits 40 milliseconds for a second event first, which needs a
/// timer.)</item>
/// <item>If a second event follows within 40 milliseconds, the guess of rule 3 is checked: when the delta times
/// the milliseconds since the first event is below 200 it is a touchpad after all. (MapLibre) Not for deltas of
/// 40 pixels and more, see the decision record.</item>
/// <item>Otherwise the device stays what it was until the next pause. (OpenLayers)</item>
/// </list>
/// </remarks>
public class MouseWheelDeviceDetector
{
    /// <summary>The delta, in pixels, that one notch of a mouse wheel gives on macOS, and its multiples.</summary>
    internal const double MacWheelDeltaInPixels = 4.000244140625;
    /// <summary>A delta below this, in pixels, can only come from a touchpad.</summary>
    internal const double SmallestWheelDeltaInPixels = 4;
    /// <summary>Events further apart than this, in milliseconds, belong to different gestures.</summary>
    internal const long GesturePauseInMilliseconds = 400;
    /// <summary>A second event within this time, in milliseconds, is used to check the first guess.</summary>
    internal const long SecondEventWindowInMilliseconds = 40;
    /// <summary>Below this product of delta and milliseconds the second event says touchpad.</summary>
    internal const double TouchpadDeltaTimesMilliseconds = 200;
    /// <summary>From this delta on, in pixels, the second event does not change the guess to touchpad.</summary>
    internal const double SecondEventMaxDeltaInPixels = 40;

    private const long _domDeltaLine = 1;
    private const long _domDeltaPage = 2;
    private const double _pixelsPerLine = 40;
    private const double _pixelsPerPage = 300;

    private MouseWheelDevice _device = MouseWheelDevice.Wheel;
    private bool _isFirstGuess; // The device was guessed from one event without proof, rule 3.
    private long _previousEventTime = long.MinValue;

    /// <summary>
    /// Returns the device that most likely sent this wheel event. Call it for every wheel event with a delta that
    /// is not 0, in the order in which they arrive.
    /// </summary>
    /// <param name="deltaInPixels">The vertical delta of the wheel event in pixels. The sign is not used.</param>
    public MouseWheelDevice Detect(double deltaInPixels) => Detect(deltaInPixels, Environment.TickCount64);

    /// <summary>
    /// Converts the delta of a browser wheel event to pixels, the unit that <see cref="Detect(double)"/> needs.
    /// Most browsers report pixels. Firefox reports lines for a mouse wheel. The factors are those of OpenLayers:
    /// 40 pixels for a line, which MapLibre GL JS uses as well, and 300 pixels for a page.
    /// </summary>
    /// <param name="delta">The deltaY of the wheel event.</param>
    /// <param name="deltaMode">The deltaMode of the wheel event: 0 for pixels, 1 for lines, 2 for pages.</param>
    public static double ToPixels(double delta, long deltaMode) => deltaMode switch
    {
        _domDeltaLine => delta * _pixelsPerLine,
        _domDeltaPage => delta * _pixelsPerPage,
        _ => delta,
    };

    internal MouseWheelDevice Detect(double deltaInPixels, long timeInMilliseconds)
    {
        var delta = Math.Abs(deltaInPixels);
        if (delta == 0 || !double.IsFinite(delta))
            return _device; // Says nothing about the device.

        var isFirstEvent = _previousEventTime == long.MinValue || timeInMilliseconds < _previousEventTime;
        var timeSincePrevious = isFirstEvent ? long.MaxValue : timeInMilliseconds - _previousEventTime;
        _previousEventTime = timeInMilliseconds;

        if (delta % MacWheelDeltaInPixels == 0) // Rule 1
        {
            _isFirstGuess = false;
            return _device = MouseWheelDevice.Wheel;
        }

        if (delta < SmallestWheelDeltaInPixels) // Rule 2
        {
            _isFirstGuess = false;
            return _device = MouseWheelDevice.Touchpad;
        }

        if (timeSincePrevious > GesturePauseInMilliseconds) // Rule 3
        {
            _isFirstGuess = true;
            return _device = MouseWheelDevice.Wheel;
        }

        if (_isFirstGuess) // Rule 4
        {
            _isFirstGuess = false;
            if (timeSincePrevious <= SecondEventWindowInMilliseconds
                && delta < SecondEventMaxDeltaInPixels
                && delta * timeSincePrevious < TouchpadDeltaTimesMilliseconds)
                _device = MouseWheelDevice.Touchpad;
        }

        return _device; // Rule 5
    }
}
