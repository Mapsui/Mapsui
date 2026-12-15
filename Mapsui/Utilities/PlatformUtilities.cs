using System;

namespace Mapsui.Utilities;

public static class PlatformUtilities
{
    private static Action<string> OpenInBrowserMethod { get; set; } = (url) => throw new Exception(
        $"The '{nameof(OpenInBrowserMethod)}' method needs to be assigned in the MapControl constructor with the platform" +
        $" specific implementation before calling it");

    /// <summary>
    /// Sets the implementation that <see cref="OpenInBrowser"/> uses. Every MapControl sets it when it is created.
    /// </summary>
    /// <param name="openInBrowserMethod">The implementation.</param>
    public static void SetOpenInBrowserFunc(Action<string> openInBrowserMethod)
    {
        ArgumentNullException.ThrowIfNull(openInBrowserMethod, nameof(openInBrowserMethod));
        OpenInBrowserMethod = openInBrowserMethod;
    }

    /// <summary>
    /// Opens the url in the browser with the implementation of the most recently created MapControl.
    /// </summary>
    /// <remarks>
    /// In a widget prefer <see cref="Widgets.WidgetEventArgs.OpenInBrowser"/>, and elsewhere
    /// <see cref="UI.IMapControl.OpenInBrowser"/>, which use the MapControl you are working with.
    /// </remarks>
    /// <param name="url">The url to open.</param>
    public static void OpenInBrowser(string url)
    {
        ArgumentNullException.ThrowIfNull(url, nameof(url));
        OpenInBrowserMethod(url);
    }
}
