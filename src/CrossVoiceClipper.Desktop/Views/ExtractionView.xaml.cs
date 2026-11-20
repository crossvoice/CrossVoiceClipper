using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>The «Extracción» tab (61 A). Its view model does the work; this keeps the running file and its «Modelo
/// local» box in sight as the queue moves on (S7, my note on s5.1), until the user scrolls the list, and
/// again once the running file is back in view.</summary>
public partial class ExtractionView : UserControl
{
    readonly DispatcherTimer _follow = new() { Interval = TimeSpan.FromMilliseconds(400) };
    bool _following = true;
    bool _ourScroll;

    public ExtractionView()
    {
        InitializeComponent();
        _follow.Tick += (_, _) => Follow();
        Loaded += (_, _) => _follow.Start();
        Unloaded += (_, _) => _follow.Stop();
    }

    /// <summary>The «Modelo local» box follows the newest response, unless the user scrolled up to read.</summary>
    void ConsoleTextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box) return;
        var wasAtEnd = box.Tag is not double previous || box.VerticalOffset + box.ViewportHeight >= previous - 24;
        if (wasAtEnd) box.ScrollToEnd();
        box.Tag = box.ExtentHeight;
    }

    FrameworkElement? ActiveRow()
    {
        if (!IsVisible) return null;
        for (var i = 0; i < RowsList.Items.Count; i++)
            if (RowsList.Items[i] is ExtractionRow { IsActiveRow: true })
                return RowsList.ItemContainerGenerator.ContainerFromIndex(i) as FrameworkElement;
        return null;
    }

    /// <summary>Whether the whole row (or as much of it as fits) is inside the visible part of the list.</summary>
    bool InView(FrameworkElement row)
    {
        if (!row.IsVisible || RowsScroll.ViewportHeight <= 0) return false;
        var top = row.TransformToAncestor(RowsScroll).Transform(new Point(0, 0)).Y;
        var bottom = top + Math.Min(row.ActualHeight, RowsScroll.ViewportHeight);
        return top >= -1 && bottom <= RowsScroll.ViewportHeight + 1;
    }

    void Follow()
    {
        if (ActiveRow() is not { } row) return;
        if (InView(row))
        {
            _following = true;
            return;
        }
        if (!_following) return;
        _ourScroll = true;
        row.BringIntoView();
    }

    /// <summary>A scroll the user made stops following, unless the running file stayed in view.</summary>
    void RowsScrolled(object sender, ScrollChangedEventArgs e)
    {
        if (e.VerticalChange == 0) return;
        if (_ourScroll)
        {
            _ourScroll = false;
            return;
        }
        if (e.ExtentHeightChange != 0 && e.VerticalChange == e.ExtentHeightChange) return;
        _following = ActiveRow() is { } row && InView(row);
    }
}
