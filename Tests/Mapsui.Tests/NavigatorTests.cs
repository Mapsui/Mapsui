using Mapsui.Animations;
using Mapsui.Extensions;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Threading;
using Mapsui.Manipulations;

namespace Mapsui.Tests;

[TestFixture]
public class NavigatorTests
{
    [Test]
    public void CenterOnTest()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-100, -100, 100, 100);
        int navigatedCounter = 0;
        navigator.SetViewportAnimations(CreateAnimation());
        navigator.FetchRequested += (s, e) => navigatedCounter++;

        // Act
        navigator.CenterOn(10, 20);

        // Assert
        Assert.That(navigator.Viewport.CenterX, Is.EqualTo(10));
        Assert.That(navigator.Viewport.CenterY, Is.EqualTo(20));
        Assert.That(navigatedCounter, Is.EqualTo(1), "Navigated is called");
        Assert.That(navigator.GetAnimationsCount, Is.EqualTo(0), "Animations are cleared");
    }

    [Test]
    public void FinishedAnimationIsClearedAndFetchesInTheSameUpdateCall()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        var discreteFetches = 0;
        navigator.FetchRequested += (s, e) => { if (e.ChangeType == ChangeType.Discrete) discreteFetches++; };
        navigator.CenterOn(10, 20, duration: 50);
        Thread.Sleep(120); // Let the animation run past its end.

        // Act: the render pipeline does not call again when nothing is running, so one call must finish it all.
        var isRunning = navigator.UpdateAnimations();

        // Assert
        Assert.That(isRunning, Is.False);
        Assert.That(navigator.Viewport.CenterX, Is.EqualTo(10));
        Assert.That(navigator.Viewport.CenterY, Is.EqualTo(20));
        Assert.That(navigator.GetAnimationsCount, Is.EqualTo(0), "Animations are cleared in the same call");
        Assert.That(discreteFetches, Is.EqualTo(1), "The destination's data is fetched in the same call");
    }

    private static List<AnimationEntry<Viewport>> CreateAnimation()
    {
        return new List<AnimationEntry<Viewport>> { new AnimationEntry<Viewport>(new Viewport(), new Viewport()) };
    }

    [TestCase(0.5, 20, -20)]
    [TestCase(1, 0, 0)]
    [TestCase(1.5, -20, 20)]
    public void PinchWithDeltaResolution(double scaleFactor, double expectedCenterX, double expectedCenterY)
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-1000, -1000, 1000, 1000);
        navigator.CenterOnAndZoomTo(new MPoint(0, 0), 1);
        var currentTouchCenter = new ScreenPosition(10, 10);
        var previousTouchCenter = new ScreenPosition(10, 10);

        // Act
        navigator.Manipulate(new Manipulation(currentTouchCenter, previousTouchCenter, scaleFactor, 0, 0));

        // Assert
        Assert.That(navigator.Viewport.CenterX, Is.EqualTo(expectedCenterX));
        Assert.That(navigator.Viewport.CenterY, Is.EqualTo(expectedCenterY));
    }

    [Test]
    public void ViewportChangedTest()
    {
        Viewport previousViewport = new();
        Viewport currentViewport = new();

        var navigator = new Navigator();
        // Set PanBound and Size so that the viewport is initialized before the test.
        navigator.DefaultPanBounds = new MRect(-10, -10, 10, 10);
        navigator.SetSize(10, 10);

        // Save changes to old viewport
        navigator.ViewportChanged += (s, e) =>
        {
            previousViewport = e.PreviousViewport;
            currentViewport = e.Viewport;
        };

        // Test size change
        var previous = navigator.Viewport;
        navigator.SetSize(100, 100);
        Assert.That(previousViewport, Is.EqualTo(previous));
        Assert.That(currentViewport, Is.EqualTo(navigator.Viewport));
        Assert.That(previousViewport, Is.Not.EqualTo(currentViewport));

        // Test center change
        previous = navigator.Viewport;
        navigator.CenterOn(10, 20);
        Assert.That(previousViewport, Is.EqualTo(previous));
        Assert.That(currentViewport, Is.EqualTo(navigator.Viewport));
        Assert.That(previousViewport, Is.Not.EqualTo(currentViewport));

        // Test resolution change
        previous = navigator.Viewport;
        navigator.ZoomTo(10);
        Assert.That(previousViewport, Is.EqualTo(previous));
        Assert.That(currentViewport, Is.EqualTo(navigator.Viewport));
        Assert.That(previousViewport, Is.Not.EqualTo(currentViewport));

        // Test rotation change
        previous = navigator.Viewport;
        navigator.RotateTo(10);
        Assert.That(previousViewport, Is.EqualTo(previous));
        Assert.That(currentViewport, Is.EqualTo(navigator.Viewport));
        Assert.That(previousViewport, Is.Not.EqualTo(currentViewport));
    }

    [Test]
    public void TouchpadZoom_SwipeOfSixTicks_ZoomsTwoLevels()
    {
        // Arrange
        var navigator = CreateNavigatorWithResolutions();

        // Act — 60 events of 0.11 tick (11 pixels in a browser), 16 milliseconds apart.
        for (var i = 0; i < 60; i++)
            navigator.TouchpadZoom(0.11, new ScreenPosition(50, 50), i * 16);

        // Assert — three ticks for a zoom level.
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(16));
    }

    [Test]
    public void TouchpadZoom_SmallSwipe_DoesNotZoom()
    {
        // Arrange
        var navigator = CreateNavigatorWithResolutions();

        // Act
        for (var i = 0; i < 20; i++)
            navigator.TouchpadZoom(-0.11, new ScreenPosition(50, 50), i * 16);

        // Assert
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(64));
    }

    [Test]
    public void TouchpadZoom_TicksPerZoomLevelOfOne_ZoomsFaster()
    {
        // Arrange
        var navigator = CreateNavigatorWithResolutions();
        navigator.MouseWheelAnimation.TouchpadTicksPerZoomLevel = 1;

        // Act
        for (var i = 0; i < 20; i++)
            navigator.TouchpadZoom(-0.11, new ScreenPosition(50, 50), i * 16);

        // Assert — two levels out.
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(256));
    }

    [Test]
    public void TouchpadZoom_ContinuousMode_ZoomsInProportionToTicks()
    {
        // Arrange
        var navigator = CreateNavigatorWithResolutions();
        navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom = true;

        // Act — 30 events of 0.11 tick are 3.3 ticks, which is 1.1 zoom level.
        for (var i = 0; i < 30; i++)
            navigator.TouchpadZoom(0.11, new ScreenPosition(50, 50), i * 16);

        // Assert
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(64 * Math.Pow(2, -1.1)).Within(1e-9));
    }

    [Test]
    public void TouchpadZoom_ZoomLock_DoesNotZoom()
    {
        // Arrange
        var navigator = CreateNavigatorWithResolutions();
        navigator.ZoomLock = true;

        // Act
        navigator.TouchpadZoom(30, new ScreenPosition(50, 50), 0);

        // Assert
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(64));
    }

    private static Navigator CreateNavigatorWithResolutions()
    {
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-100000, -100000, 100000, 100000);
        navigator.OverrideResolutions = [256, 128, 64, 32, 16, 8, 4];
        navigator.CenterOnAndZoomTo(new MPoint(0, 0), 64);
        navigator.MouseWheelAnimation.Duration = 0; // Without animation the viewport shows the result at once.
        return navigator;
    }

    [Test]
    public void MouseWheelZoom_ContinuousMode_PositiveDelta_DecreasesResolution()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-1000, -1000, 1000, 1000);
        navigator.CenterOnAndZoomTo(new MPoint(0, 0), 1.0);
        navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom = true;
        navigator.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize = 0.1;

        // Act
        navigator.MouseWheelZoom(1, new ScreenPosition(50, 50));

        // Assert — positive delta means zoom in, resolution decreases by factor 2^-0.1
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(Math.Pow(2, -0.1)).Within(1e-10));
    }

    [Test]
    public void MouseWheelZoom_ContinuousMode_NegativeDelta_IncreasesResolution()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-1000, -1000, 1000, 1000);
        navigator.CenterOnAndZoomTo(new MPoint(0, 0), 1.0);
        navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom = true;
        navigator.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize = 0.1;

        // Act
        navigator.MouseWheelZoom(-1, new ScreenPosition(50, 50));

        // Assert — negative delta means zoom out, resolution increases by factor 2^0.1
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(Math.Pow(2, 0.1)).Within(1e-10));
    }

    [Test]
    public void MouseWheelZoom_ContinuousMode_ZoomLock_DoesNotChangeResolution()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-1000, -1000, 1000, 1000);
        navigator.CenterOnAndZoomTo(new MPoint(0, 0), 1.0);
        navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom = true;
        navigator.ZoomLock = true;

        // Act
        navigator.MouseWheelZoom(1, new ScreenPosition(50, 50));

        // Assert — ZoomLock prevents any resolution change
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(1.0));
    }

    [Test]
    public void MouseWheelZoom_ContinuousMode_CustomStepSize_ScalesResolutionCorrectly()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        navigator.OverridePanBounds = new MRect(-1000, -1000, 1000, 1000);
        navigator.CenterOnAndZoomTo(new MPoint(0, 0), 1.0);
        navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom = true;
        navigator.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize = 0.5;

        // Act
        navigator.MouseWheelZoom(1, new ScreenPosition(50, 50));

        // Assert — step of 0.5 means resolution scales by 2^-0.5 ≈ 0.707 per event
        Assert.That(navigator.Viewport.Resolution, Is.EqualTo(Math.Pow(2, -0.5)).Within(1e-10));
    }

    [Test]
    public void TestIfExtentCanChangeIfPanBoundsIsNotSet()
    {
        // Arrange
        var navigator = new Navigator();
        navigator.SetSize(100, 100);
        var targetExtent = new MRect(100, 100, 200, 200);

        // Act
        navigator.ZoomToBox(targetExtent);

        // Assert
        Assert.That(navigator.Viewport.ToExtent(), Is.EqualTo(targetExtent));
    }
}
