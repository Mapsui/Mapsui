---
title: Custom Layer Renderer
description: How to implement a custom layer renderer that gives you full control over how an entire layer is drawn onto the canvas.
---

# Custom Layer Renderer

Gives you complete control over how an entire layer is drawn. You receive the canvas, viewport, and layer — draw whatever you want. All coordinate transforms are your responsibility.

## Quick start

**1. Set `CustomLayerRendererName` on the layer:**
```csharp
var layer = new MemoryLayer("My Layer")
{
    Features = ...,
    CustomLayerRendererName = "my-layer-renderer"
};
```

**2. Register your rendering function:**
```csharp
MapRenderer.RegisterLayerRenderer("my-layer-renderer", Render);
```

**3. Implement the function:**
```csharp
void Render(SKCanvas canvas, Viewport viewport, ILayer layer, RenderService renderService)
{
    foreach (var feature in layer.GetFeatures(viewport.ToExtent(), viewport.Resolution))
    {
        var point = ((PointFeature)feature).Point;
        var (sx, sy) = viewport.WorldToScreenXY(point.X, point.Y);
        using var paint = new SKPaint { Color = SKColors.Purple, IsAntialias = true };
        canvas.DrawCircle((float)sx, (float)sy, 8f, paint);
    }
}
```

## Sample

See the [CustomLayerRenderer sample](https://mapsui.com/v5/samples/#/CustomLayerRenderer/CustomLayerRenderer) for a working example.

## Additional notes

- You can reuse `PointStyleRenderer.DrawPointStyle(...)` inside your layer renderer to get the same transform behaviour as the [Custom Point Style Renderer](custom-point-style-renderer.md).
- Any layer `Style` set on the layer is ignored by the custom renderer — your function is called instead. Set it to `null` or a placeholder.
- If you use the experimental renderer, also register with `Mapsui.Experimental.Rendering.Skia.MapRenderer.RegisterLayerRenderer(...)`.
- If your renderer draws to an offscreen image first, size that image with `renderService.PixelDensity` (device pixels per device-independent unit), so it is not stretched on high-density displays. Do not derive the scale from `canvas.TotalMatrix`: on some platforms, such as Uno, the display scale is applied after your drawing and is not in the matrix. The value describes the display: it is 1 until the first frame, and rendering to a bitmap with `RenderToBitmapStream` does not change it.
