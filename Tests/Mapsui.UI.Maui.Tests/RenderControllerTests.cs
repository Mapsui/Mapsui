using Mapsui.Rendering;
using NUnit.Framework;
using SkiaSharp;

namespace Mapsui.UI.Maui.Tests;

[TestFixture]
public class RenderControllerTests
{
    private Map _map = null!;

    [SetUp]
    public void SetUp()
    {
        _map = new Map();
        _map.Navigator.SetSize(100, 100);
    }

    [TearDown]
    public void TearDown() => _map.Dispose();

    [Test]
    public void RenderScalesTheCanvasAndPassesThePixelDensityToTheRenderService()
    {
        // Arrange
        using var renderController = new RenderController(() => _map, () => { });
        using var surface = SKSurface.Create(new SKImageInfo(200, 200));

        // Act
        renderController.Render(surface.Canvas, 2f);

        // Assert
        Assert.That(surface.Canvas.TotalMatrix.ScaleX, Is.EqualTo(2f));
        Assert.That(_map.RenderService.PixelDensity, Is.EqualTo(2f));
    }

    [Test]
    public void RenderToScaledCanvasLeavesTheCanvasAloneAndPassesThePixelDensityToTheRenderService()
    {
        // Arrange
        using var renderController = new RenderController(() => _map, () => { });
        using var surface = SKSurface.Create(new SKImageInfo(200, 200));

        // Act
        renderController.RenderToScaledCanvas(surface.Canvas, 1.25f);

        // Assert
        Assert.That(surface.Canvas.TotalMatrix.ScaleX, Is.EqualTo(1f));
        Assert.That(_map.RenderService.PixelDensity, Is.EqualTo(1.25f));
    }

    [Test]
    public void RenderToScaledCanvasKeepsThePreviousPixelDensityWhenItIsUnknown()
    {
        // Arrange
        using var renderController = new RenderController(() => _map, () => { });
        using var surface = SKSurface.Create(new SKImageInfo(200, 200));
        renderController.RenderToScaledCanvas(surface.Canvas, 1.5f);

        // Act
        renderController.RenderToScaledCanvas(surface.Canvas, null);

        // Assert
        Assert.That(_map.RenderService.PixelDensity, Is.EqualTo(1.5f));
    }

    [Test]
    public void RenderWithoutPixelDensityKeepsThePreviousPixelDensity()
    {
        // Arrange
        using var renderController = new RenderController(() => _map, () => { });
        using var surface = SKSurface.Create(new SKImageInfo(200, 200));
        renderController.Render(surface.Canvas, 2f);

        // Act
        renderController.Render(surface.Canvas);

        // Assert
        Assert.That(_map.RenderService.PixelDensity, Is.EqualTo(2f));
    }

    [Test]
    public void ThePixelDensityIsOneBeforeTheFirstFrame()
    {
        Assert.That(_map.RenderService.PixelDensity, Is.EqualTo(1f));
    }
}
