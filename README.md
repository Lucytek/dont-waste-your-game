<p align="center">
  <img src="extension/icons/logo.svg" alt="Icona di Don't Waste Your Game" width="150">
</p>

<h1 align="center">Don't Waste Your Game</h1>

<p align="center">
  I giochi a pagamento che oggi puoi riscattare gratis su Epic Games, Steam, GOG, itch.io e altri negozi, divisi per launcher
</p>

<p align="center">
  <a href="https://github.com/Lucytek/dont-waste-your-game/releases/latest"><img src="https://img.shields.io/github/v/release/Lucytek/dont-waste-your-game?label=Scarica&logo=github" alt="Scarica"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?logo=windows" alt="Windows 10 e 11">
  <img src="https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet" alt=".NET Framework 4.8">
  <img src="https://img.shields.io/badge/Chromium-123%2B-4285F4?logo=googlechrome&logoColor=white" alt="Chromium 123 o successivo">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licenza-MIT-green" alt="Licenza MIT"></a>
</p>

<p align="center">
  <a href="#cosa-fa">Cosa fa</a> ·
  <a href="#scaricarlo">Scaricarlo</a> ·
  <a href="#sincronizzazione">Sincronizzazione</a> ·
  <a href="#privacy">Privacy</a> ·
  <a href="#compilarlo-dal-codice">Compilarlo</a> ·
  <a href="#segnalare-un-problema">Segnalare un problema</a> ·
  <a href="#licenza">Licenza</a> ·
  <a href="#english">🇬🇧 English</a>
</p>

![Finestra del programma](docs/screenshot/programma.png)

## Cosa fa

Esiste in due varianti, da usare da sole o insieme:

- **Programma per Windows:** lo apri e controlli cosa c'è oggi.
- **Estensione per il browser** (Opera, Opera GX, Chrome, Edge e altri basati su Chromium): ti avvisa da sola quando apri il browser.

In tutte e due:

- **In alto c'è il gioco che scade per primo**, con il tempo che resta, poi gli altri che scadono oggi.
- **I giochi sono divisi per launcher**, con il numero di quelli che ti restano da riscattare.
- **Riscatta** apre la pagina dell'offerta nel browser.
- **Già preso** toglie il gioco dall'elenco. Puoi sempre rivederlo e tornare indietro.

Le offerte senza scadenza compaiono solo se pubblicate negli ultimi 7 giorni.

<p align="center">
  <img src="docs/screenshot/estensione.png" alt="Riquadro dell'estensione" width="400">
</p>

## Scaricarlo

| Cosa vuoi | File da scaricare | Dove funziona |
|---|---|---|
| **Programma** da aprire quando vuoi | [`DontWasteYourGame.exe`](https://github.com/Lucytek/dont-waste-your-game/releases/latest/download/DontWasteYourGame.exe) | Windows 10 e 11 |
| **Estensione** che ti avvisa nel browser | [`DontWasteYourGame-estensione.zip`](https://github.com/Lucytek/dont-waste-your-game/releases/latest/download/DontWasteYourGame-estensione.zip) | Opera, Opera GX, Chrome, Edge e altri browser basati su Chromium 123 o successivo |

Puoi usarne uno solo o tutti e due. Quando esce una nuova versione il programma te lo dice all'apertura; l'estensione va aggiornata a mano. Tutte le versioni sono nella pagina [**Releases**](https://github.com/Lucytek/dont-waste-your-game/releases).

### Programma

1. Scarica `DontWasteYourGame.exe` e mettilo nella cartella che preferisci.
2. Fai doppio clic. **Non serve installarlo**: Windows 10 e 11 hanno già tutto quello che serve (.NET Framework 4.8).
3. Al primo avvio Windows potrebbe dire *"Windows ha protetto il PC"*: il programma non ha una firma digitale a pagamento. Clicca **Ulteriori informazioni → Esegui comunque**.

### Estensione

1. Scarica ed estrai `DontWasteYourGame-estensione.zip`, oppure usa la cartella `extension` di questo repository.
2. Apri `opera://extensions` (in Chrome `chrome://extensions`) e attiva **Modalità sviluppatore**.
3. Premi **Carica estensione non pacchettizzata** e scegli la cartella `extension`.

La cartella deve restare dov'è: il browser la legge a ogni avvio. L'estensione controlla i negozi all'apertura del browser e poi ogni ora, e avvisa una volta al giorno, o di nuovo se compare un gioco nuovo.

## Sincronizzazione

Se usi tutte e due le varianti, i giochi già presi sono gli stessi. Basta aprire il programma una volta, e di nuovo se lo sposti in un'altra cartella: da lì in poi l'estensione lo chiama da sola, anche quando è chiuso.

- Un gioco segnato nell'estensione arriva subito nel programma.
- Un gioco segnato nel programma arriva nell'estensione quando apri la sua pagina, all'avvio del browser e comunque ogni ora.
- Se le due scelte sono diverse vale l'ultima.

Il collegamento usa il [native messaging](https://developer.chrome.com/docs/extensions/develop/concepts/native-messaging) dei browser. All'apertura il programma scrive `browser-link.json` accanto ai suoi dati e lo indica nel registro, in `HKCU\Software\Google\Chrome\NativeMessagingHosts\com.lucytek.dont_waste_your_game`. Per scollegarlo elimina quella chiave: il programma la riscrive se lo riapri.

## Privacy

- I dati restano sul tuo PC: quelli del programma in `%LOCALAPPDATA%\DontWasteYourGame`, quelli dell'estensione nel browser.
- L'estensione interroga i negozi senza inviare i cookie, quindi senza il tuo account.
- All'apertura il programma chiede a GitHub qual è l'ultima versione, senza inviare altri dati.
- Nessuna statistica, nessun account da creare.

## Compilarlo dal codice

Serve il [.NET SDK](https://dotnet.microsoft.com/download) 10 su Windows.

```powershell
dotnet build app/src/DontWasteYourGame -c Release
dotnet test app/tests/DontWasteYourGame.Tests
```

L'estensione non va compilata. Per i suoi test avvia un server locale nella cartella principale (per esempio `npx serve`) e apri `/extension-tests/tests.html`.

### Struttura del codice

`app/` contiene il programma, `extension/` l'estensione.

| File | Ruolo |
|---|---|
| `app/src/DontWasteYourGame/App.xaml.cs` | Avvio del programma |
| `app/src/DontWasteYourGame/Sources/` | Un file per ogni fonte: Epic, Steam e GamerPower |
| `app/src/DontWasteYourGame/Games/GameLibrary.cs` | Unione delle fonti, doppioni e scadenze |
| `app/src/DontWasteYourGame/Games/Launchers.cs` | Nomi e ordine dei launcher |
| `app/src/DontWasteYourGame/Games/SavedData.cs`, `JsonFile.cs` | Offerte salvate sul PC |
| `app/src/DontWasteYourGame/Games/ClaimStore.cs` | Giochi già presi, condivisi con l'estensione |
| `app/src/DontWasteYourGame/Updates/UpdateCheck.cs` | Controllo di una nuova versione su GitHub |
| `app/src/DontWasteYourGame/BrowserLink/` | Collegamento con l'estensione |
| `app/src/DontWasteYourGame/Window/MainViewModel.cs`, `MainWindow.xaml` | Contenuto e aspetto della finestra |
| `app/src/DontWasteYourGame/Window/Theme.xaml`, `Logo.xaml`, `LauncherLogos.xaml` | Colori, logo e marchi dei launcher |
| `app/tools/make-icon.ps1` | Genera `app.ico` dal logo |
| `extension/manifest.json` | Nome, permessi e punti di ingresso |
| `extension/background.js` | Controllo ogni ora, notifica e numero sull'icona |
| `extension/sources/` | Un file per ogni fonte: Epic, Steam e GamerPower |
| `extension/offers.js`, `launchers.js` | Doppioni, scadenze e divisione per launcher |
| `extension/notice.js` | Quando avvisare e con quale testo |
| `extension/claims.js`, `sync.js`, `state.js` | Giochi già presi, scambio con il programma e dati salvati |
| `extension/page/` | Pagina dei giochi: coordinamento, riquadri, testi e loghi |
| `app/tests/`, `extension-tests/` | Test automatici |

Il campo `key` del manifest fissa l'identificativo dell'estensione: il programma risponde solo a quello, scritto in `BrowserRegistration.cs`.

## Segnalare un problema

Apri una [segnalazione](https://github.com/Lucytek/dont-waste-your-game/issues) scrivendo quale variante usi, il launcher, la versione di Windows o del browser e cosa è successo.

## Licenza

[MIT](LICENSE) © 2026 Lucytek. Il programma è fornito "così com'è", senza garanzie.

Parte delle offerte arriva da [GamerPower.com](https://www.gamerpower.com). Gli elenchi di Epic Games e Steam non sono API documentate. I tracciati di quasi tutti i marchi vengono da [Simple Icons](https://simpleicons.org).

Don't Waste Your Game non è collegato né approvato da Epic Games, Valve, GOG, itch.io, Microsoft, Stove, Ubisoft, Electronic Arts, Blizzard o GamerPower. Nomi, marchi e copertine dei giochi appartengono ai rispettivi proprietari e non sono coperti dalla licenza MIT.

---

<a name="english"></a>
## English

**See which paid games you can claim for free today**, grouped by launcher: Epic Games, Steam, GOG, itch.io and more. The interface is in Italian.

- **Windows program:** open it and check today's offers. No installation, Windows 10 and 11.
- **Browser extension** for Opera, Opera GX, Chrome, Edge and other Chromium browsers (123+): it notifies you when you open the browser.
- **Expiring first:** the next offer to end is on top, with the time left on its last day.
- **Claimed games** can be hidden, and are shared between the program and the extension once you have opened the program.
- **Update notice:** the program tells you when a new version is available on GitHub.
- **Private:** data stays on your PC, no account and no tracking.

**Download** the program (`DontWasteYourGame.exe`) and the extension (`DontWasteYourGame-estensione.zip`) from [Releases](https://github.com/Lucytek/dont-waste-your-game/releases/latest). If Windows SmartScreen appears, click *More info → Run anyway* (the app is not code-signed). To load the extension, turn on developer mode in `opera://extensions` or `chrome://extensions`, choose *Load unpacked* and pick the `extension` folder.

MIT licensed, provided "as is". Some offers come from GamerPower.com. Not affiliated with any of the stores mentioned.

---

Sviluppato da [Lucytek](https://github.com/Lucytek).
