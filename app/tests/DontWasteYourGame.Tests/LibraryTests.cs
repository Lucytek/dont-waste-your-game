using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DontWasteYourGame.Games;
using DontWasteYourGame.Sources;
using DontWasteYourGame.Window;

namespace DontWasteYourGame.Tests;

public sealed class LibraryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwyg-" + Guid.NewGuid().ToString("N"));
    private readonly FakeSource _official = new("Epic", true);
    private readonly FakeSource _collection = new("GamerPower", false);

    // Secondi interi: il file dei dati conserva gli orari solo fino ai millesimi.
    private DateTimeOffset _now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.Now.ToUnixTimeSeconds());

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public async Task Official_source_wins_and_takes_the_missing_end_date()
    {
        var end = _now.AddHours(1);
        _collection.Games = [Game("1000x Resist!", end) with { Url = "copia" }];
        _official.Games = [Game("1000xRESIST") with { Url = "ufficiale" }];

        var game = Assert.Single((await RefreshedLibrary()).GetActive());

        Assert.Equal(("ufficiale", end), (game.Url, game.EndsAt));
    }

    [Fact]
    public async Task Offer_ended_in_the_store_does_not_come_back_from_the_collection()
    {
        _collection.Games = [Game("Gioco", _now.AddHours(11))];
        _official.Games = [Game("Gioco", _now.AddHours(5))];
        await RefreshedLibrary();

        // L'app viene chiusa e riaperta dopo la fine dell'offerta.
        _now = _now.AddHours(6);
        _official.Games = [];

        Assert.Empty((await RefreshedLibrary()).GetActive());
    }

    [Fact]
    public async Task Broken_source_is_reported_and_keeps_its_previous_games()
    {
        _official.Games = [Game("Gioco")];
        var library = await RefreshedLibrary();
        _official.Games = null;

        Assert.Equal(["Epic"], await library.RefreshAsync());
        Assert.Single(library.GetActive());
    }

    [Fact]
    public async Task Claimed_games_survive_a_restart()
    {
        _official.Games = [Game("Preso", _now.AddDays(1)), Game("Da prendere")];
        var library = await RefreshedLibrary();
        library.SetClaimed(library.GetActive()[0], true);

        var restarted = NewLibrary();

        Assert.Equal([true, false], restarted.GetActive().Select(restarted.IsClaimed));
        Assert.Equal(_now, restarted.LastUpdate);
    }

    [Fact]
    public async Task Claims_saved_by_the_first_version_are_kept_but_can_be_undone()
    {
        _official.Games = [Game("Gioco")];
        var key = Game("Gioco").Key;
        new JsonFile<SavedData>(DataPath).Save(new SavedData { Claimed = [key] });

        var library = await RefreshedLibrary();
        Assert.True(library.IsClaimed(library.GetActive()[0]));

        library.SetClaimed(library.GetActive()[0], false);
        var restarted = NewLibrary();
        Assert.False(restarted.IsClaimed(restarted.GetActive()[0]));
    }

    [Fact]
    public void Damaged_file_does_not_stop_the_app_and_is_kept_aside()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(DataPath, "{ rovinato");

        Assert.Empty(NewLibrary().GetActive());
        Assert.True(File.Exists(DataPath + ".rovinato"));
    }

    [Fact]
    public async Task Window_groups_games_by_launcher()
    {
        _official.Games = [Game("E1"), Game("E2")];
        _collection.Games = [Game("X", launcher: "Xbox"), Game("G", launcher: "GOG"), Game("A", launcher: "Altri")];
        var window = new MainViewModel(await RefreshedLibrary());

        Assert.Equal(["Tutti i giochi 5", "Epic Games 2", "Steam 0", "GOG 1", "Xbox 1", "Altri 1"],
            window.Tabs.Select(tab => $"{tab.Name} {tab.Count}"));
        Assert.Equal(["Epic Games", "GOG", "Xbox", "Altri"], window.Groups.Select(group => group.Name));

        window.SelectedTab = window.Tabs.Single(tab => tab.Name == "GOG");

        Assert.Equal("G", Assert.Single(Assert.Single(window.Groups).Cards).Title);
    }

    [Fact]
    public async Task Claiming_hides_the_game_and_updates_the_count()
    {
        _official.Games = [Game("E1"), Game("E2")];
        var window = new MainViewModel(await RefreshedLibrary());

        window.Groups[0].Cards[0].ToggleClaimed.Execute(null);

        Assert.Equal("E2", Assert.Single(window.Groups[0].Cards).Title);
        Assert.Equal(1, window.Tabs[0].Count);
        Assert.Equal("1 gioco da riscattare", window.Summary);

        window.ShowClaimed = true;

        Assert.Equal(2, window.Groups[0].Cards.Count);
    }

    [Fact]
    public async Task Home_highlights_the_next_game_to_expire_only_until_it_is_claimed()
    {
        _official.Games = [Game("Dopo", _now.AddDays(3)), Game("Prima", _now.AddDays(2)), Game("Senza scadenza")];
        var window = new MainViewModel(await RefreshedLibrary());

        Assert.Equal("Prima", window.Hero!.Title);
        Assert.Equal("Il primo a scadere", window.Hero.HeroLabel);
        Assert.False(window.HasEndingToday);

        window.Hero.ToggleClaimed.Execute(null);
        Assert.Equal("Dopo", window.Hero.Title);

        window.SelectedTab = window.Tabs.Single(tab => tab.Name == "Steam");
        Assert.Null(window.Hero);
        Assert.True(window.IsEmpty);
    }

    [Theory]
    [InlineData(5 * 60 + 30, "mancano 5 ore")]
    [InlineData(80, "manca poco più di un'ora")]
    [InlineData(25, "mancano 25 minuti")]
    [InlineData(1, "sta per finire")]
    public void Time_left_is_shown_on_the_last_day(int minutes, string expected)
    {
        var morning = new DateTimeOffset(new DateTime(2026, 12, 20, 10, 0, 0));
        var card = new GameCard(Game("Gioco", morning.AddMinutes(minutes)), false, morning, (_, _) => { });

        Assert.EndsWith(expected, card.DeadlineWithTimeLeft);
    }

    [Theory]
    [InlineData("Epic Games", "EpicLogo")]
    [InlineData("Xbox", "XboxLogo")]
    [InlineData("EA App", "EaLogo")]
    [InlineData("EA", "EaLogo")]
    [InlineData("Early Games", null)]
    [InlineData("Altri", null)]
    public void Launchers_are_matched_to_their_logo(string launcher, string? expected) =>
        Assert.Equal(expected, LauncherBadge.FindResource(launcher));

    private string DataPath => Path.Combine(_folder, "data.json");

    private GameLibrary NewLibrary() => new(
        [_collection, _official], new JsonFile<SavedData>(DataPath), new ClaimStore(Path.Combine(_folder, "claims.json")), () => _now);

    private async Task<GameLibrary> RefreshedLibrary()
    {
        var library = NewLibrary();
        await library.RefreshAsync();
        return library;
    }

    private static FreeGame Game(string title, DateTimeOffset? end = null, string launcher = "Epic Games") =>
        new() { Title = title, Launcher = launcher, Url = "https://example.test", EndsAt = end };

    /// <summary>Fonte finta: con Games a null si comporta come un negozio che non risponde.</summary>
    private sealed class FakeSource(string name, bool isOfficial) : IGameSource
    {
        public IReadOnlyList<FreeGame>? Games { get; set; } = [];
        public string Name => name;
        public bool IsOfficial => isOfficial;

        public Task<IReadOnlyList<FreeGame>> GetFreeGamesAsync(DateTimeOffset now) =>
            Games == null ? throw new IOException("Negozio non raggiungibile") : Task.FromResult(Games);
    }
}
