using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Sources;

/// <summary>Giochi gratis dell'Epic Games Store, dall'elenco usato dal negozio stesso.</summary>
public sealed class EpicSource : IGameSource
{
    private const string ListUrl =
        "https://store-site-backend-static.ak.epicgames.com/freeGamesPromotions?locale=it&country=IT&allowCountries=IT";
    private const string StoreUrl = "https://store.epicgames.com/it";

    public string Name => Launchers.Epic;
    public bool IsOfficial => true;

    public async Task<IReadOnlyList<FreeGame>> GetFreeGamesAsync(DateTimeOffset now) =>
        Parse(await Web.DownloadAsync(ListUrl), now);

    public static IReadOnlyList<FreeGame> Parse(string json, DateTimeOffset now)
    {
        var elements = JsonValue.Parse(json)["data"]["Catalog"]["searchStore"]["elements"];
        // Un elenco mancante è un formato cambiato, non un giorno senza regali.
        if (!elements.IsList) throw new InvalidDataException("L'elenco di Epic ha un formato sconosciuto");

        return elements.Items
            .Select(element => (Element: element, End: FindFreePromotionEnd(element, now)))
            .Where(found => found.End != null)
            .Select(found => ToGame(found.Element, found.End!.Value))
            .ToList();
    }

    /// <summary>Fine della promozione gratuita in corso, o null se il gioco ora non è gratis.</summary>
    private static DateTimeOffset? FindFreePromotionEnd(JsonValue element, DateTimeOffset now)
    {
        var offers = element["promotions"]["promotionalOffers"].Items.SelectMany(group => group["promotionalOffers"].Items);
        foreach (var offer in offers)
        {
            // Epic indica la percentuale da pagare: 0 vuol dire gratis.
            if (offer["discountSetting"]["discountPercentage"].Number != 0) continue;
            var end = ParseDate(offer["endDate"]);
            if (ParseDate(offer["startDate"]) <= now && now < end) return end;
        }
        return null;
    }

    private static FreeGame ToGame(JsonValue element, DateTimeOffset end)
    {
        var price = element["price"]["totalPrice"]["fmtPrice"]["originalPrice"].Text;
        return new FreeGame
        {
            Title = element["title"].Text ?? "Gioco senza nome",
            Launcher = Launchers.Epic,
            Url = BuildUrl(element),
            ImageUrl = FindImage(element),
            // Durante gli eventi natalizi Epic dichiara 0 come prezzo pieno: meglio non mostrarlo.
            OriginalPrice = price == "0" ? null : price,
            EndsAt = end,
        };
    }

    private static string BuildUrl(JsonValue element)
    {
        var mappings = element["offerMappings"].Items.Concat(element["catalogNs"]["mappings"].Items);
        // Epic scrive "[]" quando il nome della pagina manca e a volte aggiunge "/home" in coda.
        var slug = new[] { element["productSlug"].Text }
            .Concat(mappings.Select(mapping => mapping["pageSlug"].Text))
            .FirstOrDefault(value => !string.IsNullOrEmpty(value) && value != "[]")
            ?.Replace("/home", "");
        if (slug == null) return StoreUrl + "/free-games";

        var isBundle = element["categories"].Items.Any(category => category["path"].Text == "bundles");
        return $"{StoreUrl}/{(isBundle ? "bundles" : "p")}/{slug}";
    }

    private static string? FindImage(JsonValue element)
    {
        var images = element["keyImages"].Items.ToList();
        var wide = images.Where(image => image["type"].Text is "OfferImageWide" or "DieselStoreFrontWide");
        return wide.Concat(images).Select(image => image["url"].Text).FirstOrDefault();
    }

    private static DateTimeOffset? ParseDate(JsonValue value) =>
        DateTimeOffset.TryParse(value.Text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
            ? date
            : null;
}
