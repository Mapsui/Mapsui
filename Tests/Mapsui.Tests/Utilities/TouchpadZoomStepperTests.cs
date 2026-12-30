using System.Linq;
using Mapsui.Utilities;
using NUnit.Framework;

namespace Mapsui.Tests.Utilities;

[TestFixture]
public class TouchpadZoomStepperTests
{
    [Test]
    public void GetStep_LessThanOneLevel_DoesNotStep()
    {
        var stepper = new TouchpadZoomStepper();

        var steps = Enumerable.Range(0, 9).Select(i => stepper.GetStep(0.1, i * 16));

        Assert.That(steps, Is.All.EqualTo(0));
    }

    [Test]
    public void GetStep_TwoAndAHalfLevels_StepsTwice()
    {
        var stepper = new TouchpadZoomStepper();

        var steps = Enumerable.Range(0, 25).Select(i => stepper.GetStep(-0.1, i * 16)).ToArray();

        Assert.That(steps.Sum(), Is.EqualTo(-2));
    }

    [Test]
    public void GetStep_NewGestureAfterPause_StartsCountingAgain()
    {
        var stepper = new TouchpadZoomStepper();
        for (var i = 0; i < 9; i++)
            stepper.GetStep(0.1, i * 16); // Leaves 0.9 level.

        Assert.That(stepper.GetStep(0.2, 5000), Is.EqualTo(0));
    }

    [Test]
    public void GetStep_DirectionChange_DropsWhatWasLeft()
    {
        var stepper = new TouchpadZoomStepper();
        stepper.GetStep(0.9, 0);

        var back = stepper.GetStep(-0.6, 16);
        var backAgain = stepper.GetStep(-0.6, 32);

        Assert.That(back, Is.EqualTo(0));
        Assert.That(backAgain, Is.EqualTo(-1));
    }

    [Test]
    public void GetStep_HugeDelta_DoesNotKeepSteppingAfterwards()
    {
        var stepper = new TouchpadZoomStepper();

        var big = stepper.GetStep(25.0, 0);
        var afterwards = Enumerable.Range(1, 5).Select(i => stepper.GetStep(0.001, i * 16)).ToArray();

        Assert.That(big, Is.EqualTo(1));
        Assert.That(afterwards.Count(s => s != 0), Is.LessThanOrEqualTo(1));
    }

    [TestCase(0.0)]
    [TestCase(double.NaN)]
    [TestCase(double.PositiveInfinity)]
    public void GetStep_NoUsableDelta_DoesNotStep(double zoomLevels)
    {
        var stepper = new TouchpadZoomStepper();

        Assert.That(stepper.GetStep(zoomLevels, 0), Is.EqualTo(0));
    }
}
