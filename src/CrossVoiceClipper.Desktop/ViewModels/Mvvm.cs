using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CrossVoiceClipper.Desktop.Localization;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>Base for view models. Pages follow the language through a weak subscription, so
/// every computed text re-reads the catalogs when it changes and closed pages are still
/// collected; list items are rebuilt by their owner instead.</summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    protected ObservableObject(bool followLanguage = false)
    {
        if (followLanguage) PropertyChangedEventManager.AddHandler(Loc.Instance, OnCultureChanged, nameof(Loc.Culture));
    }

    void OnCultureChanged(object? sender, PropertyChangedEventArgs e) => OnLanguageChanged();

    protected virtual void OnLanguageChanged() => Raise(string.Empty);

    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Raise(name);
        return true;
    }

    protected void Raise([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : ICommand
{
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
        : this(_ => execute(), canExecute is null ? null : _ => canExecute()) { }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public bool CanExecute(object? parameter) => canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => execute(parameter);
}
