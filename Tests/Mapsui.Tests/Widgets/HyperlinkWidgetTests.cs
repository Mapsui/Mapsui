using System;
using Mapsui.Manipulations;
using Mapsui.Widgets;
using Mapsui.Widgets.ButtonWidgets;
using NUnit.Framework;

namespace Mapsui.Tests.Widgets;

[TestFixture]
public class HyperlinkWidgetTests
{
    [Test]
    public void OnTappedOpensTheUrlWithTheImplementationPassedInTheEventArgs()
    {
        // Arrange
        using var map = new Map();
        string? openedUrl = null;
        var hyperlinkWidget = new HyperlinkWidget { Url = "https://mapsui.com" };
        var eventArgs = CreateEventArgs(map, url => openedUrl = url);

        // Act
        hyperlinkWidget.OnTapped(eventArgs);

        // Assert
        Assert.That(openedUrl, Is.EqualTo("https://mapsui.com"));
        Assert.That(eventArgs.Handled, Is.True);
    }

    private static WidgetEventArgs CreateEventArgs(Map map, Action<string> openInBrowser) =>
        new(new ScreenPosition(0, 0), new MPoint(0, 0), GestureType.SingleTap, map, false,
            (_, _) => throw new NotSupportedException(),
            (_, _, _) => throw new NotSupportedException(),
            openInBrowser);
}
