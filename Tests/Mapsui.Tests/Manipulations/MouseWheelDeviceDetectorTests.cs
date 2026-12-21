using System.Linq;
using Mapsui.Manipulations;
using NUnit.Framework;

namespace Mapsui.Tests.Manipulations;

[TestFixture]
public class MouseWheelDeviceDetectorTests
{
    // The event streams are modelled on what the devices send in a browser. They are not recordings. Replace them
    // with recordings when someone can make those, see docs/decisions/0008-guess-the-wheel-device.md.

    private const double MacWheelDelta = 4.000244140625;

    [Test]
    public void Detect_SingleNotchOfWindowsMouse_IsWheel()
    {
        var detector = new MouseWheelDeviceDetector();

        Assert.That(detector.Detect(100, 0), Is.EqualTo(MouseWheelDevice.Wheel));
    }

    [TestCase(400)] // Slow notches.
    [TestCase(30)] // A fast scroll.
    [TestCase(0)] // Events that were waiting are handled right after each other.
    public void Detect_NotchesOfWindowsMouse_AreAllWheel(int millisecondsApart)
    {
        var detector = new MouseWheelDeviceDetector();

        var devices = Enumerable.Range(0, 6).Select(i => detector.Detect(-100, i * millisecondsApart));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Wheel));
    }

    [TestCase(0.8)] // Browser zoom 125%: 80 pixels for a notch.
    [TestCase(1.1)] // Browser zoom 90%.
    [TestCase(0.5)] // Browser zoom 200%.
    public void Detect_FastNotchesAtOtherBrowserZoom_AreAllWheel(double factor)
    {
        var detector = new MouseWheelDeviceDetector();

        var devices = Enumerable.Range(0, 6).Select(i => detector.Detect(100 * factor, i * 2));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Wheel));
    }

    [Test]
    public void Detect_FirefoxMouseNotchOfThreeLines_IsWheel()
    {
        var detector = new MouseWheelDeviceDetector();

        var devices = Enumerable.Range(0, 4).Select(i => detector.Detect(3 * 40, i * 25));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Wheel));
    }

    [TestCase(400)]
    [TestCase(30)]
    public void Detect_SlowNotchesOfMacMouse_AreAllWheel(int millisecondsApart)
    {
        var detector = new MouseWheelDeviceDetector();

        var devices = Enumerable.Range(0, 6).Select(i => detector.Detect(MacWheelDelta, i * millisecondsApart));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Wheel));
    }

    [Test]
    public void Detect_AcceleratedNotchesOfMacMouse_AreAllWheel()
    {
        // When the wheel turns faster macOS sends multiples of the delta of one notch.
        var detector = new MouseWheelDeviceDetector();
        double[] multiples = [1, 2, 5, 11, 24, 9, 3, 1];

        var devices = multiples.Select((m, i) => detector.Detect(-m * MacWheelDelta, i * 16));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Wheel));
    }

    [Test]
    public void Detect_TouchpadSwipeThatStartsSmall_IsTouchpadFromTheFirstEvent()
    {
        // A swipe starts slow, speeds up to large deltas and fades out.
        var detector = new MouseWheelDeviceDetector();
        double[] deltas = [1, 2, 3, 6, 12, 25, 48, 80, 110, 90, 60, 35, 20, 11, 6, 3, 2, 1, 1];

        var devices = deltas.Select((d, i) => detector.Detect(d, i * 16));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Touchpad));
    }

    [Test]
    public void Detect_TouchpadSwipeThatStartsAboveFourPixels_IsTouchpadFromTheSecondEvent()
    {
        var detector = new MouseWheelDeviceDetector();
        double[] deltas = [5, 7, 9, 14, 20, 30];

        var devices = deltas.Select((d, i) => detector.Detect(d, i * 16)).ToArray();

        // The first event alone looks like a mouse wheel. This costs one zoom step at the start of the swipe.
        Assert.That(devices[0], Is.EqualTo(MouseWheelDevice.Wheel));
        Assert.That(devices.Skip(1), Is.All.EqualTo(MouseWheelDevice.Touchpad));
    }

    [Test]
    public void Detect_TouchpadPinch_IsTouchpad()
    {
        var detector = new MouseWheelDeviceDetector();
        double[] deltas = [0.6, 1.4, 2.2, 3.1, 2.7, 1.9, 0.8];

        var devices = deltas.Select((d, i) => detector.Detect(-d, i * 16));

        Assert.That(devices, Is.All.EqualTo(MouseWheelDevice.Touchpad));
    }

    [Test]
    public void Detect_MouseNotchAfterTouchpadSwipeAndPause_IsWheel()
    {
        var detector = new MouseWheelDeviceDetector();
        for (var i = 0; i < 10; i++)
            detector.Detect(2, i * 16);

        Assert.That(detector.Detect(100, 2000), Is.EqualTo(MouseWheelDevice.Wheel));
    }

    [Test]
    public void Detect_LargeDeltaDuringTouchpadSwipe_StaysTouchpad()
    {
        var detector = new MouseWheelDeviceDetector();
        detector.Detect(2, 0);

        Assert.That(detector.Detect(100, 16), Is.EqualTo(MouseWheelDevice.Touchpad));
    }

    [Test]
    public void Detect_SmallDeltaAfterMouseNotch_IsTouchpad()
    {
        // A wheel that scrolls smoothly, or a hand that moves from the mouse to the touchpad.
        var detector = new MouseWheelDeviceDetector();
        detector.Detect(100, 0);

        Assert.That(detector.Detect(1.5, 100), Is.EqualTo(MouseWheelDevice.Touchpad));
    }

    [Test]
    public void Detect_SecondEventAfterMoreThanFortyMilliseconds_KeepsWheel()
    {
        var detector = new MouseWheelDeviceDetector();
        detector.Detect(10, 0);

        Assert.That(detector.Detect(10, 60), Is.EqualTo(MouseWheelDevice.Wheel));
    }

    [TestCase(-100, 0, -100)] // Pixels, as Chromium and Safari report.
    [TestCase(3, 1, 120)] // Three lines, a notch of a mouse wheel in Firefox.
    [TestCase(-1, 2, -300)] // A page.
    [TestCase(2.5, 0, 2.5)]
    public void ToPixels_DeltaInModeOfBrowser_IsConvertedToPixels(double delta, long deltaMode, double expected)
    {
        Assert.That(MouseWheelDeviceDetector.ToPixels(delta, deltaMode), Is.EqualTo(expected));
    }

    [TestCase(0.0)]
    [TestCase(double.NaN)]
    public void Detect_DeltaThatSaysNothing_DoesNotChangeTheGuess(double delta)
    {
        var detector = new MouseWheelDeviceDetector();
        detector.Detect(2, 0);

        Assert.That(detector.Detect(delta, 16), Is.EqualTo(MouseWheelDevice.Touchpad));
    }
}
