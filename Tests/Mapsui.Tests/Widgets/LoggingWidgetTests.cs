using Mapsui.Widgets;
using Mapsui.Widgets.InfoWidgets;
using NUnit.Framework;

namespace Mapsui.Tests.Widgets;

[TestFixture]
[NonParallelizable] // LoggingWidget.ShowLoggingInMap is static.
public class LoggingWidgetTests
{
    private ActiveMode _originalShowLoggingInMap;

    [SetUp]
    public void SetUp() => _originalShowLoggingInMap = LoggingWidget.ShowLoggingInMap;

    [TearDown]
    public void TearDown() => LoggingWidget.ShowLoggingInMap = _originalShowLoggingInMap;

    [Test]
    public void IsActiveIsFalseWhenShowLoggingInMapIsSetToNoAfterEntriesWereLogged()
    {
        // Arrange
        LoggingWidget.ShowLoggingInMap = ActiveMode.Yes;
        var loggingWidget = new LoggingWidget(() => { });
        loggingWidget.Log(Logging.LogLevel.Information, "Logged before switching off", null);

        // Act
        LoggingWidget.ShowLoggingInMap = ActiveMode.No;

        // Assert
        Assert.That(loggingWidget.ListOfLogEntries, Is.Not.Empty); // The queue still holds the earlier entry,
        Assert.That(loggingWidget.IsActive, Is.False); // so renderers must check IsActive to hide it.
    }

    [Test]
    public void IsActiveIsFalseWhenDisabled()
    {
        // Arrange
        LoggingWidget.ShowLoggingInMap = ActiveMode.Yes;
        var loggingWidget = new LoggingWidget(() => { }) { Enabled = false };

        // Act & Assert
        Assert.That(loggingWidget.IsActive, Is.False);
    }

    [Test]
    public void IsActiveIsTrueWhenEnabledAndShowLoggingInMapIsYes()
    {
        // Arrange
        LoggingWidget.ShowLoggingInMap = ActiveMode.Yes;
        var loggingWidget = new LoggingWidget(() => { });

        // Act & Assert
        Assert.That(loggingWidget.IsActive, Is.True);
    }
}
