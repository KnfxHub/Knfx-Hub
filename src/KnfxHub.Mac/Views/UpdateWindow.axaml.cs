using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

using KnfxHub.App.Services;
using KnfxHub.Core.Localization;
using KnfxHub.Core.Updates;

using Microsoft.Extensions.DependencyInjection;

namespace KnfxHub.Mac.Views;

/// <summary>
/// Shows what a version brings, on the Mac (the PC has no update window).
/// </summary>
public partial class UpdateWindow : Window
{
    /// <summary>For the XAML previewer only.</summary>
    public UpdateWindow() => AvaloniaXamlLoader.Load(this);

    public UpdateWindow(string heading, string lead, string notes)
    {
        AvaloniaXamlLoader.Load(this);

        this.FindControl<TextBlock>("Heading")!.Text = heading;
        this.FindControl<TextBlock>("Lead")!.Text = lead;
        this.FindControl<SelectableTextBlock>("Notes")!.Text = notes;
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnAllVersions(object? sender, RoutedEventArgs e) =>
        MacApp.Services.GetRequiredService<IDialogService>()
            .OpenUrl(ReleaseNotes.ChangelogUrl(Strings.Spoken.TwoLetterISOLanguageName));
}
