using SkiaSharp;

#if __UNO_WINUI__
using Uno.WinUI.Graphics2DSK;
using Windows.Foundation;
#else
using Microsoft.UI;
#endif

namespace Mapsui.UI.WinUI;

abstract partial class RenderControl : Microsoft.UI.Xaml.Controls.UserControl
{
    protected MapControl Owner { get; }
    protected System.Action<SKCanvas> RenderCallback { get; }

    protected RenderControl(MapControl owner, System.Action<SKCanvas> renderCallback)
    {
        Owner = owner;
        RenderCallback = renderCallback;
    }

    public static RenderControl CreateControl(MapControl owner, System.Action<SKCanvas> renderCallback)
    {
#if __UNO_WINUI__
        // Uno Platform 7 renders every head with Skia, so SKCanvasElement is always available.
        return new SKCanvasElementRenderControl(owner, renderCallback);
#else
        // GPU does not work currently on Windows
        bool useGPU = System.OperatingSystem.IsBrowser() || System.OperatingSystem.IsAndroid(); // Works not on iPhone Mini;
        return useGPU
            ? new SKSwapChainPanelRenderControl(owner, renderCallback)
            : new SKXamlCanvasRenderControl(owner, renderCallback);
#endif
    }

    public abstract void InvalidateRender();

    public abstract float? GetPixelDensity();

    /// <summary>
    /// The number of device pixels per device-independent unit of the display, for
    /// <see cref="Mapsui.Rendering.RenderService.PixelDensity"/>.
    /// </summary>
    public virtual float? GetDisplayPixelDensity() => GetPixelDensity();
}

#if !__UNO_WINUI__
partial class SKXamlCanvasRenderControl : RenderControl
{
#pragma warning disable IDISP006
    private readonly SKXamlCanvas _skXamlCanvas;
#pragma warning restore IDISP006

    public SKXamlCanvasRenderControl(MapControl owner, System.Action<SKCanvas> renderCallback) : base(owner, renderCallback)
    {
        Content = _skXamlCanvas = new SKXamlCanvas
        {
            VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Stretch,
            HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Colors.Transparent)
        };
        _skXamlCanvas.PaintSurface += SKXamlCanvasOnPaintSurface;
    }

    private void SKXamlCanvasOnPaintSurface(object? sender, SKPaintSurfaceEventArgs e)
    {
        var canvas = e.Surface.Canvas;
        if (GetPixelDensity() is { } pixelDensity)
            canvas.Scale(pixelDensity, pixelDensity);
        RenderCallback(canvas);
    }

    public override void InvalidateRender() => _skXamlCanvas.Invalidate();

    public override float? GetPixelDensity()
    {
        var canvasWidth = _skXamlCanvas.CanvasSize.Width;
        var canvasActualWidth = _skXamlCanvas.ActualWidth;
        if (canvasWidth <= 0 || canvasActualWidth <= 0)
        {
            return null;
        }
        return (float)(canvasWidth / canvasActualWidth);
    }
}

partial class SKSwapChainPanelRenderControl : RenderControl
{
#pragma warning disable IDISP006
    private readonly SKSwapChainPanel _swapChainPanel;
#pragma warning restore IDISP006

    public SKSwapChainPanelRenderControl(MapControl owner, System.Action<SKCanvas> renderCallback) : base(owner, renderCallback)
    {
        Content = _swapChainPanel = new SKSwapChainPanel
        {
            VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Stretch,
            HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Stretch,
            Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Colors.Transparent)
        };
        _swapChainPanel.PaintSurface += SwapChainPanelOnPaintSurface;
    }

    private void SwapChainPanelOnPaintSurface(object? sender, SKPaintGLSurfaceEventArgs e)
    {
        // Keep the GPU context current so the renderer can create GPU-backed surfaces.
        Owner.Map.RenderService.GpuContext = e.Surface.Context;

        var canvas = e.Surface.Canvas;
        if (GetPixelDensity() is { } pixelDensity)
            canvas.Scale(pixelDensity, pixelDensity);
        RenderCallback(canvas);
    }

    public override void InvalidateRender() => _swapChainPanel.Invalidate();

    public override float? GetPixelDensity()
    {
        var canvasWidth = _swapChainPanel.CanvasSize.Width;
        var canvasActualWidth = _swapChainPanel.ActualWidth;
        if (canvasWidth <= 0 || canvasActualWidth <= 0)
        {
            return null;
        }
        return (float)(canvasWidth / canvasActualWidth);
    }
}

#else
partial class SKCanvasElementRenderControl : RenderControl
{
#pragma warning disable IDISP006
    private readonly MapControlSKCanvasElement _skCanvasElement;
#pragma warning restore IDISP006

    public SKCanvasElementRenderControl(MapControl owner, Action<SKCanvas> renderCallback) : base(owner, renderCallback)
    {
        Content = _skCanvasElement = new MapControlSKCanvasElement(this);
    }

    public override void InvalidateRender()
    {
        _skCanvasElement.Invalidate();
    }

    private partial class MapControlSKCanvasElement : SKCanvasElement
    {
        private readonly SKCanvasElementRenderControl _parent;

        public MapControlSKCanvasElement(SKCanvasElementRenderControl parent)
        {
            _parent = parent;
        }

        protected override void RenderOverride(SKCanvas canvas, Size area)
        {
            // Uno hands over a canvas in device-independent units and applies the display scale itself, either
            // in the canvas matrix or when it replays the recorded drawing. So the canvas is not scaled here.
            _parent.RenderCallback(canvas);
        }
    }

    // Always 1 on Uno. MapControl.GetPixelDensity, the size of snapshots and the tap tolerance depend on it, so
    // returning the display scale here would be a behaviour change. Renderers get that from the method below.
    public override float? GetPixelDensity() => 1;

    // Renderers cannot read the display scale from Uno's canvas. Before the control is loaded there is no XamlRoot.
    public override float? GetDisplayPixelDensity() => (float?)XamlRoot?.RasterizationScale;
}
#endif
