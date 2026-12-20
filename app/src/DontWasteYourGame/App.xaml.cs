using System;
using System.Threading;
using System.Windows;
using DontWasteYourGame.BrowserLink;
using DontWasteYourGame.Games;
using DontWasteYourGame.Sources;
using DontWasteYourGame.Window;

namespace DontWasteYourGame;

/// <summary>Avvio dell'applicazione.</summary>
public partial class App : Application
{
    private Mutex? _singleInstance;
    private IDisposable? _claimsWatcher;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var claims = new ClaimStore(ClaimStore.DefaultPath);

        // Il browser avvia il programma senza finestra, solo per scambiare i giochi già presi.
        if (ExtensionMessages.IsBrowserCall(e.Args))
        {
            ExtensionMessages.Answer(Console.OpenStandardInput(), Console.OpenStandardOutput(), claims);
            Shutdown();
            return;
        }

        // Due finestre insieme si sovrascriverebbero i dati.
        _singleInstance = new Mutex(initiallyOwned: true, "Lucytek.DontWasteYourGame", out var isFirst);
        if (!isFirst)
        {
            MessageBox.Show("Don't Waste Your Game è già aperto.", "Don't Waste Your Game");
            Shutdown();
            return;
        }

        var library = new GameLibrary(
            [new EpicSource(), new SteamSource(), new GamerPowerSource()],
            new JsonFile<SavedData>(SavedData.DefaultPath),
            claims,
            () => DateTimeOffset.Now);
        var viewModel = new MainViewModel(library);
        _claimsWatcher = claims.Watch(() => Dispatcher.BeginInvoke(new Action(viewModel.ReloadClaims)));
        BrowserRegistration.Register();
        new MainWindow(viewModel).Show();
    }
}
