using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Mapsui.Extensions;
using Mapsui.Manipulations;
using Mapsui.Rendering;
using Mapsui.UI.Avalonia.Extensions;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;

namespace Mapsui.UI.Avalonia;

public partial class MapControl : UserControl, IMapControl, IDisposable
{
    private MapsuiCustomDrawOperation? _drawOperation;
    private double _mouseWheelPos = 0.0;
    private readonly ConcurrentDictionary<long, PointerRecording> _positions = new();
    private long _nextPressOrder;
    private bool _shiftPressed;
    private readonly ManipulationTracker _manipulationTracker = new();

    public MapControl()
    {
        Initialized += MapControlInitialized;

        // Pointer events
        PointerPressed += MapControl_PointerPressed;
        PointerReleased += MapControl_PointerReleased;
        PointerMoved += MapControl_PointerMoved;
        PointerExited += MapControl_PointerExited;
        PointerCaptureLost += MapControl_PointerCaptureLost;
        PointerWheelChanged += MapControl_PointerWheelChanged;

        // Needed to track the state of _shiftPressed because DoubleTapped does not have KeyModifiers.
        KeyDown += (s, e) => _shiftPressed = GetShiftPressed(e.KeyModifiers);
        KeyUp += (s, e) => _shiftPressed = GetShiftPressed(e.KeyModifiers);

        ClipToBounds = true;

        SharedConstructor();
    }

    public void InvalidateCanvas()
    {
        RunOnUIThread(InvalidateVisual);
    }

    public static readonly DirectProperty<MapControl, Map> MapProperty =
        AvaloniaProperty.RegisterDirect<MapControl, Map>(nameof(Map), o => o.Map, (o, v) => o.Map = v);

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

    /// <summary> Clears the Touch State. Should only be called if the touch state seems out of sync 
    /// in a certain situation.</summary>

    // Todo: Figure out if we need to clear the entire state, or only remove a specific pointer.
    public void ClearTouchState() => _positions.Clear();

    private static bool GetShiftPressed(KeyModifiers keyModifiers)
        => (keyModifiers & KeyModifiers.Shift) == KeyModifiers.Shift;

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        switch (e.Property.Name)
        {
            case nameof(Bounds):
                SharedOnSizeChanged(Bounds.Width, Bounds.Height);
                break;
        }
    }

    private void MapControl_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsHovering(e))
            return;

        var position = e.GetPosition(this).ToScreenPosition();
        _positions[e.Pointer.Id] = new PointerRecording(position, _nextPressOrder++);
        var positions = GetScreenPositions();

        if (positions.Length == 1) // Not sure if this check is necessary.
            _manipulationTracker.Restart(positions);

        if (OnPointerPressed(positions))
            return;

        e.Pointer.Capture(this);
    }

    private void MapControl_PointerMoved(object? sender, PointerEventArgs e)
    {
        var isHovering = IsHovering(e);

        var position = e.GetPosition(this).ToScreenPosition();
        if (isHovering)
        {
            if (OnPointerMoved([position], isHovering))
                return;
        }
        else
        {
            var pressOrder = _positions.TryGetValue(e.Pointer.Id, out var previous) ? previous.PressOrder : _nextPressOrder++;
            _positions[e.Pointer.Id] = new PointerRecording(position, pressOrder);
            var positions = GetScreenPositions();
            if (OnPointerMoved(positions, isHovering))
                return;
            _manipulationTracker.Manipulate(positions, Map.Navigator.Manipulate);
        }
    }

    private void MapControl_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _positions.TryRemove(e.Pointer.Id, out _);
        var position = e.GetPosition(this).ToScreenPosition();

        OnPointerReleased([position]);

        e.Pointer.Capture(null);
    }

    private ScreenPosition[] GetScreenPositions()
    {
        // Sorted explicitly because the enumeration order of a ConcurrentDictionary is not defined. The
        // ManipulationTracker derives the rotation from the first two positions, so if two fingers swapped places
        // between events the map would rotate 180 degrees. This happened on iOS with UIEvent.AllTouches, see #2738.
        return _positions.Values.OrderBy(p => p.PressOrder).Select(p => p.ScreenPosition).ToArray();
    }

    private bool IsHovering(PointerEventArgs e)
    {
        return e.Pointer.Type == PointerType.Mouse && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
    }

    private void MapControl_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var pos = e.GetPosition(this).ToScreenPosition();

        if (Map.Navigator.MouseWheelAnimation.UseContinuousMouseWheelZoom)
        {
            // Use the actual delta magnitude so trackpad gesture velocity influences zoom speed.
            // Delta.Y > 0 means scroll up (zoom in) → resolution decreases, hence the negative sign.
            var stepSize = Map.Navigator.MouseWheelAnimation.ContinuousMouseWheelZoomStepSize;
            var scaleFactor = Math.Pow(2, e.Delta.Y * -stepSize);
            Map.Navigator.MouseWheelZoomContinuous(scaleFactor, pos);
            return;
        }

        // In Avalonia the touchpad can trigger the mouse wheel event. In that case there are more events and the Delta.Y is a double value,
        // which is usually smaller than 1.0. In the code below the deltas are accumulated until they are larger than 1.0. Only then
        // MouseWheelZoom is called. This prevents trackpad from triggering dozens of full zoom-level jumps per gesture.
        _mouseWheelPos += e.Delta.Y;
        if (Math.Abs(_mouseWheelPos) < 1.0) return;
        int delta = Math.Sign(_mouseWheelPos);
        _mouseWheelPos -= delta;
        // Todo: Consider clamping _mouseWheelPos to ±1 here to prevent runaway accumulation
        // when Delta.Y > 1 (e.g. fast prolonged scrolling). Not yet confirmed to be necessary.

        Map.Navigator.MouseWheelZoom(delta, pos);
    }

    private void MapControl_PointerExited(object? sender, PointerEventArgs e)
    {
        ClearTouchState();
    }

    private void MapControl_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        ClearTouchState();
    }

    public override void Render(DrawingContext context)
    {
        _drawOperation ??= new MapsuiCustomDrawOperation(new Rect(0, 0, Bounds.Width, Bounds.Height), _renderController, ctx => Map.RenderService.GpuContext = ctx);
        _drawOperation.Bounds = new Rect(0, 0, Bounds.Width, Bounds.Height);
        // Read here, on the UI thread: the draw operation runs on the render thread, which may not walk the visual tree.
        _drawOperation.PixelDensity = GetPixelDensity();
        context.Custom(_drawOperation);
    }

    private void MapControlInitialized(object? s, EventArgs e)
    {
        SharedOnSizeChanged(Bounds.Width, Bounds.Height);
    }

    private static void RunOnUIThread(Action action)
    {
        // Directly, not through the thread pool: a full pool would hold up the frames.
        Dispatcher.UIThread.Post(() => Catch.Exceptions(action));
    }

    public void OpenInBrowser(string url)
    {
        Catch.TaskRun(() =>
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? url : "open",
                Arguments = RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? $"-e {url}" : "",
                CreateNoWindow = true,
                UseShellExecute = !RuntimeInformation.IsOSPlatform(OSPlatform.OSX)
            });
        });
    }

    public float? GetPixelDensity()
    {
        // VisualRoot no longer exposes RenderScaling in Avalonia 12; use TopLevel instead.
        return (float?)TopLevel.GetTopLevel(this)?.RenderScaling;
    }

    private sealed class MapsuiCustomDrawOperation(Rect bounds, RenderController? renderController, Action<object?> setGpuContext) : ICustomDrawOperation
    {
        private readonly RenderController? _renderController = renderController;

        public void Dispose()
        {
            // No-op
        }

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature == null)
                return;
            using var lease = leaseFeature.Lease();
            // Keep the GPU context current so the renderer can create GPU-backed surfaces.
            setGpuContext(lease.GrContext);
            var canvas = lease.SkCanvas;
            canvas.Save();
            _renderController?.RenderToScaledCanvas(canvas, PixelDensity);
            canvas.Restore();
        }

        public Rect Bounds { get; set; } = bounds;

        public float? PixelDensity { get; set; }

        public bool HitTest(Point p)
        {
            return true;
        }

        public bool Equals(ICustomDrawOperation? other)
        {
            return false;
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _drawOperation?.Dispose();
            Map?.Dispose();
        }

        SharedDispose(disposing);
    }

    public virtual void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    private bool GetShiftPressed() => _shiftPressed;

    private record struct PointerRecording(ScreenPosition ScreenPosition, long PressOrder);
}
