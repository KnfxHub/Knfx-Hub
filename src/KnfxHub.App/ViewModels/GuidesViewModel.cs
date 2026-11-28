using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KnfxHub.Core.Guides;

namespace KnfxHub.App.ViewModels;

/// <summary>
/// The Guides tab: the list of guides first, then the one chosen, opened
/// as a page with a way back to the list.
/// </summary>
public sealed partial class GuidesViewModel : ObservableObject
{
    private Dictionary<string, List<string>> _done = new(StringComparer.Ordinal);

    public GuidesViewModel(Func<Dictionary<string, List<string>>, Task> save)
    {
        _saveAll = save;
        foreach (var entry in GuideCatalog.All)
        {
            var id = entry.Id;
            var guide = new GuideViewModel(entry.Load(), entry.Cooldown, entry.Stepped, done =>
            {
                _done[id] = done;
                return save(new Dictionary<string, List<string>>(_done, StringComparer.Ordinal));
            });

            // A raid won: the players chosen for it are let go, as its Ad is.
            guide.FightWon += (_, _) => ForgetPlayers();
            Cards.Add(new GuideCardViewModel(entry, guide));
        }
    }

    public ObservableCollection<GuideCardViewModel> Cards { get; } = [];

    /// <summary>
    /// Which player this Knfx-Hub is, in the raids: "P1" to "P4", or empty.
    /// Each copy of the app has its own, so each shows its own moves first.
    /// Held only while the raid's page is open: let go on "Vaincu", on the
    /// way back and when the app closes, with the Ad.
    /// </summary>
    private List<string> _myPlayers = [];

    /// <summary>The players this app follows, "P1" to "P4": one, several or all four.</summary>
    public IReadOnlyList<string> MyPlayers => _myPlayers;

    private const string PlayerKey = "joueur";

    private Func<Dictionary<string, List<string>>, Task>? _saveAll;

    /// <summary>A player's button: adds that player, or takes it away when clicked again.</summary>
    [RelayCommand]
    private void ChoosePlayer(string? player)
    {
        if (string.IsNullOrEmpty(player))
        {
            return;
        }

        if (!_myPlayers.Remove(player))
        {
            _myPlayers.Add(player);
        }

        _myPlayers.Sort(StringComparer.Ordinal);
        PushPlayers();
    }

    private void ForgetPlayers()
    {
        if (_myPlayers.Count == 0)
        {
            return;
        }

        _myPlayers = [];
        PushPlayers();
    }

    private void PushPlayers()
    {
        OnPropertyChanged(nameof(MyPlayers));

        foreach (var card in Cards)
        {
            card.Guide.SetPlayers(_myPlayers);
        }
    }

    /// <summary>The guide open as a page, or null while the list shows.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListShown), nameof(IsPageShown))]
    private GuideViewModel? _open;

    public bool IsListShown => Open is null;

    public bool IsPageShown => Open is not null;

    /// <summary>Ticks again what was done in each guide, as read from the settings.</summary>
    public void Restore(Dictionary<string, List<string>>? done, List<string>? legacy)
    {
        _done = new Dictionary<string, List<string>>(done ?? [], StringComparer.Ordinal);
        // Players were once kept between runs: no longer, and the old entry goes.
        if (_done.Remove(PlayerKey))
        {
            _ = _saveAll?.Invoke(new Dictionary<string, List<string>>(_done, StringComparer.Ordinal));
        }

        _myPlayers = [];
        PushPlayers();

        // The first guide kept its ticks in a list of its own before there were several.
        if (!_done.ContainsKey("gym-rerun-veteran") && legacy is { Count: > 0 })
        {
            _done["gym-rerun-veteran"] = [.. legacy];
        }

        foreach (var card in Cards)
        {
            card.Guide.Restore(_done.TryGetValue(card.Id, out var ticked) ? ticked : []);
        }
    }

    /// <summary>Brings the waits up to date; called every hour by the window.</summary>
    public void Tick()
    {
        foreach (var card in Cards)
        {
            card.Guide.Tick();
        }
    }

    [RelayCommand]
    private void OpenGuide(GuideCardViewModel? card) => Open = card?.Guide;

    [RelayCommand]
    private void Back() => Open = null;

    // The Ad chosen in a raid holds while its page is open, not after.
    partial void OnOpenChanged(GuideViewModel? oldValue, GuideViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.ForgetAd();
            ForgetPlayers();
        }
    }
}

/// <summary>A guide in the list: its title, what it covers, and how far the player is.</summary>
public sealed class GuideCardViewModel(GuideEntry entry, GuideViewModel guide)
{
    public string Id { get; } = entry.Id;

    public string Title { get; } = entry.Title;

    public string Description { get; } = entry.Description;

    public GuideViewModel Guide { get; } = guide;
}
