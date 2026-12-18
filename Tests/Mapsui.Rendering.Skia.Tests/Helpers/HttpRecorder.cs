// Copyright (c) The Mapsui authors.
// The Mapsui authors licensed this file under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Mapsui.Fetcher;

namespace Mapsui.Rendering.Skia.Tests.Helpers;

/// <summary>
/// Serves the HTTP requests of the tests from recordings in the repository, through
/// <see cref="HttpClientSettings.HttpClient"/>. A request that is not recorded fails at once and is remembered,
/// so a test can fail with the URL instead of reaching an outside server.
/// </summary>
/// <remarks>
/// <para>
/// The environment variable <see cref="EnvironmentVariable"/> selects the mode: unset or <c>replay</c> serves
/// recordings only; <c>record</c> sends unrecorded requests to the real server and stores the answers; <c>live</c>
/// sends every request to the real server and stores nothing.
/// </para>
/// <para>
/// Recordings live in <c>Resources/HttpRecordings</c> of this project: one index file per recording (a sample)
/// in <c>Index</c>, mapping each request to a response file in <c>Responses</c>. Response files are named by the
/// hash of their content, so a response that several samples share is stored once. Recording a sample replaces
/// its index, so entries that it no longer requests disappear.
/// </para>
/// </remarks>
internal static class HttpRecorder
{
    public const string EnvironmentVariable = "MAPSUI_TEST_NETWORK";

    private static readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };
    private static readonly ConcurrentQueue<string> _misses = new();
    private static readonly object _lock = new();
    private static readonly string _recordingsFolder = FindRecordingsFolder();
    private static Dictionary<string, RecordedResponse> _entries = [];
    private static string? _recordingName;
    private static HttpClient? _httpClient;

    public static HttpTestMode Mode { get; } = ReadMode();

    private static string IndexFolder => Path.Combine(_recordingsFolder, "Index");
    private static string ResponsesFolder => Path.Combine(_recordingsFolder, "Responses");

    /// <summary>Makes Mapsui send its requests through the recorder.</summary>
    public static void Install()
    {
        lock (_lock)
        {
            if (_httpClient != null)
                return;

#pragma warning disable IDISP001, IDISP003 // The client disposes the handlers; it is only created when there is none.
            var innerHandler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All };
            _httpClient = new HttpClient(new RecordingHandler(innerHandler));
#pragma warning restore IDISP001
            // BruTile refuses tile requests when the client has no User-Agent.
            _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mapsui.Rendering.Skia.Tests");
            HttpClientSettings.HttpClient = _httpClient;
        }
    }

    public static void Uninstall()
    {
        lock (_lock)
        {
            if (HttpClientSettings.HttpClient == _httpClient)
                HttpClientSettings.HttpClient = null;
            _httpClient?.Dispose();
            _httpClient = null;
        }
    }

    /// <summary>
    /// Starts serving the recording with this name. In record mode its earlier entries are dropped, so the
    /// recording ends up with exactly the requests made until <see cref="End"/>.
    /// </summary>
    public static void Begin(string name)
    {
        lock (_lock)
        {
            _recordingName = name;
            _entries = Mode == HttpTestMode.Record ? [] : ReadIndex(name);
        }

        _ = TakeMisses();
    }

    /// <summary>Ends the current recording. In record mode this writes its index.</summary>
    public static void End()
    {
        lock (_lock)
        {
            if (Mode == HttpTestMode.Record && _recordingName != null)
                WriteIndex(_recordingName, _entries);
            _recordingName = null;
            _entries = [];
        }
    }

    /// <summary>Returns the requests that had no recording since the previous call, and forgets them.</summary>
    public static IReadOnlyList<string> TakeMisses()
    {
        var result = new List<string>();
        while (_misses.TryDequeue(out var key))
            result.Add(key);
        return result;
    }

    /// <summary>Adds a response to the current recording, as if it had been recorded from the server.</summary>
    public static void Add(string key, HttpStatusCode statusCode, string? contentType, byte[] content)
    {
        var fileName = WriteResponse(content, contentType);
        lock (_lock)
        {
            _entries[key] = new RecordedResponse { Status = (int)statusCode, ContentType = contentType, File = fileName };
        }
    }

    /// <summary>
    /// The key a request is recorded under: method, URL and a hash of the body. API keys and rotating
    /// subdomains are taken out, so no secret ends up in the repository and every subdomain finds the same
    /// recording.
    /// </summary>
    public static string GetKey(string method, Uri uri, byte[]? body)
    {
        var key = method.ToUpperInvariant() + " " + NormalizeUrl(uri);
        if (body is { Length: > 0 })
            key += " body-sha256:" + Convert.ToHexStringLower(SHA256.HashData(body))[..16];
        return key;
    }

    private static readonly string[] _secretParameters = ["key", "apikey", "api_key", "token", "access_token"];

    // Bing serves the same tiles from t0 to t7 and ecn.t0 to ecn.t7.
    private static readonly Regex _rotatingSubdomain = new(@"^(ecn\.)?t\d\.tiles\.virtualearth\.net$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string NormalizeUrl(Uri uri)
    {
        var builder = new UriBuilder(uri);
        if (_rotatingSubdomain.IsMatch(builder.Host))
            builder.Host = _rotatingSubdomain.Replace(builder.Host, "$1t0.tiles.virtualearth.net");

        if (builder.Query.Length > 1)
        {
            var parameters = builder.Query[1..].Split('&')
                .Where(p => !_secretParameters.Contains(p.Split('=')[0], StringComparer.OrdinalIgnoreCase));
            builder.Query = string.Join("&", parameters);
        }

        // UriBuilder adds the default port; leave it out again so the key reads like the URL.
        builder.Port = -1;
        return builder.Uri.AbsoluteUri;
    }

    private static async Task<HttpResponseMessage?> FindAsync(string key, CancellationToken cancellationToken)
    {
        RecordedResponse? recorded;
        lock (_lock)
        {
            _entries.TryGetValue(key, out recorded);
        }

        if (recorded == null)
            return null;

        var content = new ByteArrayContent(await System.IO.File.ReadAllBytesAsync(
            Path.Combine(ResponsesFolder, recorded.File), cancellationToken).ConfigureAwait(false));
        if (recorded.ContentType != null)
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(recorded.ContentType);
        return new HttpResponseMessage((HttpStatusCode)recorded.Status) { Content = content };
    }

    private static string WriteResponse(byte[] content, string? contentType)
    {
        var fileName = Convert.ToHexStringLower(SHA256.HashData(content))[..32] + GetExtension(content, contentType);
        var path = Path.Combine(ResponsesFolder, fileName);
        if (!System.IO.File.Exists(path))
        {
            Directory.CreateDirectory(ResponsesFolder);
            System.IO.File.WriteAllBytes(path, content);
        }

        return fileName;
    }

    // Only to make the files easy to open; replay does not depend on it.
    private static string GetExtension(byte[] content, string? contentType)
    {
        var mediaType = contentType?.Split(';')[0].Trim().ToLowerInvariant() ?? "";
        return mediaType switch
        {
            "image/png" => ".png",
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "image/svg+xml" => ".svg",
            "application/json" or "text/json" => ".json",
            _ when mediaType.Contains("xml", StringComparison.Ordinal) => ".xml",
            _ when mediaType.Contains("json", StringComparison.Ordinal) => ".json",
            _ => SniffExtension(content),
        };
    }

    public static string? SniffContentType(byte[] content)
    {
        if (content.Length >= 4 && content[0] == 0x89 && content[1] == 'P' && content[2] == 'N' && content[3] == 'G')
            return "image/png";
        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
            return "image/jpeg";
        if (content.Length >= 3 && content[0] == 'G' && content[1] == 'I' && content[2] == 'F')
            return "image/gif";
        var start = Encoding.UTF8.GetString(content, 0, Math.Min(content.Length, 64)).TrimStart('﻿', ' ', '\r', '\n', '\t');
        if (start.StartsWith('<'))
            return "text/xml";
        if (start.StartsWith('{') || start.StartsWith('['))
            return "application/json";
        return null;
    }

    private static string SniffExtension(byte[] content) => SniffContentType(content) switch
    {
        "image/png" => ".png",
        "image/jpeg" => ".jpg",
        "image/gif" => ".gif",
        "text/xml" => ".xml",
        "application/json" => ".json",
        _ => ".bin",
    };

    private static Dictionary<string, RecordedResponse> ReadIndex(string name)
    {
        var path = Path.Combine(IndexFolder, name + ".json");
        if (!System.IO.File.Exists(path))
            return [];

        var entries = JsonSerializer.Deserialize<List<RecordedResponse>>(System.IO.File.ReadAllText(path), _jsonOptions) ?? [];
        return entries.ToDictionary(e => e.Key!, e => e, StringComparer.Ordinal);
    }

    private static void WriteIndex(string name, Dictionary<string, RecordedResponse> entries)
    {
        var path = Path.Combine(IndexFolder, name + ".json");
        if (entries.Count == 0)
        {
            System.IO.File.Delete(path);
            return;
        }

        // Sorted, so that recording again gives a small diff.
        var list = entries.OrderBy(e => e.Key, StringComparer.Ordinal)
            .Select(e => new RecordedResponse { Key = e.Key, Status = e.Value.Status, ContentType = e.Value.ContentType, File = e.Value.File })
            .ToList();
        Directory.CreateDirectory(IndexFolder);
        System.IO.File.WriteAllText(path, JsonSerializer.Serialize(list, _jsonOptions).ReplaceLineEndings("\n") + "\n");
    }

    // The recordings are read from and written to the source folder, so that recording needs no copy step.
    private static string FindRecordingsFolder()
    {
        var dir = Path.GetDirectoryName(typeof(HttpRecorder).Assembly.Location);
        while (dir != null)
        {
            var candidate = Path.Combine(dir, "Tests", "Mapsui.Rendering.Skia.Tests", "Resources", "HttpRecordings");
            if (System.IO.File.Exists(Path.Combine(dir, "Mapsui.slnx")))
                return candidate;
            dir = Path.GetDirectoryName(dir);
        }

        throw new DirectoryNotFoundException("Could not find the repository root (Mapsui.slnx) above the test assembly.");
    }

    private static HttpTestMode ReadMode() => Environment.GetEnvironmentVariable(EnvironmentVariable)?.ToLowerInvariant() switch
    {
        null or "" or "replay" => HttpTestMode.Replay,
        "record" => HttpTestMode.Record,
        "live" => HttpTestMode.Live,
        var other => throw new InvalidOperationException(
            $"Unknown value '{other}' for {EnvironmentVariable}. Use replay, record or live."),
    };

    private sealed class RecordedResponse
    {
        public string? Key { get; set; }
        public int Status { get; set; }
        public string? ContentType { get; set; }
        public string File { get; set; } = "";
    }

    private sealed class RecordingHandler(HttpMessageHandler innerHandler) : DelegatingHandler(innerHandler)
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Mode == HttpTestMode.Live)
                return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

            var body = request.Content == null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            var key = GetKey(request.Method.Method, request.RequestUri!, body);

#pragma warning disable IDISP001 // Returned to the caller, who disposes it.
            var recorded = await FindAsync(key, cancellationToken).ConfigureAwait(false);
#pragma warning restore IDISP001
            if (recorded != null)
                return recorded;

            if (Mode == HttpTestMode.Replay)
            {
                _misses.Enqueue(key);
                throw new HttpRequestException($"No recording for '{key}'. Tests may not reach outside servers; " +
                    $"record the response with {EnvironmentVariable}=record.");
            }

#pragma warning disable IDISP001 // Returned to the caller, who disposes it.
            var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
#pragma warning restore IDISP001
            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
            Add(key, response.StatusCode, response.Content.Headers.ContentType?.ToString(), content);
            return response;
        }
    }
}

internal enum HttpTestMode
{
    Replay,
    Record,
    Live,
}
