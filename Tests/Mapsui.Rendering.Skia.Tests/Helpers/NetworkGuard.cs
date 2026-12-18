// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Mapsui.Rendering.Skia.Tests.Helpers;

/// <summary>
/// Stops the tests from reaching outside servers. Every request that is not served from a test cache is
/// refused at once and remembered, so a test can fail with the URL instead of waiting for a server.
/// </summary>
/// <remarks>
/// It works through <see cref="HttpClient.DefaultProxy"/>, which every <see cref="HttpClient"/> in the
/// process uses unless its handler sets its own proxy: Mapsui's providers, BruTile's tile fetches, clients
/// that samples create and third-party packages alike. Requests go to a local listener that answers each
/// one with 403. Set the environment variable <see cref="EnvironmentVariable"/> to <c>allow</c> to reach
/// the real servers, for example to record new responses into the test cache.
/// </remarks>
internal static class NetworkGuard
{
    public const string EnvironmentVariable = "MAPSUI_TEST_NETWORK";

    private static readonly ConcurrentQueue<string> _blockedRequests = new();
    private static readonly object _lock = new();
    private static TcpListener? _listener;
    private static IWebProxy? _originalProxy;
    private static bool _isInstalled;

    public static bool IsNetworkAllowed =>
        string.Equals(Environment.GetEnvironmentVariable(EnvironmentVariable), "allow", StringComparison.OrdinalIgnoreCase);

    public static void Install()
    {
        if (IsNetworkAllowed)
            return;

        lock (_lock)
        {
            if (_isInstalled)
                return;

            if (_listener == null)
            {
                _listener = new TcpListener(IPAddress.Loopback, 0);
                _listener.Start();
                _ = Task.Run(() => RefuseConnectionsAsync(_listener));
            }

            var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _originalProxy = HttpClient.DefaultProxy;
            HttpClient.DefaultProxy = new BlockingProxy(new Uri($"http://127.0.0.1:{port}/"));
            _isInstalled = true;
        }
    }

    /// <summary>
    /// Lets requests through again. Clients that already sent a request keep the proxy they started with.
    /// </summary>
    public static void Uninstall()
    {
        lock (_lock)
        {
            if (!_isInstalled)
                return;

            HttpClient.DefaultProxy = _originalProxy ?? HttpClient.DefaultProxy;
            _isInstalled = false;
        }
    }

    /// <summary>Returns the requests blocked since the previous call, and forgets them.</summary>
    public static IReadOnlyList<string> TakeBlockedRequests()
    {
        var result = new List<string>();
        while (_blockedRequests.TryDequeue(out var url))
            result.Add(url);
        return result;
    }

    public static string FormatBlockedRequests(IEnumerable<string> urls) =>
        string.Join("\n", urls.Distinct().Select(u => "  " + Shorten(u)));

    // Long WMS and WFS URLs would bury the test output. The host and path identify the request well enough;
    // the full URL is in the log line of the provider that made it.
    private static string Shorten(string url) => url.Length <= 300 ? url : url[..300] + "...";

    // One connection at a time is enough: each is answered within milliseconds, and a client that stops
    // sending is given up on after a second.
    private static async Task RefuseConnectionsAsync(TcpListener listener)
    {
        while (true)
        {
            try
            {
                using var client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(1));
#pragma warning disable IDISP004 // The stream belongs to the client, which the using above disposes.
                await RefuseAsync(client.GetStream(), cancellation.Token).ConfigureAwait(false);
#pragma warning restore IDISP004
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (Exception)
            {
                // The client gave up first. The request is already recorded by the proxy.
            }
        }
    }

    private static async Task RefuseAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        // Read the request head first: answering before the client has finished sending can make it see a
        // reset connection instead of the 403.
        var buffer = new byte[4096];
        var received = new StringBuilder();
        while (!received.ToString().Contains("\r\n\r\n", StringComparison.Ordinal) && received.Length < 64 * 1024)
        {
            var count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
            if (count == 0)
                return;
            received.Append(Encoding.ASCII.GetString(buffer, 0, count));
        }

        var response = Encoding.ASCII.GetBytes(
            "HTTP/1.1 403 Blocked by the Mapsui test network guard\r\n" +
            "Content-Length: 0\r\n" +
            "Connection: close\r\n\r\n");
        await stream.WriteAsync(response, cancellationToken).ConfigureAwait(false);
    }

    private sealed class BlockingProxy(Uri listenerUri) : IWebProxy
    {
        public ICredentials? Credentials { get; set; }

        // Called with the full request URL, also for HTTPS, so this is where the request is recorded.
        // It must not throw: the .NET HTTP stack ignores an exception here and connects directly.
        public Uri GetProxy(Uri destination)
        {
            _blockedRequests.Enqueue(destination.ToString());
            return listenerUri;
        }

        public bool IsBypassed(Uri host) => host.IsLoopback;
    }
}
