using System;
using System.Collections.Generic;

namespace DontWasteYourGame.Games;

/// <summary>Nomi dei launcher e ordine in cui compaiono.</summary>
public static class Launchers
{
    public const string Epic = "Epic Games";
    public const string Steam = "Steam";
    public const string Gog = "GOG";
    public const string Itch = "itch.io";
    public const string Other = "Altri";

    /// <summary>Sempre visibili, anche nei giorni in cui non regalano niente.</summary>
    public static readonly IReadOnlyList<string> Main = [Epic, Steam, Gog];

    /// <summary>Prima i launcher principali, poi gli altri in ordine alfabetico, "Altri" in fondo.</summary>
    public static int Compare(string a, string b)
    {
        var byRank = Rank(a).CompareTo(Rank(b));
        return byRank != 0 ? byRank : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Uniforma i nomi usati dalle raccolte di offerte.</summary>
    public static string Normalize(string name)
    {
        var lower = name.Trim().ToLowerInvariant();
        if (lower.Length == 0) return Other;
        if (lower.StartsWith("epic")) return Epic;
        if (lower.StartsWith("itch")) return Itch;
        if (lower == "steam") return Steam;
        if (lower == "gog" || lower == "gog.com") return Gog;
        return name.Trim();
    }

    private static int Rank(string name) => name switch
    {
        Epic => 0,
        Steam => 1,
        Gog => 2,
        Other => 4,
        _ => 3,
    };
}
