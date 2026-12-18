// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

#pragma warning disable CS0067 // The event is never used
#pragma warning disable IDISP008 // Don't assign member with injected and created disposables
#pragma warning disable IDE0005 // Using directive is unnecessary, there are differences between contexts

using Mapsui.Layers;
using Mapsui.Manipulations;
using Mapsui.UI;
using Mapsui.Utilities;
using System;
using System.Collections.Generic;

namespace Mapsui.Rendering.Skia.Tests;

public sealed class RegressionMapControl : IMapControl
{
    private Map _map;

    // Override this in LocalRendererConfig.cs (git-ignored) to switch to a different renderer locally.
    public static Func<IMapRenderer> CreateRenderer { get; set; } = () => new MapRenderer();

    public RegressionMapControl(IMapRenderer? mapRenderer = null)
    {
        Renderer = mapRenderer ?? CreateRenderer();
        _map = new();
    }

    public double UnSnapRotationDegrees { get; set; }
    public double ReSnapRotationDegrees { get; set; }
    public IMapRenderer Renderer { get; }
    public float? GetPixelDensity() => 1f;
    public double ScreenWidth { get; private set; }
    public double ScreenHeight { get; private set; }

    public Map Map
    {
        get => _map;
        set
        {
            _map = value ?? throw new ArgumentNullException();
            _map.Navigator.SetSize(ScreenWidth, ScreenHeight);
        }
    }

    public event EventHandler<MapInfoEventArgs>? Info;
    public event EventHandler? ViewportInitialized;

    public void RefreshGraphics()
    {
        throw new NotImplementedException();
    }

    public void InvalidateCanvas() { }

    public void RefreshData(ChangeType changeType = ChangeType.Discrete)
    {
        throw new NotImplementedException();
    }

    public void Refresh(ChangeType changeType = ChangeType.Discrete)
    {
        throw new NotImplementedException();
    }

    public void Unsubscribe()
    {
        throw new NotImplementedException();
    }

    public void OpenInBrowser(string url)
    {
        throw new NotImplementedException();
    }

    public MapInfo GetMapInfo(ScreenPosition screenPosition, int margin = 0)
    {
        throw new NotImplementedException();
    }

    public byte[] GetSnapshot(IEnumerable<ILayer>? layers = null, RenderFormat renderFormat = RenderFormat.Png, int quality = 100)
    {
        throw new NotImplementedException();
    }

    public void SetSize(int screenWidth, int screenHeight)
    {
        ScreenWidth = screenWidth;
        ScreenHeight = screenHeight;
    }

    // Like the real map controls, dispose the map. Without this every sample's map kept fetching after its
    // test, and an animated sample such as GpsTrackSample kept requesting tiles during all later tests.
    public void Dispose()
    {
#pragma warning disable IDISP007 // The control owns its map, as MapControl does.
        _map.Dispose();
#pragma warning restore IDISP007
    }

    public MapInfo GetMapInfo(ScreenPosition screenPosition, IEnumerable<ILayer> layers)
    {
        throw new NotImplementedException();
    }
}
