using System.Windows;

using KnfxHub.App.ViewModels;

namespace KnfxHub.App.Windows;

/// <summary>Explains why nothing responds in the game window.</summary>
public partial class InputHelpWindow : Window
{
    public InputHelpWindow(InputHelpViewModel viewModel)
    {
        InitializeComponent();

        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync().ConfigureAwait(true);
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
