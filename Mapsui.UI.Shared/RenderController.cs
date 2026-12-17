#pragma warning disable IDE0005 // Using directive is unnecessary.
using Mapsui;
using Mapsui.Extensions;
using Mapsui.Layers;
using Mapsui.Logging;
using Mapsui.Manipulations;
using Mapsui.Rendering.Skia;
using Mapsui.Styles;
using Mapsui.Utilities;
using Mapsui.Widgets;
using Mapsui.Widgets.InfoWidgets;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using static NetTopologySuite.Geometries.Utilities.GeometryMapper;
#pragma warning restore IDE0005 // Using directive is unnecessary.

namespace Mapsui.Rendering;

public sealed class RenderController : IDisposable
{
    private bool _disposed;
    // Looks unused, but the invalidate loop holds this action weakly, so this field keeps it alive.
    private readonly Action _invalidateCanvas;
    private readonly InvalidateLoop _invalidateLoop;
    private static bool _firstDraw = true;
    private readonly Stopwatch _stopwatch = new(); // Stopwatch for measuring drawing times
    // Use the explicit factory if one was configured (e.g. by SampleConfiguration.ApplyRendererConfig());
    // otherwise fall back to direct construction which triggers MapRenderer's static ctor and
    // registers the standard Skia renderer as the default factory.
    private IMapRenderer _mapRenderer = DefaultRendererFactory.IsConfigured ? DefaultRendererFactory.Create() : new MapRenderer();
    private readonly Func<Map?> _getMap;
    // Pending refresh request: null = nothing pending yet, otherwise accumulates since the last render.
    private RefreshRequest? _pendingRefresh;
    private readonly object _refreshLock = new();
    private int _updatingThreadId; // The thread that is updating the animations in Render, or 0.

    public RenderController(Func<Map?> getMap, Action InvalidateCanvas)
    {
        _getMap = getMap; // Using a callback to get the Map instead of a pointer because the Map field change later on.
        _invalidateCanvas = InvalidateCanvas;
        _invalidateLoop = InvalidateLoop.Start(_invalidateCanvas);
    }

    // Ends the invalidate loop when the MapControl is collected without being disposed.
    ~RenderController()
    {
#pragma warning disable IDISP023 // The loop has no finalizer, so it can be used here
        _invalidateLoop?.Stop();
#pragma warning restore IDISP023
    }

    public void SetMapRenderer(IMapRenderer mapRenderer) => _mapRenderer = mapRenderer;

    /// <summary>
    /// Sets up the drawable factory on the RenderService. This wires the renderer's
    /// <see cref="IMapRenderer.CreateDrawableForFeature"/> method to the
    /// <see cref="RenderService.CreateDrawable"/> delegate, enabling the fetch pipeline
    /// to create drawables without direct access to the renderer.
    /// </summary>
    /// <param name="renderService">The render service to configure.</param>
    public void SetupDrawableFactory(RenderService renderService)
    {
        renderService.CreateDrawable = _mapRenderer.CreateDrawableForFeature;
    }

    /// <summary>
    /// Delegates to the map renderer's UpdateDrawables to create pre-rendered objects.
    /// Called when layer data changes.
    /// </summary>
    public void UpdateDrawables(Viewport viewport, ILayer layer, RenderService renderService)
    {
        _mapRenderer.UpdateDrawables(viewport, layer, renderService);
    }

    /// <summary>
    /// Signals that the entire viewport needs to be redrawn on the next render cycle.
    /// </summary>
    public void RefreshGraphics()
    {
        lock (_refreshLock)
            _pendingRefresh = _pendingRefresh == null ? RefreshRequest.Full : _pendingRefresh.Accumulate(RefreshRequest.Full);
        RequestFrame();
    }

    /// <summary>
    /// Signals that only the given region needs to be redrawn.
    /// Multiple calls before the next render are accumulated.
    /// If a full refresh is already pending, the incoming request is ignored.
    /// </summary>
    /// <param name="request">The refresh request, or <see langword="null"/> to force a full refresh.</param>
    public void RefreshGraphics(RefreshRequest? request)
    {
        var incoming = request ?? RefreshRequest.Full;
        lock (_refreshLock)
            _pendingRefresh = _pendingRefresh == null ? incoming : _pendingRefresh.Accumulate(incoming);
        RequestFrame();
    }

    private void RequestFrame()
    {
        // A redraw that the update of the animations asks for is part of the frame that is being drawn.
        if (Environment.CurrentManagedThreadId != Volatile.Read(ref _updatingThreadId))
            _invalidateLoop.RequestFrame();
    }

    // Atomically take and reset the pending refresh. Returns null when nothing is pending.
    private RefreshRequest? TakePendingRefresh()
    {
        lock (_refreshLock)
        {
            var r = _pendingRefresh;
            _pendingRefresh = null;
            return r;
        }
    }

    public MemoryStream RenderToBitmapStream(Viewport viewport, IEnumerable<ILayer> layers, RenderService renderService,
        Mapsui.Styles.Color? background = null, float pixelDensity = 1, IEnumerable<IWidget>? widgets = null, RenderFormat renderFormat = RenderFormat.Png, int quality = 100)
    {
        return _mapRenderer.RenderToBitmapStream(viewport, layers, renderService, background, pixelDensity, widgets, renderFormat, quality);
    }

    public MapInfo GetMapInfo(ScreenPosition screenPosition, Viewport viewport, IEnumerable<ILayer> layers, RenderService renderService, int margin = 0)
    {
        return _mapRenderer.GetMapInfo(screenPosition, viewport, layers, renderService, margin);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _invalidateLoop.Stop();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Renders the map to the given canvas, applying the supplied pixel density scaling first.
    /// If <paramref name="pixelDensity"/> is <see langword="null"/> the view is not yet laid out;
    /// the render is skipped but the invalidation loop is still unblocked so it can retry later.
    /// </summary>
    public void Render(object canvas, float? pixelDensity) => Render(canvas, pixelDensity, pixelDensity);

    /// <summary>
    /// Renders the map to a canvas that needs no scaling here, because the platform has scaled it already or
    /// scales the drawing afterwards (Avalonia, Blazor, Uno). <paramref name="pixelDensity"/> is only passed on
    /// to the renderers through <see cref="RenderService.PixelDensity"/>; if it is <see langword="null"/> or
    /// not positive, the previous value is kept.
    /// </summary>
    public void RenderToScaledCanvas(object canvas, float? pixelDensity) => Render(canvas, 1f, pixelDensity);

    private void Render(object canvas, float? canvasScale, float? pixelDensity)
    {
        try
        {
            if (canvasScale is null)
                return;
            if (_mapRenderer is null)
                return;
            if (_getMap() is not Map map)
                return;
            if (!map.Navigator.Viewport.HasSize())
                return;

            if (_firstDraw)
            {
                _firstDraw = false;
                Logger.Log(LogLevel.Information, $"First Render cycle.");
                Logger.Log(LogLevel.Information, $"{nameof(LoggingWidget)}.{nameof(LoggingWidget.ShowLoggingInMap)} is set to '{nameof(ActiveMode)}.{LoggingWidget.ShowLoggingInMap}'.");
                Logger.Log(LogLevel.Information, $"If you need to remove it in debug mode set: {nameof(LoggingWidget)}.{nameof(LoggingWidget.ShowLoggingInMap)} = {nameof(ActiveMode)}.{ActiveMode.No}.");
            }

            // Start stopwatch before updating animations and drawing control
            _stopwatch.Restart();
            _invalidateLoop.DrawStarted();

            ((SKCanvas)canvas).Scale(canvasScale.Value, canvasScale.Value);
            if (pixelDensity is > 0)
                map.RenderService.PixelDensity = pixelDensity.Value;

            // Apply pending layer state and advance animations before taking the pending refresh, so that a
            // redraw they request is part of this frame. Requests from before this point are part of it too, so
            // forget them, otherwise the loop would draw one extra frame with nothing pending, which is a full
            // redraw. Do this before the update: a request that another thread makes during the update can be
            // about state that the update did not see, so it needs a frame of its own.
            _invalidateLoop.CancelRequest();
            Volatile.Write(ref _updatingThreadId, Environment.CurrentManagedThreadId);
            var isAnimating = UpdateAnimations(map);
            Volatile.Write(ref _updatingThreadId, 0);

            var pending = TakePendingRefresh();
            _mapRenderer.Render(canvas, map.Navigator.Viewport, map.Layers, map.Widgets, map.RenderService, map.BackColor, pending?.DirtyRect, pending?.CoordinateSpace ?? CoordinateSpace.World);

            _stopwatch.Stop();

            // If we are interested in performance measurements, we save the new drawing time
            map.Performance?.Add(_stopwatch.Elapsed.TotalMilliseconds);

            if (isAnimating)
                _invalidateLoop.RequestFrame(); // While still animating trigger another frame.
        }
        finally
        {
            // Always unblock the invalidation loop, even when rendering was skipped.
            // Without this, a skipped paint event (e.g. view not yet laid out) permanently
            // stalls the loop because it keeps waiting for the draw to finish.
            _invalidateLoop.DrawDone();
        }
    }

    /// <summary>
    /// Renders the map to the given canvas without applying any pixel density scaling.
    /// Use this overload from platforms that apply DPI scaling before providing the canvas
    /// (e.g. Avalonia), or from callers that have already scaled the canvas. Prefer
    /// <see cref="RenderToScaledCanvas"/> when the pixel density of the display is known.
    /// </summary>
    public void Render(object canvas) => Render(canvas, 1f, null);

    private static bool UpdateAnimations(Map map)
    {
        // This runs inside the platform's paint callback. An exception from an animation callback or a
        // viewport-changed handler must not take the application down with it, so log it and draw the frame.
        try
        {
            var isAnimating = false;
            if (map.UpdateAnimations()) // Update animations on the Map
                isAnimating = true;
            if (map.Navigator.UpdateAnimations()) // Update animations on the Navigator
                isAnimating = true;
            return isAnimating; // Returns true if there are active animations.
        }
        catch (Exception e)
        {
            Logger.Log(LogLevel.Error, $"Exception while updating animations: {e.Message}", e);
            return false;
        }
    }

}
