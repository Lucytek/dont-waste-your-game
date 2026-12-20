using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;

namespace DontWasteYourGame.Games;

/// <summary>Ultima scelta fatta su un gioco: preso o no, e quando.</summary>
[DataContract]
public sealed record Claim
{
    [DataMember(Name = "claimed")] public bool Claimed { get; init; }

    /// <summary>Millisecondi dal 1970, come nell'estensione. Zero se non si sa.</summary>
    [DataMember(Name = "changedAt")] public long ChangedAt { get; init; }

    /// <summary>Vince la scelta più recente. A parità di orario il gioco resta preso.</summary>
    public bool IsNewerThan(Claim other) =>
        ChangedAt > other.ChangedAt || (ChangedAt == other.ChangedAt && Claimed && !other.Claimed);
}

/// <summary>Elenco dei giochi già presi: è il contenuto del file e anche del messaggio scambiato con l'estensione.</summary>
[DataContract]
public sealed class ClaimList
{
    public static readonly DataContractJsonSerializer Serializer = new(
        typeof(ClaimList), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });

    [DataMember(Name = "claims")] public Dictionary<string, Claim>? Claims { get; set; }
}

/// <summary>Giochi già presi. La finestra e il browser possono usarlo nello stesso momento.</summary>
public sealed class ClaimStore(string path)
{
    private readonly JsonFile<ClaimList> _file = new(path, ClaimList.Serializer);

    public static string DefaultPath => Path.Combine(SavedData.Folder, "claims.json");

    public Dictionary<string, Claim> Load() => WithLock(Read);

    public Dictionary<string, Claim> Set(string key, bool claimed, DateTimeOffset now) => WithLock(() =>
    {
        var claims = Read();
        // Anche con due clic nello stesso istante, o l'orologio spostato indietro, vale l'ultimo.
        var previous = claims.TryGetValue(key, out var claim) ? claim.ChangedAt : 0;
        var changedAt = Math.Max(now.ToUnixTimeMilliseconds(), previous + 1);
        claims[key] = new Claim { Claimed = claimed, ChangedAt = changedAt };
        _file.Save(new ClaimList { Claims = claims });
        return claims;
    });

    /// <summary>Aggiunge le scelte più recenti di quelle conosciute e restituisce l'elenco completo.</summary>
    public Dictionary<string, Claim> Merge(IReadOnlyDictionary<string, Claim> others) => WithLock(() =>
    {
        var claims = Read();
        var changed = false;
        foreach (var other in others)
        {
            if (other.Value == null) continue;
            if (claims.TryGetValue(other.Key, out var known) && !other.Value.IsNewerThan(known)) continue;
            claims[other.Key] = other.Value;
            changed = true;
        }
        if (changed) _file.Save(new ClaimList { Claims = claims });
        return claims;
    });

    /// <summary>Avvisa, da un altro thread, ogni volta che il file cambia.</summary>
    public IDisposable Watch(Action changed)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var watcher = new FileSystemWatcher(Path.GetDirectoryName(path)!, Path.GetFileName(path));
        watcher.Created += (_, _) => changed();
        watcher.Changed += (_, _) => changed();
        watcher.Renamed += (_, _) => changed();
        watcher.EnableRaisingEvents = true;
        return watcher;
    }

    private Dictionary<string, Claim> Read() => _file.Load().Claims ?? new Dictionary<string, Claim>();

    /// <summary>Un solo processo alla volta legge o scrive il file.</summary>
    private static T WithLock<T>(Func<T> action)
    {
        using var mutex = new Mutex(false, "Lucytek.DontWasteYourGame.Claims");
        try
        {
            mutex.WaitOne();
        }
        catch (AbandonedMutexException)
        {
            // L'altro processo si è chiuso a metà: il file è comunque integro, si può proseguire.
        }

        try
        {
            return action();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }
}
