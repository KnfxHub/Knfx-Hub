using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using KnfxHub.App.ViewModels;

namespace KnfxHub.App.Windows;

public partial class GuidesView : UserControl
{
    private DispatcherTimer? _glide;

    public GuidesView()
    {
        InitializeComponent();

        // An arena ticked in a run: the page glides to the next one, centred,
        // so what comes before and after it (a heal, an item) shows too.
        AddHandler(ToggleButton.CheckedEvent, new RoutedEventHandler(OnSomethingChecked));
    }

    private void OnSomethingChecked(object sender, RoutedEventArgs e)
    {
        // Only a tick of the player's own: not the boxes filled in when the page opens.
        if (e.OriginalSource is not CheckBox { DataContext: GuideStepViewModel { IsArena: true, ShowsCheckBox: true } } box
            || !(box.IsMouseOver || box.IsKeyboardFocused))
        {
            return;
        }

        _ = Dispatcher.BeginInvoke(new Action(CentreNext), DispatcherPriority.Loaded);
    }

    private void CentreNext()
    {
        if (FindScroll(this) is not { } scroll || FindNext(this) is not { } card)
        {
            return;
        }

        var top = card.TransformToAncestor(scroll).Transform(new Point(0, 0)).Y + scroll.VerticalOffset;
        var target = Math.Clamp(top + (card.ActualHeight / 2) - (scroll.ViewportHeight / 2), 0, scroll.ScrollableHeight);
        Glide(scroll, target);
    }

    /// <summary>A short eased slide rather than a jump, so the eye follows.</summary>
    private void Glide(ScrollViewer scroll, double target)
    {
        _glide?.Stop();
        var from = scroll.VerticalOffset;
        var started = DateTime.UtcNow;
        const double length = 350;

        _glide = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(15) };
        _glide.Tick += (_, _) =>
        {
            var t = Math.Min(1, (DateTime.UtcNow - started).TotalMilliseconds / length);
            var eased = 1 - Math.Pow(1 - t, 3);
            scroll.ScrollToVerticalOffset(from + ((target - from) * eased));

            if (t >= 1)
            {
                _glide?.Stop();
            }
        };
        _glide.Start();
    }

    private static ScrollViewer? FindScroll(DependencyObject from)
    {
        for (var parent = VisualTreeHelper.GetParent(from); parent is not null; parent = VisualTreeHelper.GetParent(parent))
        {
            if (parent is ScrollViewer scroll)
            {
                return scroll;
            }
        }

        return null;
    }

    /// <summary>The card of the next arena to play, as laid out on the page.</summary>
    private static FrameworkElement? FindNext(DependencyObject root)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);

            if (child is ContentControl { Content: GuideStepViewModel { IsNext: true }, IsVisible: true } card)
            {
                return card;
            }

            if (FindNext(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
