using System.Net.Http;
using System.Threading.Tasks;
using Mapsui.Fetcher;

namespace Mapsui.Samples.Common.Utilities;

/// <summary>
/// The client the samples use for requests they make themselves, such as WMTS capabilities. It is the app's
/// client from <see cref="HttpClientSettings.HttpClient"/> when one is set, so those requests go the same way
/// as Mapsui's own.
/// </summary>
public static class SampleHttpClient
{
    private static readonly HttpClient _defaultClient = CreateDefaultClient();

    public static HttpClient Client => HttpClientSettings.HttpClient ?? _defaultClient;

    public static Task<byte[]> GetBytesAsync(string url) => Client.GetByteArrayAsync(url);

    private static HttpClient CreateDefaultClient()
    {
        var httpClient = new HttpClient();
        httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mapsui.Samples");
        return httpClient;
    }
}
