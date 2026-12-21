using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Infrastructure.FileSystem;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>L2: what the web client needs from the PC that a browser cannot give (D147, D148), and whether background work is
/// running, for the web Host's own stop (D144).</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The folder browser's starting places: the user's folders and the drives or mounted devices.</summary>
    public PlacesDto GetPlaces() => FolderBrowser.Places();

    /// <summary>A folder's folders and the files with the given extensions, without hidden entries.</summary>
    public FolderListDto ListFolder(FolderListRequest request) => FolderBrowser.List(request);

    /// <summary>A new folder, named by Windows' rules on every OS (exports and libraries move to Windows).</summary>
    public FolderEntryDto CreateFolder(FolderCreateRequest request)
    {
        var created = FolderBrowser.Create(request);
        Log(DiagnosticLevels.Info, EventCodes.FolderCreated, null, created.Path);
        return created;
    }

    /// <summary>Opens a folder in the system's file manager, on the PC the Host runs on.</summary>
    public void RevealFolder(RevealRequest request) => FolderBrowser.Reveal(request);

    /// <summary>Whether background work is running: a model download, acquisition, preparation, extraction, an export, or a library
    /// move put right after a closed Clipper. The web Host stops by itself only when this is false and no tab is open (D144).</summary>
    public bool IsWorking
    {
        get
        {
            lock (_acquisitionSync) if (_working) return true;
            lock (_prepareSync) if (_preparing) return true;
            lock (_extractSync) if (_extracting) return true;
            if (AssistantAnswering) return true;
            lock (_exportSync) if (_exportRunning is not null) return true;
            lock (_modelsSync) if (_provisioning is { IsCompleted: false }) return true;
            return !_moveRecovery.IsCompleted;
        }
    }
}
