using System;
using System.IO;
using System.Linq;
using DontWasteYourGame.Sources;

namespace DontWasteYourGame.Tests;

public class SourceTests
{
    private static readonly DateTimeOffset Now = new(new DateTime(2026, 12, 20, 12, 0, 0));

    [Fact]
    public void Epic_takes_only_promotions_that_are_free_and_running()
    {
        var json = EpicJson(
            EpicGame("Gratis", 0, "2026-12-19T16:00:00.000Z", "2026-12-21T16:00:00.000Z"),
            EpicGame("Scontato", 50, "2026-12-19T16:00:00.000Z", "2026-12-21T16:00:00.000Z"),
            EpicGame("Futuro", 0, "2026-12-22T16:00:00.000Z", "2026-12-23T16:00:00.000Z"),
            "{'title':'Nessuna promozione','promotions':null}");

        var game = Assert.Single(EpicSource.Parse(json, Now));

        Assert.Equal("Gratis", game.Title);
        Assert.Equal("https://store.epicgames.com/it/p/gratis-123", game.Url);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 16, 0, 0, TimeSpan.Zero), game.EndsAt);
    }

    [Fact]
    public void Epic_unknown_format_is_an_error() =>
        Assert.Throws<InvalidDataException>(() => EpicSource.Parse("{}", Now));

    [Fact]
    public void Steam_ignores_partial_discounts()
    {
        var html = SteamRow(1, "Pagato", 80) + SteamRow(2, "Gratis &amp; Bello", 100);

        var game = Assert.Single(SteamSource.ParseSearch(html));

        Assert.Equal("Gratis & Bello", game.Title);
        Assert.Equal("https://store.steampowered.com/app/2/X/", game.Url);
        Assert.Equal("1,69€", game.OriginalPrice);
    }

    [Theory]
    [InlineData("20 Dec @ 4:00pm", 2026, 12, 20, 16)]
    [InlineData("2 Jan @ 6:00am", 2027, 1, 2, 6)]
    public void Steam_end_date_gets_the_right_year(string text, int year, int month, int day, int hour)
    {
        var end = SteamSource.ParseEndDate($"Free to keep when you get it before {text}. Some", Now);

        Assert.Equal(new DateTimeOffset(year, month, day, hour, 0, 0, TimeSpan.Zero), end);
    }

    [Fact]
    public void Steam_page_without_deadline_gives_no_end_date() =>
        Assert.Null(SteamSource.ParseEndDate("<html></html>", Now));

    [Fact]
    public void Steam_large_image_comes_from_the_game_page()
    {
        var html = "<meta property=\"og:image\" content=\"https://example.test/grande.jpg?a=1&amp;b=2\">";

        Assert.Equal("https://example.test/grande.jpg?a=1&b=2", SteamSource.ParseLargeImage(html));
        Assert.Null(SteamSource.ParseLargeImage("<html></html>"));
    }

    [Theory]
    [InlineData("Circle Empires (GOG) Giveaway", "Circle Empires", "GOG")]
    [InlineData("Dwarven Realms (Steam) Key Giveaway", "Dwarven Realms", "Steam")]
    [InlineData("Will Glow the Wisp (itchio) Giveaway", "Will Glow the Wisp", "itch.io")]
    [InlineData("Senza Negozio Giveaway", "Senza Negozio", "Altri")]
    public void GamerPower_splits_title_and_launcher(string text, string title, string launcher)
    {
        var json = $"[{Giveaway(text, "2026-12-18 09:14:15", "2026-12-21 23:59:00")}]";

        var game = Assert.Single(GamerPowerSource.Parse(json, Now));

        Assert.Equal((title, launcher), (game.Title, game.Launcher));
        Assert.Equal(new DateTimeOffset(new DateTime(2026, 12, 21, 23, 59, 59)), game.EndsAt);
    }

    [Fact]
    public void GamerPower_without_end_date_keeps_only_recent_offers()
    {
        var json = $"[{Giveaway("Nuovo (Xbox) Giveaway", "2026-12-19 18:55:28", "N/A")}," +
                   $"{Giveaway("Vecchio (Steam) Giveaway", "2026-07-16 13:15:06", "N/A")}]";

        Assert.Equal("Nuovo", Assert.Single(GamerPowerSource.Parse(json, Now)).Title);
    }

    [Fact]
    public void GamerPower_empty_answer_is_not_an_error() =>
        Assert.Empty(GamerPowerSource.Parse("{'status':0}", Now));

    private static string EpicJson(params string[] games) =>
        "{'data':{'Catalog':{'searchStore':{'elements':[" + string.Join(",", games) + "]}}}}";

    private static string EpicGame(string title, int percentage, string start, string end) =>
        "{'title':'" + title + "','productSlug':'[]','offerMappings':[{'pageSlug':'" + title.ToLowerInvariant() + "-123'}]," +
        "'promotions':{'promotionalOffers':[{'promotionalOffers':[{'startDate':'" + start + "','endDate':'" + end + "'," +
        "'discountSetting':{'discountPercentage':" + percentage + "}}]}]}}";

    private static string SteamRow(int id, string title, int discount) =>
        $"<a href=\"https://store.steampowered.com/app/{id}/X/?snr=1\"><img src=\"https://example.test/i.jpg\">\n" +
        $"<span class=\"title\">{title}</span><div data-discount=\"{discount}\">" +
        "<div class=\"discount_original_price\">1,69€</div></div></a>";

    private static string Giveaway(string title, string published, string end) =>
        "{'title':'" + title + "','worth':'$8.99','image':'','open_giveaway_url':'https://example.test'," +
        "'published_date':'" + published + "','end_date':'" + end + "','status':'Active'}";
}
