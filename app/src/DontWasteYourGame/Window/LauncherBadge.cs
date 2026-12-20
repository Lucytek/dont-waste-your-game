using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Window;

/// <summary>Logo con cui si riconosce un launcher, o la sua iniziale se il logo non c'è.</summary>
public sealed class LauncherBadge(string launcher)
{
    // Inizio del nome del launcher e risorsa con il suo logo (vedi LauncherLogos.xaml e Logo.xaml).
    private static readonly (string Name, string Resource)[] Logos =
    [
        (MainViewModel.AllGames, "Logo"),
        (Launchers.Epic, "EpicLogo"),
        (Launchers.Steam, "SteamLogo"),
        (Launchers.Gog, "GogLogo"),
        (Launchers.Itch, "ItchLogo"),
        ("Xbox", "XboxLogo"),
        ("Stove", "StoveLogo"),
        ("Ubisoft", "UbisoftLogo"),
        ("EA ", "EaLogo"),
        ("Battle.net", "BattleNetLogo"),
    ];

    public string Letter { get; } = launcher.Substring(0, 1).ToUpperInvariant();

    public ImageSource? Logo { get; } = FindResource(launcher) is { } key
        ? Application.Current?.TryFindResource(key) as ImageSource
        : null;

    public static string? FindResource(string launcher) =>
        Logos.FirstOrDefault(logo => (launcher + " ").StartsWith(logo.Name, StringComparison.OrdinalIgnoreCase)).Resource;
}
