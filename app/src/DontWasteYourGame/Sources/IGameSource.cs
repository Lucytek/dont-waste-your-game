using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Sources;

/// <summary>Un posto da cui leggere i giochi gratis del momento.</summary>
public interface IGameSource
{
    string Name { get; }

    /// <summary>Vero se i dati arrivano dal negozio stesso: in caso di doppioni hanno la precedenza.</summary>
    bool IsOfficial { get; }

    Task<IReadOnlyList<FreeGame>> GetFreeGamesAsync(DateTimeOffset now);
}
