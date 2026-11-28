using CommunityToolkit.Mvvm.ComponentModel;

namespace KnfxHub.App.ViewModels;

/// <summary>One line of the menu beside "Tout lancer": a tablet's account, or the PC game, and its tick.</summary>
public sealed partial class LaunchChoice(string key, string label, bool isChecked, Action changed) : ObservableObject
{
    public string Key { get; } = key;

    public string Label { get; } = label;

    [ObservableProperty]
    private bool _isChecked = isChecked;

    partial void OnIsCheckedChanged(bool value) => changed();
}
