namespace CrossVoiceClipper.Engine.Contracts;

// L2 (D147 121 A, D148): the folder browser the Host serves to the web client. A browser gives no paths of the PC, so the Host
// lists the folders and the web client shows them; the desktop keeps the system's own dialogs.

/// <summary>Where the folder browser starts: the user's folders and the drives (Windows) or mounted devices (Linux).
/// <see cref="Separator"/> is the system's path separator, so the web client can join a name to a folder.</summary>
public sealed record PlacesDto(string Separator, string Home, string? Documents, IReadOnlyList<PlaceDto> Places, IReadOnlyList<DriveDto> Drives);

/// <summary>A personal folder that exists; <see cref="Kind"/> is one of <see cref="PlaceKinds"/>.</summary>
public sealed record PlaceDto(string Kind, string Path);

public static class PlaceKinds
{
    public const string Home = "home";
    public const string Desktop = "desktop";
    public const string Documents = "documents";
    public const string Downloads = "downloads";
    public const string Videos = "videos";
    public const string Music = "music";
}

/// <summary>A drive (Windows: «C:\») or a mounted device (Linux: «/», «/media/ana/Datos»), with its label when it has one.</summary>
public sealed record DriveDto(string Path, string Name, string? Label, long? FreeBytes, long? TotalBytes);

/// <summary>Lists <see cref="Path"/>: its folders, and its files with one of <see cref="Extensions"/> (without the dot, any case;
/// none lists folders only).</summary>
public sealed record FolderListRequest(string Path, IReadOnlyList<string>? Extensions = null);

/// <summary>A folder's entries, folders first, each group by name. <see cref="Parts"/> are the folders from the root down to this
/// one, for the path shown as clickable parts.</summary>
public sealed record FolderListDto(string Path, string? Parent, IReadOnlyList<PathPartDto> Parts, IReadOnlyList<FolderEntryDto> Entries);

public sealed record PathPartDto(string Name, string Path);

/// <summary>One entry. For a folder, <see cref="Folders"/> counts the folders inside it (null when they were not counted in time
/// or it cannot be read) and <see cref="Readable"/> says whether it can be opened; for a file, <see cref="SizeBytes"/> is its size.
/// Hidden entries are never listed.</summary>
public sealed record FolderEntryDto(string Name, string Path, bool IsFolder, DateTimeOffset? ModifiedUtc, long? SizeBytes, int? Folders, bool? Empty, bool Readable);

public sealed record FolderCreateRequest(string Parent, string Name);

/// <summary>Opens a folder in the system's file manager (Explorer on Windows, the desktop's own on Linux). A file opens the folder
/// that holds it; nothing is ever opened with a program.</summary>
public sealed record RevealRequest(string Path);
