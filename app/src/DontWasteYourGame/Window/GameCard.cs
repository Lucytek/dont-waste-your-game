using System;
using System.Globalization;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Window;

/// <summary>Un gioco come appare nella finestra.</summary>
public sealed class GameCard
{
    private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");

    private readonly FreeGame _game;
    private readonly DateTimeOffset _now;

    public GameCard(FreeGame game, bool claimed, DateTimeOffset now, Action<FreeGame, bool> setClaimed)
    {
        _game = game;
        _now = now;
        Claimed = claimed;
        Badge = new LauncherBadge(game.Launcher);
        LastDay = game.EndsAt?.LocalDateTime.Date == now.LocalDateTime.Date;
        Open = new Command(() => Browser.Open(game.Url));
        ToggleClaimed = new Command(() => setClaimed(game, !claimed));
    }

    public string Title => _game.Title;
    public string Launcher => _game.Launcher;
    public LauncherBadge Badge { get; }
    public BitmapImage? Image => RemoteImage.Get(_game.ImageUrl);
    public string OriginalPrice => _game.OriginalPrice ?? "";
    public bool Claimed { get; }
    public bool LastDay { get; }
    public string ToggleText => Claimed ? "Non l'ho preso" : "Già preso";
    public ICommand Open { get; }
    public ICommand ToggleClaimed { get; }

    /// <summary>Titolo del riquadro in evidenza.</summary>
    public string HeroLabel => LastDay ? "Da prendere subito" : _game.EndsAt == null ? "In evidenza" : "Il primo a scadere";

    public string Deadline
    {
        get
        {
            if (_game.EndsAt is not { } end) return "Scadenza non dichiarata";
            return LastDay
                ? "Scade oggi alle " + end.LocalDateTime.ToString("HH:mm", Italian)
                : "Fino a " + end.LocalDateTime.ToString("dddd d MMMM", Italian);
        }
    }

    /// <summary>Scadenza con il tempo rimasto, solo per l'ultimo giorno.</summary>
    public string DeadlineWithTimeLeft => LastDay ? $"{Deadline}, {TimeLeft(_game.EndsAt!.Value - _now)}" : Deadline;

    private static string TimeLeft(TimeSpan left)
    {
        if (left.TotalHours >= 2) return $"mancano {(int)left.TotalHours} ore";
        if (left.TotalHours >= 1) return "manca poco più di un'ora";
        return left.TotalMinutes >= 2 ? $"mancano {(int)left.TotalMinutes} minuti" : "sta per finire";
    }
}
