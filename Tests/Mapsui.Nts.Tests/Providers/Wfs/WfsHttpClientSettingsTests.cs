// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Mapsui.Fetcher;
using Mapsui.Providers.Wfs.Utilities;
using NUnit.Framework;

namespace Mapsui.Nts.Tests.Providers.Wfs;

// HttpClientSettings.HttpClient is process-wide, so these tests must not run alongside other tests.
[TestFixture]
[NonParallelizable]
public class WfsHttpClientSettingsTests
{
    private static readonly byte[] _content = [1, 2, 3, 4, 5];

    [TearDown]
    public void TearDown()
    {
        HttpClientSettings.HttpClient = null;
    }

    [Test]
    public async Task HttpClientUtilUsesTheAppClientAsync()
    {
        // Arrange
        using var handler = new RecordingHandler(_content);
        using var httpClient = new HttpClient(handler, disposeHandler: false);
        HttpClientSettings.HttpClient = httpClient;
        var httpClientUtil = new HttpClientUtil { Url = "https://example.com/wfs", PostData = [42] };
        httpClientUtil.AddHeader("X-Test", "value", persistent: true);

        // Act
        using var stream = await httpClientUtil.GetDataStreamAsync();

        // Assert
        Assert.That(stream, Is.Not.Null);
        using var memoryStream = new MemoryStream();
        await stream!.CopyToAsync(memoryStream);
        Assert.That(memoryStream.ToArray(), Is.EqualTo(_content));
        Assert.That(handler.Requests, Has.Count.EqualTo(1));
        var (method, url, testHeader) = handler.Requests.Single();
        Assert.That(method, Is.EqualTo(HttpMethod.Post));
        Assert.That(url, Is.EqualTo("https://example.com/wfs"));
        Assert.That(testHeader, Is.EqualTo("value"));
    }

    private sealed class RecordingHandler(byte[] content) : HttpMessageHandler
    {
        public ConcurrentQueue<(HttpMethod Method, string Url, string? TestHeader)> Requests { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var testHeader = request.Headers.TryGetValues("X-Test", out var values) ? string.Join(",", values) : null;
            Requests.Enqueue((request.Method, request.RequestUri!.ToString(), testHeader));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(content) });
        }
    }
}
