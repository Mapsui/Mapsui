namespace Mapsui.Manipulations;

/// <summary>
/// The kind of device that sends mouse wheel events.
/// </summary>
public enum MouseWheelDevice
{
    /// <summary>A mouse wheel with notches. One event is one notch.</summary>
    Wheel,
    /// <summary>A touchpad, or another device that sends many small events for one gesture.</summary>
    Touchpad,
}
