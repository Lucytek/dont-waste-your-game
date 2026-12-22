using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using DontWasteYourGame.Games;
using DontWasteYourGame.Updates;

namespace DontWasteYourGame.Window;

/// <summary>Una voce della colonna di sinistra.</summary>
public sealed class LauncherTab(string name) : INotifyPropertyChanged
{
    private int _count;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Name => name;
    public LauncherBadge Badge { get; } = new(name);

    /// <summary>Giochi ancora da riscattare.</summary>
    public int Count
    {
        get => _count;
        set
        {
            _count = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
        }
    }
}

/// <summary>I giochi di un launcher.</summary>
/// <param name="ShowName">Falso quando il nome è già nel titolo della finestra.</param>
public sealed record LauncherGroup(string Name, bool ShowName, IReadOnlyList<GameCard> Cards)
{
    public LauncherBadge Badge { get; } = new(Name);
    public string CountText => Cards.Count == 1 ? "1 gioco" : $"{Cards.Count} giochi";
}

/// <summary>Contenuto della finestra: launcher a sinistra, giochi a destra.</summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    public const string AllGames = "Tutti i giochi";
    private const int MaxEndingToday = 3;
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(1);
    private static readonly CultureInfo Italian = CultureInfo.GetCultureInfo("it-IT");

    private readonly GameLibrary _library;
    private string _selectedName = AllGames;
    private bool _showClaimed;
    private string? _problem;
    private Version? _newVersion;

    public MainViewModel(GameLibrary library)
    {
        _library = library;
        Refresh = new Command(async () => await RefreshAsync());
        OpenGamerPower = new Command(() => Browser.Open("https://www.gamerpower.com"));
        OpenDownloadPage = new Command(() => Browser.Open(UpdateCheck.DownloadPage));
        Update();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ICommand Refresh { get; }
    public ICommand OpenGamerPower { get; }
    public ICommand OpenDownloadPage { get; }

    public ObservableCollection<LauncherTab> Tabs { get; } = [];
    public IReadOnlyList<LauncherGroup> Groups { get; private set; } = [];

    /// <summary>Gioco in evidenza nella home: il primo a scadere tra quelli da prendere.</summary>
    public GameCard? Hero { get; private set; }

    /// <summary>Altri giochi all'ultimo giorno, mostrati sotto quello in evidenza.</summary>
    public IReadOnlyList<GameCard> EndingToday { get; private set; } = [];

    public bool HasEndingToday => EndingToday.Count > 0;
    public bool IsEmpty => Groups.Count == 0;
    public string Summary { get; private set; } = "";
    public bool IsRefreshing { get; private set; }
    public string RefreshText => IsRefreshing ? "Controllo…" : "Aggiorna";

    public string Heading => IsHome
        ? "Gratis oggi, " + DateTime.Now.ToString("dddd d MMMM", Italian)
        : _selectedName;

    public string Status => _problem ?? (_library.LastUpdate is { } time
        ? $"Ultimo controllo: {time.LocalDateTime:dd/MM HH:mm}"
        : "");

    public bool HasNewVersion => _newVersion != null;
    public string NewVersionText => $"È uscita la versione {_newVersion}. Tu hai la {UpdateCheck.CurrentVersion}.";

    public LauncherTab? SelectedTab
    {
        get => Tabs.FirstOrDefault(tab => tab.Name == _selectedName);
        set
        {
            // La lista propone null se il launcher scelto sparisce: ci pensa Update.
            if (value == null || value.Name == _selectedName) return;
            _selectedName = value.Name;
            Update();
        }
    }

    public bool ShowClaimed
    {
        get => _showClaimed;
        set
        {
            _showClaimed = value;
            Update();
        }
    }

    private bool IsHome => _selectedName == AllGames;

    public async Task RefreshAsync()
    {
        if (IsRefreshing) return;
        IsRefreshing = true;
        _problem = null;
        Update();

        var failed = await _library.RefreshAsync();

        IsRefreshing = false;
        _problem = failed.Count == 0 ? null : $"Non hanno risposto: {string.Join(", ", failed)}";
        Update();
    }

    /// <summary>Per chi lascia la finestra aperta: toglie le offerte scadute e ricontrolla ogni ora.</summary>
    public async Task KeepFreshAsync()
    {
        if (_library.LastUpdate is { } last && DateTimeOffset.Now - last < MaxAge) Update();
        else await RefreshAsync();
    }

    /// <summary>Mostra l'avviso in alto se c'è una nuova versione del programma.</summary>
    public async Task CheckNewVersionAsync()
    {
        _newVersion = await UpdateCheck.FindNewVersionAsync();
        if (HasNewVersion) Update();
    }

    /// <summary>Da chiamare quando l'estensione del browser ha cambiato i giochi già presi.</summary>
    public void ReloadClaims()
    {
        if (_library.ReloadClaims()) Update();
    }

    private void Update()
    {
        var games = _library.GetActive();
        var toClaim = games.Where(game => !_library.IsClaimed(game)).ToList();

        UpdateTabs(games, toClaim);
        if (SelectedTab == null) _selectedName = AllGames;

        var now = DateTimeOffset.Now;
        UpdateHighlights(toClaim, now);
        Groups = BuildGroups(_showClaimed ? games : toClaim, now);
        Summary = BuildSummary();
        // Un nome vuoto indica che può essere cambiata qualsiasi proprietà.
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(""));
    }

    /// <summary>Modifica le voci esistenti invece di ricrearle, così quella scelta resta evidenziata.</summary>
    private void UpdateTabs(IReadOnlyList<FreeGame> games, List<FreeGame> toClaim)
    {
        var launchers = Launchers.Main.Union(games.Select(game => game.Launcher)).ToList();
        launchers.Sort(Launchers.Compare);
        var names = launchers.Prepend(AllGames).ToList();

        foreach (var tab in Tabs.Where(tab => !names.Contains(tab.Name)).ToList()) Tabs.Remove(tab);
        for (var i = 0; i < names.Count; i++)
        {
            if (i == Tabs.Count || Tabs[i].Name != names[i]) Tabs.Insert(i, new LauncherTab(names[i]));
            Tabs[i].Count = toClaim.Count(game => i == 0 || game.Launcher == names[i]);
        }
    }

    /// <summary>Sceglie i giochi da mettere in cima alla home. I giochi arrivano già ordinati per scadenza.</summary>
    private void UpdateHighlights(IEnumerable<FreeGame> toClaim, DateTimeOffset now)
    {
        var cards = IsHome ? toClaim.Select(game => ToCard(game, now)).ToList() : [];
        Hero = cards.FirstOrDefault();
        EndingToday = cards.Skip(1).Where(card => card.LastDay).Take(MaxEndingToday).ToList();
    }

    private List<LauncherGroup> BuildGroups(IReadOnlyList<FreeGame> games, DateTimeOffset now)
    {
        var groups = games
            .Where(game => IsHome || game.Launcher == _selectedName)
            .GroupBy(game => game.Launcher)
            .Select(group => new LauncherGroup(group.Key, IsHome, group.Select(game => ToCard(game, now)).ToList()))
            .ToList();
        groups.Sort((a, b) => Launchers.Compare(a.Name, b.Name));
        return groups;
    }

    private GameCard ToCard(FreeGame game, DateTimeOffset now) =>
        new(game, _library.IsClaimed(game), now, SetClaimed);

    private void SetClaimed(FreeGame game, bool claimed)
    {
        _library.SetClaimed(game, claimed);
        Update();
    }

    private string BuildSummary()
    {
        var cards = Groups.SelectMany(group => group.Cards).Where(card => !card.Claimed).ToList();
        if (cards.Count == 0)
        {
            if (_library.LastUpdate != null) return "Niente da riscattare per ora.";
            return IsRefreshing ? "Controllo i negozi…" : "Nessun dato. Controlla la connessione e premi Aggiorna.";
        }

        var lastDay = cards.Count(card => card.LastDay);
        var total = cards.Count == 1 ? "1 gioco da riscattare" : $"{cards.Count} giochi da riscattare";
        return lastDay switch
        {
            0 => total,
            1 => total + ", 1 scade oggi",
            _ => $"{total}, {lastDay} scadono oggi",
        };
    }
}
