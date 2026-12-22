using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

// 227 A: the order of the Library's table is the project's own. Each client orders the clips it holds (Client/LibraryOrdering); the
// project only keeps which column and which direction, in its settings, so both clients show the same and it stays after Clipper closes.
public sealed partial class ClipperEngine
{
    const string LibraryOrderKey = "library_order";

    /// <summary>The project's order, as every read of its Library carries it.</summary>
    static LibraryOrderDto LibraryOrderOf(string folder) => ReadLibraryOrder(ProjectStore.ReadSetting(folder, LibraryOrderKey));

    /// <summary>The order as a project keeps it: «character», «character:desc», or null for «Más recientes primero» and for a column the
    /// Library does not know.</summary>
    internal static string? WriteLibraryOrder(LibraryOrderDto? order) =>
        order?.Column is { } column && LibraryColumns.All.Contains(column) ? (order.Descending ? column + ":desc" : column) : null;

    /// <summary>A project's kept order; anything it does not know is «Más recientes primero».</summary>
    internal static LibraryOrderDto ReadLibraryOrder(string? stored)
    {
        var descending = stored?.EndsWith(":desc", StringComparison.Ordinal) == true;
        var column = descending ? stored![..^5] : stored;
        return column is not null && LibraryColumns.All.Contains(column) ? new LibraryOrderDto(column, descending) : new LibraryOrderDto();
    }

    /// <summary>Keeps the project's order: a column and its direction, or none for «Más recientes primero». A column the Library does not
    /// know is kept as none. Nothing is raised: a client shows its own click at once, and another one takes the order with its next whole
    /// read of the Library (the tab shown, the project opened).</summary>
    public LibraryOrderDto SetLibraryOrder(Guid id, LibraryOrderDto order)
    {
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), id));
            ProjectStore.WriteSetting(project.Folder, LibraryOrderKey, WriteLibraryOrder(order));
            return LibraryOrderOf(project.Folder);
        }
    }
}
