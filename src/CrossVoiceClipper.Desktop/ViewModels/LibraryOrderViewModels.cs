using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>227 A: a header of the Library's table that orders it. While it orders, its title is white with ↑ or ↓; under the pointer
/// it shows ↕; its tooltip says what the next click does.</summary>
public sealed class LibraryHeader : ObservableObject
{
    readonly LibraryViewModel _owner;
    readonly string _labelKey;

    public LibraryHeader(LibraryViewModel owner, string column, string labelKey)
    {
        _owner = owner;
        Column = column;
        _labelKey = labelKey;
        ClickCommand = new RelayCommand(() => owner.OrderBy(column));
    }

    public string Column { get; }
    public string Label => Loc.Text(_labelKey);
    public string AutomationId => "LibraryOrder" + char.ToUpperInvariant(Column[0]) + Column[1..];
    public bool IsOrdering => _owner.Order.Column == Column;
    bool Descending => IsOrdering && _owner.Order.Descending;
    public Geometry Icon => !IsOrdering ? Icons.UpDown : Descending ? Icons.Down : Icons.Up;
    bool IsState => Column == LibraryColumns.State;

    /// <summary>What the next click does: order by this column, then from Z to A («Publicados primero» for Estado), then go back.</summary>
    public string Tip => !IsOrdering ? Loc.Text(Column switch
        {
            LibraryColumns.Clip => "Clips.Order.ByClip",
            LibraryColumns.Character => "Clips.Order.ByCharacter",
            LibraryColumns.Category => "Clips.Order.ByCategory",
            _ => "Clips.Order.ByState",
        })
        : !Descending ? Loc.Text(IsState ? "Clips.Order.Next.PublishedFirst" : "Clips.Order.Next.Descending")
        : Loc.Text("Clips.Order.Next.Newest");

    /// <summary>A screen reader hears the column and how it orders now.</summary>
    public string AccessibleName => !IsOrdering ? Label
        : Loc.Format(IsState ? (Descending ? "Clips.Order.Now.PublishedFirst" : "Clips.Order.Now.DoubtfulFirst")
            : Descending ? "Clips.Order.Now.Descending" : "Clips.Order.Now.Ascending", ("column", Label));

    public ICommand ClickCommand { get; }

    public void Refresh() => Raise(string.Empty);
}

/// <summary>227 A: the Library's table ordered by a header. The order is the project's (the Engine keeps it); the clips are ordered here,
/// after the filters, by keys each row works out once (Domain/LibraryOrdering).</summary>
public sealed partial class LibraryViewModel
{
    LibraryOrderDto _order = new();
    // A click since a whole read began: that read's order is older than the one shown, so it is not taken.
    int _orderClicks;
    // The orders go to the project one after another, so quick clicks reach it in their order.
    Task _keeping = Task.CompletedTask;
    LibraryHeader? _clipHeader, _characterHeader, _categoryHeader, _stateHeader;

    public LibraryOrderDto Order => _order;
    public LibraryHeader ClipHeader => _clipHeader ??= new(this, LibraryColumns.Clip, "Clips.Column.Clip");
    public LibraryHeader CharacterHeader => _characterHeader ??= new(this, LibraryColumns.Character, "Clips.Column.Character");
    public LibraryHeader CategoryHeader => _categoryHeader ??= new(this, LibraryColumns.Category, "Clips.Column.Category");
    public LibraryHeader StateHeader => _stateHeader ??= new(this, LibraryColumns.State, "Clips.Column.State");
    IEnumerable<LibraryHeader> Headers => [ClipHeader, CharacterHeader, CategoryHeader, StateHeader];

    /// <summary>A click on a header: from A to Z, from Z to A, then «Más recientes primero». The project keeps it.</summary>
    public void OrderBy(string column)
    {
        _order = LibraryOrdering.Next(_order, column);
        _orderClicks++;
        foreach (var header in Headers) header.Refresh();
        Filter();
        _keeping = KeepOrderAsync(_keeping, _order);
    }

    async Task KeepOrderAsync(Task before, LibraryOrderDto order)
    {
        await before;
        try
        {
            await _shell.Client.SetLibraryOrderAsync(ProjectId, order);
        }
        catch (HostApiException ex) when (ex.Code is ErrorCodes.ProjectNotFound or ErrorCodes.LibraryRootUnavailable)
        {
        }
        catch (HostApiException ex)
        {
            _shell.ShowError(ex);
        }
    }

    /// <summary>The project's order, from a whole read of the Library that no click came after; the filter that follows applies it.</summary>
    void TakeOrder(LibraryOrderDto? order, int clicks)
    {
        if (clicks != _orderClicks) return;
        var taken = order is { Column: not null } ? order : new LibraryOrderDto();
        if (taken == _order) return;
        _order = taken;
        foreach (var header in Headers) header.Refresh();
    }

    /// <summary>The rows in the project's order; without one, as they are (the Engine's «Más recientes primero»).</summary>
    List<ClipRow> Ordered(List<ClipRow> rows)
    {
        if (_order.Column is not { } column || rows.Count < 2) return rows;
        var keys = new LibraryOrdering.Key[rows.Count];
        for (var i = 0; i < keys.Length; i++) keys[i] = rows[i].OrderKey(column);
        return LibraryOrdering.Sort(rows, keys, _order.Descending);
    }

    /// <summary>The row below <paramref name="row"/> as the table shows it, before a decision moves it to its place in the order.</summary>
    ClipRow? RowBelow(ClipRow? row)
    {
        if (_order.Column is null || row is null) return null;
        var index = Rows.IndexOf(row);
        return index >= 0 && index + 1 < Rows.Count ? Rows[index + 1] : null;
    }
}
