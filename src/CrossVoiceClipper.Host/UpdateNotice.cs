using CrossVoiceClipper.Engine.Application;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;

namespace CrossVoiceClipper.Host;

/// <summary>L3.7 (D170, D136): the version notice for the browser version, which has no Desktop process to read the latest release.
/// The Host reads it once per start, the first time a tab asks (a tab asks four seconds after its first page, as the Desktop does),
/// with the Desktop's rules (<see cref="UpdateCheck"/>), and every tab gets that one result. The outcome goes to the diagnostics as
/// information, as the Desktop records it. Nothing is downloaded or installed.</summary>
sealed class UpdateNotice(ClipperEngine engine, Func<Uri?> source)
{
    readonly object _sync = new();
    Task<UpdateNoticeDto>? _read;

    public Task<UpdateNoticeDto> GetAsync()
    {
        lock (_sync) return _read ??= Task.Run(ReadAsync);
    }

    async Task<UpdateNoticeDto> ReadAsync()
    {
        try
        {
            // Nothing to read until the repository exists (S11), except a test address.
            if (source() is not { } uri) return new(null, null);
            var result = await UpdateCheck.CheckAsync(ClipperEngine.ClipperVersion, uri);
            if (result.Newer)
            {
                engine.Log(DiagnosticLevels.Info, EventCodes.UpdateAvailable, ClipperException.Arg("version", result.Latest!));
                return new(result.Latest, result.Page?.AbsoluteUri);
            }
            if (result.Outcome == "Current")
                engine.Log(DiagnosticLevels.Info, EventCodes.UpdateCurrent, ClipperException.Arg("version", result.Latest ?? ""));
            else
                engine.Log(DiagnosticLevels.Info, EventCodes.UpdateCheckFailed, ClipperException.Arg("reason", result.Outcome), result.Detail);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            engine.Log(DiagnosticLevels.Info, EventCodes.UpdateCheckFailed, ClipperException.Arg("reason", "Unexpected"), ex.GetType().Name);
        }
        return new(null, null);
    }
}
