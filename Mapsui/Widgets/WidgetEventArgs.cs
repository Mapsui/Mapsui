using Mapsui.Manipulations;
using Mapsui.Utilities;
using System;

namespace Mapsui.Widgets;

/// <summary>
/// Arguments for a touched event of a widget
/// </summary>
public class WidgetEventArgs(ScreenPosition screenPosition, MPoint worldPosition, GestureType gestureType, Map map,
    bool shiftPressed, GetMapInfoDelegate getMapInfo, GetRemoteMapInfoAsyncDelegate getRemoteMapInfoAsync,
    Action<string>? openInBrowser)
    : BaseEventArgs(screenPosition, worldPosition, gestureType, map, getMapInfo, getRemoteMapInfoAsync)
{
    /// <summary>
    /// Creates the event arguments without an OpenInBrowser implementation. <see cref="OpenInBrowser"/> then
    /// falls back to the implementation set with <see cref="PlatformUtilities.SetOpenInBrowserFunc"/>.
    /// </summary>
    public WidgetEventArgs(ScreenPosition screenPosition, MPoint worldPosition, GestureType gestureType, Map map,
        bool shiftPressed, GetMapInfoDelegate getMapInfo, GetRemoteMapInfoAsyncDelegate getRemoteMapInfoAsync)
        : this(screenPosition, worldPosition, gestureType, map, shiftPressed, getMapInfo, getRemoteMapInfoAsync, null)
    {
    }

    /// <summary>
    /// Shift key pressed while touching
    /// </summary>
    public bool ShiftPressed { get; } = shiftPressed;

    /// <summary>
    /// Opens the url in the browser, using the platform implementation of the MapControl that raised the event.
    /// </summary>
    /// <remarks>
    /// The MapControl passes its own implementation with the event, so nothing outside the control holds a
    /// reference to it. When the event arguments were created without one, the implementation set with
    /// <see cref="PlatformUtilities.SetOpenInBrowserFunc"/> is used.
    /// </remarks>
    /// <param name="url">The url to open.</param>
    public void OpenInBrowser(string url)
    {
        ArgumentNullException.ThrowIfNull(url);
        if (openInBrowser is not null)
            openInBrowser(url);
        else
            PlatformUtilities.OpenInBrowser(url);
    }
}
