using System;
using System.Collections.Generic;
using System.Windows.Media.Imaging;

namespace DontWasteYourGame.Window;

/// <summary>Copertine scaricate da Internet, conservate finché l'app è aperta.</summary>
public static class RemoteImage
{
    // Abbastanza per il riquadro in evidenza, senza tenere in memoria immagini enormi.
    private const int Width = 860;

    // Senza questa raccolta le copertine lampeggerebbero a ogni aggiornamento dell'elenco.
    private static readonly Dictionary<Uri, BitmapImage> Loaded = new();

    public static BitmapImage? Get(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) return null;
        if (Loaded.TryGetValue(uri, out var known)) return known;

        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = uri;
        image.DecodePixelWidth = Width;
        image.EndInit();
        // Se il download fallisce si riprova al prossimo aggiornamento.
        image.DownloadFailed += (_, _) => Loaded.Remove(uri);
        Loaded[uri] = image;
        return image;
    }
}
