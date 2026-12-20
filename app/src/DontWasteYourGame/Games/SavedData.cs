using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;

namespace DontWasteYourGame.Games;

/// <summary>Le offerte che l'app ricorda tra un'apertura e l'altra.</summary>
[DataContract]
public sealed class SavedData
{
    /// <summary>Cartella con tutti i file dell'app.</summary>
    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DontWasteYourGame");

    public static string DefaultPath => Path.Combine(Folder, "data.json");

    /// <summary>Ultime offerte di ogni fonte: si vedono subito all'apertura e anche senza connessione.</summary>
    [DataMember] public Dictionary<string, List<FreeGame>> GamesBySource { get; set; } = new();

    /// <summary>Scadenze dichiarate dai negozi, per gioco.</summary>
    [DataMember] public Dictionary<string, DateTimeOffset> OfficialEnds { get; set; } = new();

    /// <summary>Giochi già presi salvati dalle prime versioni. Ora sono in ClaimStore.</summary>
    [DataMember] public HashSet<string> Claimed { get; set; } = new();

    [DataMember] public DateTimeOffset? LastUpdate { get; set; }
}
