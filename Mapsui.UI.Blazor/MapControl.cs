using Mapsui.Extensions;
using Mapsui.Manipulations;
using Mapsui.UI.Blazor.Extensions;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using SkiaSharp;
using SkiaSharp.Views.Blazor;
using Microsoft.AspNetCore.Components;

namespace Mapsui.UI.Blazor;

public partial class MapControl : ComponentBase, IMapControl
{
    protected SKCanvasView? _viewCpu;
    protected SKGLView? _viewGpu;
    protected readonly string _elementId = Guid.NewGuid().ToString("N");
    private bool _onLoaded;
    private float? _pixelDensityFromInterop;
    private BoundingClientRect _clientRect = new(); // We need to know the offset for touch.
    private MapsuiJsInterop? _interop;
    private readonly ManipulationTracker _manipulationTracker = new();
    private ScreenPosition? _lastTouchPosition; // Workaround for missing TouchEnd position.
    private readonly MouseWheelDeviceDetector _mouseWheelDeviceDetector = new();

    [Inject]
    private IJSRuntime? JsRuntime { get; set; }
    public static bool UseGPU { get; set; } = true;
    public string MoveCursor { get; set; } = Cursors.Move;
    public int MoveButton { get; set; } = MouseButtons.Primary;
    public int MoveModifier { get; set; } = Keys.None;
    public int ZoomButton { get; set; } = MouseButtons.Primary;
    public int ZoomModifier { get; set; } = Keys.Control;
    public string ElementId => _elementId;
    private MapsuiJsInterop? Interop =>
            _interop == null && JsRuntime != null
                ? _interop ??= new MapsuiJsInterop(JsRuntime)
                : _interop;

    public MapControl()
    {
        SharedConstructor();
    }

    public void InvalidateCanvas()
    {
        if (!OperatingSystem.IsBrowser())
            throw new InvalidOperationException("Only browser is supported");

        if (_viewCpu != null)
            _viewCpu.Invalidate();
        else if (_viewGpu != null)
            _viewGpu?.Invalidate();
        else
            throw new InvalidOperationException("Both _viewCpu and _viewGpu are null");
    }

    /// <summary>
    /// When true, each wheel event zooms by a small continuous step instead of snapping to the next
    /// predefined resolution. Prefer using <see cref="Mapsui.Animations.MouseWheelAnimation.UseContinuousMouseWheelZoom"/>
    /// via <c>Map.Navigator.MouseWheelAnimation</c> directly. This shortcut will be removed in the next version.
    /// </summary>
    public bool UseContinuousMouseWheelZoom
    {
        get => Map.Navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom;
        set => Map.Navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom = value;
    }

    /// <summary>
    /// The zoom step per wheel event when <see cref="UseContinuousMouseWheelZoom"/> is true.
    /// Prefer using <see cref="Mapsui.Animations.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize"/>
    /// via <c>Map.Navigator.MouseWheelAnimation</c> directly. This shortcut will be removed in the next version.
    /// </summary>
    public double ContinuousMouseWheelZoomStepSize
    {
        get => Map.Navigator.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize;
        set => Map.Navigator.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize = value;
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        RefreshGraphics();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender)
            await InitializingInteropAsync();
    }

    protected void OnPaintSurfaceCPU(SKPaintSurfaceEventArgs e) => OnPaintSurface(e.Surface.Canvas, e.Info);

    protected void OnPaintSurfaceGPU(SKPaintGLSurfaceEventArgs e)
    {
        // Keep the GPU context current so the renderer can create GPU-backed surfaces.
        Map.RenderService.GpuContext = e.Surface.Context;
        OnPaintSurface(e.Surface.Canvas, e.Info);
    }

    protected void OnPaintSurface(SKCanvas canvas, SKImageInfo info)
    {
        // On Loaded Workaround
        if (!_onLoaded)
        {
            _onLoaded = true;
            OnLoadComplete();
        }

        // Workaround for problems with the size changed events.
        if (_mapControlScreenSize?.Width != info.Width || _mapControlScreenSize?.Height != info.Height)
        {
            SharedOnSizeChanged(info.Width, info.Height);
            _ = UpdateBoundingRectAsync(); // Update bounding rect for touch
        }
        // The views have IgnorePixelScaling set, so SkiaSharp has already scaled the canvas.
        _renderController?.RenderToScaledCanvas(canvas, GetPixelDensity());
    }

    private void OnLoadComplete() => Catch.Exceptions(InitializingInteropAsync);

    protected void OnMouseWheel(WheelEventArgs e)
    {
        var deltaInPixels = ToPixels(e.DeltaY, e.DeltaMode);
        if (deltaInPixels == 0)
            return; // A sideways scroll, for instance. This used to zoom out.

        var mousePosition = e.ToScreenPosition();

        // The browser does not tell whether a wheel event comes from a mouse wheel or a touchpad, so it is
        // guessed. A notch of a mouse wheel zooms one step. A touchpad sends dozens of small events for one
        // gesture, which each used to zoom a full step as well (issue #2033). They now zoom by their size.
        // In the browser a positive deltaY is scrolling down, which zooms out, hence the minus signs below.
        if (_mouseWheelDeviceDetector.Detect(deltaInPixels) == MouseWheelDevice.Wheel)
        {
            Map.Navigator.MouseWheelZoom(-Math.Sign(deltaInPixels), mousePosition);
            return;
        }

        // A pinch on a touchpad arrives as wheel events with the ctrl key set, and with smaller deltas than a
        // two finger scroll. OpenLayers multiplies them by 3 as well.
        if (e.CtrlKey)
            deltaInPixels *= TouchpadPinchFactor;

        Map.Navigator.TouchpadZoom(-deltaInPixels / PixelsPerMouseWheelTick, mousePosition);
    }

    private const double PixelsPerMouseWheelTick = 100;
    private const double TouchpadPinchFactor = 3;

    /// <summary>
    /// Converts the delta of a browser wheel event to pixels. Firefox reports lines for a mouse wheel. The
    /// factors are those of OpenLayers; MapLibre GL JS uses the same 40 pixels for a line.
    /// </summary>
    private static double ToPixels(double delta, long deltaMode)
    {
        const long domDeltaLine = 1;
        const long domDeltaPage = 2;
        const double pixelsPerLine = 40;
        const double pixelsPerPage = 300;

        return deltaMode switch
        {
            domDeltaLine => delta * pixelsPerLine,
            domDeltaPage => delta * pixelsPerPage,
            _ => delta,
        };
    }

    private async Task<BoundingClientRect> BoundingClientRectAsync()
    {
        if (Interop == null)
        {
            throw new ArgumentException("Interop is null");
        }

        return await Interop.BoundingClientRectAsync(_elementId);
    }

    private async Task InitializingInteropAsync()
    {
        if (Interop == null)
        {
            throw new ArgumentException("Interop is null");
        }

        try
        {
            await Interop.DisableMouseWheelAsync(_elementId);
            await Interop.DisableTouchAsync(_elementId);
            _pixelDensityFromInterop = (float)await Interop.GetPixelDensityAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"An exception occurred in InitializingInteropAsync: {ex}");
        }
    }

    private async Task UpdateBoundingRectAsync()
    {
        _clientRect = await BoundingClientRectAsync();
    }

    private protected static void RunOnUIThread(Action action)
    {
        // Only one thread is active in WebAssembly.
        action();
    }

    protected void OnMouseDown(MouseEventArgs e)
    {
        Catch.Exceptions(() =>
        {
            // The client rect needs updating for scrolling. I would rather do that on the onscroll event but it does not fire on this element.
            _ = UpdateBoundingRectAsync();

            var position = e.ToScreenPosition();

            _manipulationTracker.Restart([position]);

            if (OnPointerPressed([position]))
                return;
        });
    }

    protected void OnMouseMove(MouseEventArgs e)
    {
        Catch.Exceptions(() =>
        {
            var isHovering = !IsMouseButtonPressed(e);
            var position = e.ToScreenPosition();

            if (OnPointerMoved([position], isHovering))
                return;

            if (!isHovering)
                _manipulationTracker.Manipulate([position], Map.Navigator.Manipulate);
        });
    }

    private static bool IsMouseButtonPressed(MouseEventArgs e) => e.Buttons == 1;

    protected void OnMouseUp(MouseEventArgs e)
    {
        Catch.Exceptions(() =>
        {
            var position = e.ToScreenPosition();
            OnPointerReleased([position]);
        });
    }

    public float? GetPixelDensity()
    {
        return _pixelDensityFromInterop;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            SharedDispose(true);
        }
    }

    public string? Cursor { get; set; }

    public void OpenInBrowser(string url)
    {
        Catch.TaskRun(() =>
        {
            if (JsRuntime != null)
                _ = JsRuntime.InvokeAsync<object>("open", [url, "_blank"]);
        });
    }

    public void OnTouchStart(TouchEventArgs e)
    {
        Catch.Exceptions(() =>
        {
            // The client rect needs updating for scrolling. I would rather do that on the onscroll event but it does not fire on this element.
            _ = UpdateBoundingRectAsync();
            var positions = e.TargetTouches.ToScreenPositions(_clientRect);
            _manipulationTracker.Restart(positions);

            _lastTouchPosition = positions.Length > 0 ? positions[0] : null; // Workaround for missing TouchEnd position

            if (OnPointerPressed(positions))
                return;
        });
    }

    public void OnTouchMove(TouchEventArgs e)
    {
        Catch.Exceptions(() =>
        {
            var positions = e.TargetTouches.ToScreenPositions(_clientRect);
            if (positions.Length > 0)
                _lastTouchPosition = positions[0]; // Workaround for missing TouchEnd position.

            if (OnPointerMoved(positions, false))
                return;


            _manipulationTracker.Manipulate(positions.ToArray(), Map.Navigator.Manipulate);
        });
    }

    public void OnTouchEnd(TouchEventArgs e)
    {
        Catch.Exceptions(() =>
        {
            var positions = e.TargetTouches.ToScreenPositions(_clientRect);

            if (positions.Length > 0)
                OnPointerReleased(positions);
            else if (_lastTouchPosition is ScreenPosition screenPosition) // Workaround for missing TouchEnd position.
                OnPointerReleased([screenPosition]);
        });
    }

    private bool GetShiftPressed() => false; // Could not get keydown/up to work. Please try to get this to work if possible. 
}
