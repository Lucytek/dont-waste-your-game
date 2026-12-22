using System;
using System.Reflection;
using System.Threading.Tasks;
using DontWasteYourGame.Sources;

namespace DontWasteYourGame.Updates;

/// <summary>Controlla su GitHub se è uscita una versione più recente del programma.</summary>
public static class UpdateCheck
{
    /// <summary>Pagina con i file da scaricare e le novità dell'ultima versione.</summary>
    public const string DownloadPage = "https://github.com/Lucytek/dont-waste-your-game/releases/latest";

    private const string LatestReleaseUrl = "https://api.github.com/repos/Lucytek/dont-waste-your-game/releases/latest";

    public static Version CurrentVersion => WithoutRevision(Assembly.GetExecutingAssembly().GetName().Version);

    /// <summary>Numero della nuova versione, o null se questa è già l'ultima o GitHub non risponde.</summary>
    public static async Task<Version?> FindNewVersionAsync()
    {
        try
        {
            return ParseNewVersion(await Web.DownloadAsync(LatestReleaseUrl), CurrentVersion);
        }
        catch (Exception)
        {
            // L'avviso è un di più: senza risposta il programma continua come sempre.
            return null;
        }
    }

    public static Version? ParseNewVersion(string json, Version current)
    {
        // Le versioni su GitHub si chiamano "v0.2.1".
        var tag = JsonValue.Parse(json)["tag_name"].Text?.TrimStart('v');
        if (!Version.TryParse(tag, out var latest)) return null;
        latest = WithoutRevision(latest);
        return latest > current ? latest : null;
    }

    // Per .NET 0.2.1 e 0.2.1.0 sono versioni diverse: si confrontano solo i primi tre numeri.
    private static Version WithoutRevision(Version version) =>
        new(version.Major, version.Minor, Math.Max(version.Build, 0));
}
