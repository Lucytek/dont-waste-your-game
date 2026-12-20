using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.BrowserLink;

/// <summary>
/// Risponde all'estensione: riceve i suoi giochi già presi e restituisce l'elenco unito.
/// Ogni messaggio è lungo quanto dicono i suoi primi quattro byte, seguiti dal testo JSON.
/// </summary>
public static class ExtensionMessages
{
    private const int MaxLength = 1024 * 1024;

    /// <summary>Il browser indica come primo argomento l'estensione che sta chiamando.</summary>
    public static bool IsBrowserCall(IReadOnlyList<string> arguments) =>
        arguments.FirstOrDefault()?.StartsWith("chrome-extension://", StringComparison.Ordinal) == true;

    public static void Answer(Stream input, Stream output, ClaimStore store)
    {
        try
        {
            if (Read(input) is not { } received) return;
            var merged = store.Merge(received.Claims ?? new Dictionary<string, Claim>());
            Write(output, new ClaimList { Claims = merged });
        }
        catch (Exception error) when (error is IOException or SerializationException or UnauthorizedAccessException)
        {
            // Senza risposta l'estensione tiene il suo elenco e riprova più tardi.
        }
    }

    private static ClaimList? Read(Stream input)
    {
        if (ReadBytes(input, sizeof(int)) is not { } header) return null;
        var length = BitConverter.ToInt32(header, 0);
        if (length is <= 0 or > MaxLength || ReadBytes(input, length) is not { } body) return null;
        return ClaimList.Serializer.ReadObject(new MemoryStream(body)) as ClaimList;
    }

    /// <summary>Restituisce null se i dati finiscono prima del previsto.</summary>
    private static byte[]? ReadBytes(Stream input, int count)
    {
        var bytes = new byte[count];
        for (var done = 0; done < count;)
        {
            var read = input.Read(bytes, done, count - done);
            if (read == 0) return null;
            done += read;
        }
        return bytes;
    }

    private static void Write(Stream output, ClaimList claims)
    {
        using var body = new MemoryStream();
        ClaimList.Serializer.WriteObject(body, claims);
        output.Write(BitConverter.GetBytes((int)body.Length), 0, sizeof(int));
        output.Write(body.GetBuffer(), 0, (int)body.Length);
        output.Flush();
    }
}
