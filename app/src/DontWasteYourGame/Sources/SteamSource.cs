using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Sources;

/// <summary>Giochi di Steam a pagamento scontati del 100%, letti dalla ricerca del negozio.</summary>
public sealed class SteamSource : IGameSource
{
    // category1=998 limita la ricerca ai giochi, escludendo DLC e pacchetti.
    private const string SearchUrl =
        "https://store.steampowered.com/search/results/?query&start=0&count=50" +
        "&maxprice=free&specials=1&category1=998&infinite=1&cc=IT&l=italian";

    // Orari in UTC e pagine per adulti senza richiesta dell'età.
    private const string Cookies = "timezoneOffset=0,0; birthtime=0; wants_mature_content=1";

    private static readonly Regex Row = new(
        "<a href=\"https://store\\.steampowered\\.com/app/.*?</a>", RegexOptions.Singleline);
    private static readonly Regex EndDate = new(
        @"get it before (?<day>\d{1,2}) (?<month>[A-Z][a-z]{2}) @ (?<time>\d{1,2}:\d{2}[ap]m)");

    public string Name => Launchers.Steam;
    public bool IsOfficial => true;

    public async Task<IReadOnlyList<FreeGame>> GetFreeGamesAsync(DateTimeOffset now)
    {
        var html = JsonValue.Parse(await Web.DownloadAsync(SearchUrl, Cookies))["results_html"].Text
                   ?? throw new InvalidDataException("La ricerca di Steam ha un formato sconosciuto");
        return await Task.WhenAll(ParseSearch(html).Select(game => AddPageDetailsAsync(game, now)));
    }

    public static IReadOnlyList<FreeGame> ParseSearch(string html) =>
        Row.Matches(html).Cast<Match>()
            .Select(match => match.Value)
            // La ricerca include anche sconti parziali: contano solo quelli al 100%.
            .Where(row => row.Contains("data-discount=\"100\""))
            .Select(row => new FreeGame
            {
                Title = Find(row, "class=\"title\">([^<]+)<") ?? "Gioco senza nome",
                Launcher = Launchers.Steam,
                Url = Find(row, "<a href=\"([^\"?]+)")!,
                ImageUrl = Find(row, "<img src=\"([^\"]+)\""),
                OriginalPrice = Find(row, "discount_original_price\">([^<]+)<"),
            })
            .ToList();

    /// <summary>Legge "Free to keep when you get it before 20 Dec @ 4:00pm" (in UTC, senza anno).</summary>
    public static DateTimeOffset? ParseEndDate(string html, DateTimeOffset now)
    {
        var match = EndDate.Match(html);
        if (!match.Success) return null;

        var end = ParseWithYear(match, now.UtcDateTime.Year);
        return end < now.AddDays(-1) ? ParseWithYear(match, now.UtcDateTime.Year + 1) : end;
    }

    /// <summary>La ricerca dà solo miniature: la copertina grande è nella pagina del gioco.</summary>
    public static string? ParseLargeImage(string html) => Find(html, "<meta property=\"og:image\" content=\"([^\"]+)\"");

    private static DateTimeOffset? ParseWithYear(Match match, int year)
    {
        var text = $"{match.Groups["day"].Value} {match.Groups["month"].Value} {year} {match.Groups["time"].Value}";
        return DateTimeOffset.TryParseExact(
            text, "d MMM yyyy h:mmtt", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
            ? date
            : null;
    }

    private static async Task<FreeGame> AddPageDetailsAsync(FreeGame game, DateTimeOffset now)
    {
        try
        {
            var page = await Web.DownloadAsync(game.Url + "?l=english&cc=IT", Cookies);
            return game with { EndsAt = ParseEndDate(page, now), ImageUrl = ParseLargeImage(page) ?? game.ImageUrl };
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException)
        {
            // Meglio mostrare il gioco senza scadenza che perderlo.
            return game;
        }
    }

    private static string? Find(string text, string pattern)
    {
        var match = Regex.Match(text, pattern);
        return match.Success ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;
    }
}
