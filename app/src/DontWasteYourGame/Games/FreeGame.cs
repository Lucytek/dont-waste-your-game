using System;
using System.Linq;
using System.Runtime.Serialization;

namespace DontWasteYourGame.Games;

/// <summary>Un gioco a pagamento che in questo momento si può riscattare gratis.</summary>
[DataContract]
public sealed record FreeGame
{
    [DataMember] public string Title { get; init; } = "";
    [DataMember] public string Launcher { get; init; } = "";
    [DataMember] public string Url { get; init; } = "";
    [DataMember] public string? ImageUrl { get; init; }
    [DataMember] public string? OriginalPrice { get; init; }

    /// <summary>Fine dell'offerta, o null se nessuno la dichiara.</summary>
    [DataMember] public DateTimeOffset? EndsAt { get; init; }

    /// <summary>Riconosce lo stesso gioco anche se due fonti ne scrivono il titolo in modo diverso.</summary>
    public string Key => Launcher + ":" + string.Concat(Title.Where(char.IsLetterOrDigit)).ToLowerInvariant();
}
