using System.Windows;

using PkmHub.App.ViewModels;

namespace PkmHub.App.Windows;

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
