// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using BruTile;
using BruTile.Predefined;
using BruTile.Web;
using Mapsui.Cache;
using Mapsui.Extensions;
using Mapsui.Fetcher;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using NUnit.Framework;

namespace Mapsui.Tests.Fetcher;

// HttpClientSettings.HttpClient is process-wide, so these tests must not run alongside other tests.
[TestFixture]
[NonParallelizable]
public class HttpClientSettingsTests
{
    private static readonly byte[] _content = [1, 2, 3, 4, 5];

    [TearDown]
    public void TearDown()
    {
        HttpClientSettings.HttpClient = null;
    }

    [Test]
    public async Task GetCachedBytesAsyncUsesTheAppClientAsync()
    {
        // Arrange
        using var handler = new RecordingHandler(_content);
        using var httpClient = CreateClient(handler);
        HttpClientSettings.HttpClient = httpClient;

        // Act
        var bytes = await ((IUrlPersistentCache?)null).GetCachedBytesAsync("https://example.com/capabilities.xml");

        // Assert
        Assert.That(bytes, Is.EqualTo(_content));
        Assert.That(handler.RequestedUrls, Is.EquivalentTo(new[] { "https://example.com/capabilities.xml" }));
    }

    [Test]
    public async Task ImageFetcherUsesTheAppClientAsync()
    {
        // Arrange
        using var handler = new RecordingHandler(_content);
        using var httpClient = CreateClient(handler);
        HttpClientSettings.HttpClient = httpClient;

        // Act
        var bytes = await ImageFetcher.FetchBytesFromImageSourceAsync("https://example.com/image.png");

        // Assert
        Assert.That(bytes, Is.EqualTo(_content));
        Assert.That(handler.RequestedUrls, Is.EquivalentTo(new[] { "https://example.com/image.png" }));
    }

    [Test]
    public async Task TileLayerUsesTheAppClientAsync()
    {
        // Arrange
        using var handler = new RecordingHandler(_content);
        using var httpClient = CreateClient(handler);
        HttpClientSettings.HttpClient = httpClient;
        using var tileLayer = new TileLayer(new HttpTileSource(new GlobalSphericalMercator(), "https://example.com/{z}/{x}/{y}.png"));

        // Act
        await FetchTileAsync(tileLayer);

        // Assert
        Assert.That(handler.RequestedUrls, Is.EquivalentTo(new[] { "https://example.com/0/0/0.png" }));
    }

    [Test]
    public async Task TileLayerPrefersTheClientPassedToItAsync()
    {
        // Arrange
        using var appHandler = new RecordingHandler(_content);
        using var appClient = CreateClient(appHandler);
        HttpClientSettings.HttpClient = appClient;
        using var layerHandler = new RecordingHandler(_content);
        using var layerClient = CreateClient(layerHandler);
        using var tileLayer = new TileLayer(new HttpTileSource(new GlobalSphericalMercator(), "https://example.com/{z}/{x}/{y}.png"),
            httpClient: layerClient);

        // Act
        await FetchTileAsync(tileLayer);

        // Assert
        Assert.That(layerHandler.RequestedUrls, Has.Count.EqualTo(1));
        Assert.That(appHandler.RequestedUrls, Is.Empty);
    }

    [Test]
    public async Task MapsuiDoesNotDisposeTheAppClientAsync()
    {
        // Arrange
        using var handler = new RecordingHandler(_content);
        using var httpClient = CreateClient(handler);
        HttpClientSettings.HttpClient = httpClient;
        using (var tileLayer = new TileLayer(new HttpTileSource(new GlobalSphericalMercator(), "https://example.com/{z}/{x}/{y}.png")))
        {
            await FetchTileAsync(tileLayer);
        }

        // Act: the layer has been disposed; the client must still work.
        var bytes = await ((IUrlPersistentCache?)null).GetCachedBytesAsync("https://example.com/after-dispose");

        // Assert
        Assert.That(bytes, Is.EqualTo(_content));
    }

    // BruTile refuses tile requests without a User-Agent, so an app's client needs one.
    private static HttpClient CreateClient(HttpMessageHandler handler)
    {
        var httpClient = new HttpClient(handler, disposeHandler: false);
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mapsui.Tests");
        return httpClient;
    }

    // The tile fetch itself is private; the public route goes through the fetch scheduling of the map.
    private static async Task FetchTileAsync(TileLayer tileLayer)
    {
        var toFeatureAsync = typeof(TileLayer).GetMethod("ToFeatureAsync", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new InvalidOperationException("TileLayer.ToFeatureAsync not found");
        var tileInfo = new TileInfo { Index = new TileIndex(0, 0, 0), Extent = new Extent(0, 0, 1, 1) };
        await (Task<IFeature?>)toFeatureAsync.Invoke(tileLayer, [tileInfo])!;
    }

    private sealed class RecordingHandler(byte[] content) : HttpMessageHandler
    {
        public ConcurrentQueue<string> RequestedUrls { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUrls.Enqueue(request.RequestUri!.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
        }
    }
}
