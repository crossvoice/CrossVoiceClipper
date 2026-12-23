using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Threading;
using CrossVoiceClipper.Desktop.ViewModels;

namespace CrossVoiceClipper.Desktop.Views;

/// <summary>I1 (229 A, 230 A): the language field with Overlay's searchable list. <see cref="Selected"/> is the chosen language, two-way; the
/// list filters <see cref="Options"/> by what the search box holds, and only a click or Enter chooses.</summary>
public partial class LanguagePicker : UserControl
{
    public static readonly DependencyProperty OptionsProperty = DependencyProperty.Register(nameof(Options), typeof(IEnumerable), typeof(LanguagePicker),
        new PropertyMetadata(null, (d, e) => ((LanguagePicker)d).OptionsChanged()));

    public static readonly DependencyProperty SelectedProperty = DependencyProperty.Register(nameof(Selected), typeof(LanguageOption), typeof(LanguagePicker),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public IEnumerable? Options
    {
        get => (IEnumerable?)GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    public LanguageOption? Selected
    {
        get => (LanguageOption?)GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    /// <summary>The automation id the field carries (SettingsLanguage, FirstStartLanguage).</summary>
    public string FieldId
    {
        get => AutomationProperties.GetAutomationId(Field);
        set => AutomationProperties.SetAutomationId(Field, value);
    }

    ICollectionView? _view;

    public LanguagePicker()
    {
        InitializeComponent();
    }

    void OptionsChanged()
    {
        _view = Options is null ? null : new CollectionViewSource { Source = Options }.View;
        List.ItemsSource = _view;
        ApplyFilter();
    }

    void ApplyFilter()
    {
        var query = Search.Text;
        Hint.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        if (_view is null) return;
        _view.Filter = item => item is LanguageOption option && option.Matches(query);
        var any = !_view.IsEmpty;
        None.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        List.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        List.SelectedIndex = -1;
    }

    void SearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    void PanelOpened(object? sender, EventArgs e)
    {
        // The search takes the keys at once; the chosen language is in view.
        if (Selected is { } chosen) List.ScrollIntoView(chosen);
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () => { Search.Focus(); Keyboard.Focus(Search); });
    }

    void PanelClosed(object? sender, EventArgs e)
    {
        // A search is the list's own state, never a choice.
        Search.Clear();
        ApplyFilter();
    }

    void Choose(LanguageOption option)
    {
        Selected = option;
        Panel.IsOpen = false;
        Field.Focus();
    }

    void SearchKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Panel.IsOpen = false;
                Field.Focus();
                e.Handled = true;
                break;
            case Key.Enter:
                if (List.Items.Count > 0 && List.Items[0] is LanguageOption first) Choose(first);
                e.Handled = true;
                break;
            case Key.Down or Key.Up when List.Items.Count > 0:
                Highlight(e.Key == Key.Down ? 0 : List.Items.Count - 1);
                e.Handled = true;
                break;
        }
    }

    void ListKey(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Enter or Key.Space when List.SelectedItem is LanguageOption option:
                Choose(option);
                e.Handled = true;
                break;
            case Key.Escape:
                Panel.IsOpen = false;
                Field.Focus();
                e.Handled = true;
                break;
            case Key.Up when List.SelectedIndex <= 0:
                Search.Focus();
                e.Handled = true;
                break;
        }
    }

    void Highlight(int index)
    {
        List.SelectedIndex = index;
        List.UpdateLayout();
        List.ScrollIntoView(List.SelectedItem);
        if (List.ItemContainerGenerator.ContainerFromIndex(index) is ListBoxItem item) item.Focus();
    }

    void ListClicked(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject source && ItemsControl.ContainerFromElement(List, source) is ListBoxItem { Content: LanguageOption option })
            Choose(option);
    }
}
