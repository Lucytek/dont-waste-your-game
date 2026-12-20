using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DontWasteYourGame.BrowserLink;
using DontWasteYourGame.Games;

namespace DontWasteYourGame.Tests;

public sealed class SyncTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "dwyg-" + Guid.NewGuid().ToString("N"));
    private readonly ClaimStore _store;

    public SyncTests() => _store = new ClaimStore(Path.Combine(_folder, "claims.json"));

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Latest_choice_wins_on_both_sides()
    {
        _store.Merge(Claims(("A", true, 10), ("B", true, 10), ("C", false, 10)));

        var merged = _store.Merge(Claims(("A", false, 20), ("B", false, 5), ("C", true, 10), ("D", true, 1)));

        Assert.Equal(Claims(("A", false, 20), ("B", true, 10), ("C", true, 10), ("D", true, 1)), merged);
        Assert.Equal(merged, _store.Load());
    }

    [Fact]
    public void A_second_click_wins_even_at_the_same_instant()
    {
        var now = DateTimeOffset.Now;
        _store.Set("A", true, now);

        Assert.False(_store.Set("A", false, now)["A"].Claimed);
        Assert.False(_store.Merge(Claims(("A", true, now.ToUnixTimeMilliseconds())))["A"].Claimed);
    }

    [Fact]
    public void Simultaneous_changes_are_all_kept()
    {
        Parallel.For(0, 40, number => _store.Set("gioco" + number, true, DateTimeOffset.Now));

        Assert.Equal(40, _store.Load().Count);
    }

    [Fact]
    public void Extension_receives_the_merged_list()
    {
        _store.Merge(Claims(("Steam:programma", true, 10)));

        var answer = Ask("""{"claims":{"Epic Games:città":{"claimed":true,"changedAt":1797742800000}}}""");

        Assert.Equal(Claims(("Steam:programma", true, 10), ("Epic Games:città", true, 1797742800000)), answer);
        Assert.Equal(answer, _store.Load());
    }

    [Theory]
    [InlineData("non è json")]
    [InlineData("[]")]
    [InlineData("""{"claims":{"A":"preso"}}""")]
    public void Wrong_messages_do_not_change_the_list(string message)
    {
        _store.Merge(Claims(("A", false, 10)));

        Ask(message);

        Assert.Equal(Claims(("A", false, 10)), _store.Load());
    }

    [Fact]
    public void Interrupted_message_gets_no_answer()
    {
        var output = new MemoryStream();

        ExtensionMessages.Answer(new MemoryStream([50, 0, 0, 0, 1]), output, _store);

        Assert.Equal(0, output.Length);
    }

    [Fact]
    public void Open_window_is_told_about_changes()
    {
        using var told = new ManualResetEventSlim();
        using var watcher = _store.Watch(told.Set);

        _store.Set("A", true, DateTimeOffset.Now);

        Assert.True(told.Wait(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void Only_the_extension_starts_the_program_without_a_window()
    {
        Assert.True(ExtensionMessages.IsBrowserCall(["chrome-extension://abc/", "--parent-window=0"]));
        Assert.False(ExtensionMessages.IsBrowserCall([]));
        Assert.Contains("C:\\\\Giochi\\\\a.exe", BrowserRegistration.Describe("C:\\Giochi\\a.exe"));
    }

    /// <summary>Invia un messaggio come farebbe il browser e legge la risposta.</summary>
    private Dictionary<string, Claim>? Ask(string json)
    {
        var body = Encoding.UTF8.GetBytes(json);
        var output = new MemoryStream();
        ExtensionMessages.Answer(new MemoryStream(BitConverter.GetBytes(body.Length).Concat(body).ToArray()), output, _store);
        if (output.Length == 0) return null;

        var answer = output.ToArray();
        Assert.Equal(answer.Length - 4, BitConverter.ToInt32(answer, 0));
        return ((ClaimList)ClaimList.Serializer.ReadObject(new MemoryStream(answer, 4, answer.Length - 4))).Claims;
    }

    private static Dictionary<string, Claim> Claims(params (string Key, bool Claimed, long ChangedAt)[] claims) =>
        claims.ToDictionary(claim => claim.Key, claim => new Claim { Claimed = claim.Claimed, ChangedAt = claim.ChangedAt });
}
