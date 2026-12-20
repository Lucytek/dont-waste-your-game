using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DontWasteYourGame.Sources;

namespace DontWasteYourGame.Games;

/// <summary>Raccoglie le offerte dalle fonti e ne ricava l'elenco di oggi, senza doppioni.</summary>
public sealed class GameLibrary(
    IReadOnlyList<IGameSource> sources, JsonFile<SavedData> file, ClaimStore claimStore, Func<DateTimeOffset> clock)
{
    private readonly SavedData _data = file.Load();
    private Dictionary<string, Claim> _claims = ImportOldClaims(file, claimStore);

    public DateTimeOffset? LastUpdate => _data.LastUpdate;

    /// <summary>Interroga tutte le fonti e restituisce i nomi di quelle che non hanno risposto.</summary>
    public async Task<IReadOnlyList<string>> RefreshAsync()
    {
        var answers = await Task.WhenAll(sources.Select(AskAsync));
        foreach (var (source, games) in answers)
        {
            // Se una fonte non risponde restano le sue offerte precedenti.
            if (games != null) Store(source, games);
        }

        if (answers.Any(answer => answer.Games != null))
        {
            _data.LastUpdate = clock();
            file.Save(_data);
        }
        return answers.Where(answer => answer.Games == null).Select(answer => answer.Source.Name).ToList();
    }

    /// <summary>Offerte valide adesso, a partire da quelle che scadono prima.</summary>
    public IReadOnlyList<FreeGame> GetActive()
    {
        var now = clock();
        return sources
            .OrderByDescending(source => source.IsOfficial)
            .Where(source => _data.GamesBySource.ContainsKey(source.Name))
            .SelectMany(source => _data.GamesBySource[source.Name])
            .GroupBy(game => game.Key)
            .Select(MergeDuplicates)
            .Where(game => !IsOver(game, now))
            .OrderBy(game => game.EndsAt ?? DateTimeOffset.MaxValue)
            .ThenBy(game => game.Title, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public bool IsClaimed(FreeGame game) => _claims.TryGetValue(game.Key, out var claim) && claim.Claimed;

    public void SetClaimed(FreeGame game, bool claimed) =>
        _claims = claimStore.Set(game.Key, claimed, clock());

    /// <summary>Rilegge i giochi già presi. Restituisce falso se non è cambiato nulla.</summary>
    public bool ReloadClaims()
    {
        var latest = claimStore.Load();
        if (latest.Count == _claims.Count && !latest.Except(_claims).Any()) return false;
        _claims = latest;
        return true;
    }

    /// <summary>Le prime versioni tenevano i giochi già presi insieme alle offerte, senza l'ora della scelta.</summary>
    private static Dictionary<string, Claim> ImportOldClaims(JsonFile<SavedData> file, ClaimStore claimStore) =>
        claimStore.Merge(file.Load().Claimed.ToDictionary(key => key, _ => new Claim { Claimed = true }));

    private async Task<(IGameSource Source, IReadOnlyList<FreeGame>? Games)> AskAsync(IGameSource source)
    {
        try
        {
            return (source, await source.GetFreeGamesAsync(clock()));
        }
        catch (Exception)
        {
            // Rete assente o negozio cambiato: una fonte guasta non deve fermare le altre.
            return (source, null);
        }
    }

    private void Store(IGameSource source, IReadOnlyList<FreeGame> games)
    {
        _data.GamesBySource[source.Name] = games.ToList();
        if (!source.IsOfficial) return;
        foreach (var game in games)
        {
            if (game.EndsAt is { } end) _data.OfficialEnds[game.Key] = end;
        }
    }

    /// <summary>Vince la prima fonte, quella ufficiale. Se non dice la scadenza si usa quella dell'altra.</summary>
    private static FreeGame MergeDuplicates(IEnumerable<FreeGame> copies)
    {
        var list = copies.ToList();
        return list[0] with { EndsAt = list.Select(game => game.EndsAt).FirstOrDefault(end => end != null) };
    }

    // La scadenza del negozio serve anche dopo che il negozio ha tolto l'offerta,
    // perché GamerPower conosce solo il giorno e la terrebbe visibile fino a mezzanotte.
    private bool IsOver(FreeGame game, DateTimeOffset now) =>
        game.EndsAt <= now || (_data.OfficialEnds.TryGetValue(game.Key, out var end) && end <= now);
}
