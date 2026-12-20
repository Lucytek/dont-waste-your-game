using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security;
using System.Web.Script.Serialization;
using DontWasteYourGame.Games;
using Microsoft.Win32;

namespace DontWasteYourGame.BrowserLink;

/// <summary>Dice al browser dove si trova il programma, così l'estensione può chiamarlo.</summary>
public static class BrowserRegistration
{
    private const string Name = "com.lucytek.dont_waste_your_game";

    // Deriva dal campo "key" del manifest dell'estensione: se cambia uno va cambiato anche l'altro.
    private const string ExtensionId = "ioikcajfonccnbdlikmhnfkkemlegdlp";

    // Questa posizione è letta da Chrome e anche da Opera, Edge, Brave e Vivaldi.
    private const string RegistryKey = @"Software\Google\Chrome\NativeMessagingHosts\" + Name;

    /// <summary>Si ripete a ogni apertura: il programma potrebbe essere stato spostato.</summary>
    public static void Register()
    {
        try
        {
            var path = Path.Combine(SavedData.Folder, "browser-link.json");
            Directory.CreateDirectory(SavedData.Folder);
            File.WriteAllText(path, Describe(Assembly.GetExecutingAssembly().Location));
            using var key = Registry.CurrentUser.CreateSubKey(RegistryKey);
            key.SetValue("", path);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException)
        {
            // Senza collegamento il programma funziona comunque: manca solo la sincronizzazione.
        }
    }

    /// <summary>Descrizione richiesta dal browser: chi è il programma e quale estensione può usarlo.</summary>
    public static string Describe(string programPath) =>
        new JavaScriptSerializer().Serialize(new Dictionary<string, object>
        {
            ["name"] = Name,
            ["description"] = "Don't Waste Your Game",
            ["path"] = programPath,
            ["type"] = "stdio",
            ["allowed_origins"] = new[] { $"chrome-extension://{ExtensionId}/" },
        });
}
