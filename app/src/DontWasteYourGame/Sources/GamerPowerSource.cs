using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Sources;

/// <summary>Raccolta di GamerPower.com: copre GOG, itch.io e gli altri launcher senza un elenco proprio.</summary>
public sealed class GamerPowerSource : IGameSource
{
    private const string ListUrl = "https://www.gamerpower.com/api/giveaways?platform=pc&type=game";

    /// <summary>Senza scadenza dichiarata si mostra solo ciò che è recente: il resto è gratis da mesi.</summary>
    private static readonly TimeSpan MaxAgeWithoutEnd = TimeSpan.FromDays(7);

    // Esempio: "Circle Empires (GOG) Giveaway" oppure "Dwarven Realms (Steam) Key Giveaway".
    private static readonly Regex TitleFormat = new(
        @"^(?<title>.+?)\s*(\((?<launcher>[^()]+)\))?\s*(Key\s+)?Giveaway$", RegexOptions.IgnoreCase);

    public string Name => "GamerPower";
    public bool IsOfficial => false;

    public async Task<IReadOnlyList<FreeGame>> GetFreeGamesAsync(DateTimeOffset now) =>
        Parse(await Web.DownloadAsync(ListUrl), now);

    // Quando non ci sono offerte GamerPower risponde con un oggetto invece che con un elenco: Items è vuoto.
    public static IReadOnlyList<FreeGame> Parse(string json, DateTimeOffset now) =>
        JsonValue.Parse(json).Items
            .Where(giveaway => giveaway["status"].Text == "Active" && IsCurrent(giveaway, now))
            .Select(ToGame)
            .ToList();

    private static bool IsCurrent(JsonValue giveaway, DateTimeOffset now)
    {
        if (ParseDay(giveaway["end_date"]) != null) return true;
        return ParseDay(giveaway["published_date"]) is { } published
               && now.LocalDateTime.Date - published <= MaxAgeWithoutEnd;
    }

    private static FreeGame ToGame(JsonValue giveaway)
    {
        var fullTitle = giveaway["title"].Text ?? "Gioco senza nome";
        var match = TitleFormat.Match(fullTitle);
        var price = giveaway["worth"].Text;
        return new FreeGame
        {
            Title = match.Success ? match.Groups["title"].Value : fullTitle,
            Launcher = Launchers.Normalize(match.Groups["launcher"].Value),
            Url = giveaway["open_giveaway_url"].Text ?? "https://www.gamerpower.com",
            ImageUrl = giveaway["image"].Text,
            OriginalPrice = price == "N/A" ? null : price,
            EndsAt = EndOfDay(ParseDay(giveaway["end_date"])),
        };
    }

    /// <summary>GamerPower conosce solo il giorno (l'ora è sempre 23:59), quindi vale fino a mezzanotte.</summary>
    private static DateTimeOffset? EndOfDay(DateTime? day) =>
        day is { } date ? new DateTimeOffset(date.AddDays(1).AddSeconds(-1)) : null;

    private static DateTime? ParseDay(JsonValue value) =>
        DateTime.TryParse(value.Text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date.Date : null;
}
