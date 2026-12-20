using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;

namespace DontWasteYourGame.Sources;

/// <summary>Scarica le pagine dei negozi.</summary>
public static class Web
{
    private static readonly HttpClient Client = CreateClient();

    public static async Task<string> DownloadAsync(string url, string? cookies = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (cookies != null) request.Headers.Add("Cookie", cookies);
        using var response = await Client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync();
    }

    private static HttpClient CreateClient()
    {
        // I cookie automatici sono spenti perché Steam riceve i suoi a mano (vedi SteamSource).
        var client = new HttpClient(new HttpClientHandler
        {
            UseCookies = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        });
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DontWasteYourGame/0.1");
        return client;
    }
}
