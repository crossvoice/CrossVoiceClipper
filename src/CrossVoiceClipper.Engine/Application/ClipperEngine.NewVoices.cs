using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>D278: the voices I keep saying «No» to, offered once as a possible new character: named, their «No» become its references;
/// «No me interesa» sets them aside, so they are not offered again unless three more «No» of that voice come.</summary>
public sealed partial class ClipperEngine
{
    /// <summary>The project setting with the «No» answers set aside, as a JSON list of phrase ids.</summary>
    internal const string NewVoicesAsideKey = "voices_new_aside";

    static HashSet<string> NewVoicesAside(string folder)
    {
        try
        {
            return ProjectStore.ReadSetting(folder, NewVoicesAsideKey) is { } json
                ? JsonSerializer.Deserialize<List<string>>(json)?.ToHashSet(StringComparer.Ordinal) ?? new HashSet<string>(StringComparer.Ordinal)
                : new HashSet<string>(StringComparer.Ordinal);
        }
        catch (JsonException) { return new HashSet<string>(StringComparer.Ordinal); }
    }

    /// <summary>A possible new character's id, from its first «No»: the clients select it as they select a character.</summary>
    internal static Guid NewVoiceId(string phraseId) =>
        new(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("new-voice|" + phraseId)).AsSpan(0, 16));

    /// <summary>The possible new characters of a project, as the Voices tab shows them.</summary>
    static List<NewVoiceDto> NewVoices(string folder, Recognition r)
    {
        var aside = NewVoicesAside(folder);
        return NewVoiceGroups.Offered(r.RejectionGroups, aside).Select(members => new NewVoiceDto(
                NewVoiceId(members.MinBy(m => m.LabeledUtc)!.PhraseId),
                members.Select(m => m.PhraseId).ToList(),
                members.Select(m => m.ItemId).Distinct().Count(),
                members.Take(VoiceRules.NewVoicePhrases).Select(m => Phrase(folder, r, m)).Where(p => p is not null).Select(p => p!).ToList(),
                members.Where(m => m.VoiceId is not null).Select(m => m.VoiceId!.Value).Distinct().Where(r.Voices.ContainsKey).ToList(),
                members.Count(m => m.VoiceId is null)))
            .ToList();
    }

    /// <summary>The «No» answers of a request that are still «No»: the others (answered again since) are left as they are.</summary>
    static List<LabelRecord> StillRejected(ProjectVoicesData data, IReadOnlyList<string>? phraseIds)
    {
        var wanted = (phraseIds ?? []).ToHashSet(StringComparer.Ordinal);
        var found = data.Labels.Where(l => wanted.Contains(l.PhraseId) && l.Kind == PhraseLabelKind.Other).ToList();
        if (found.Count == 0) throw new ClipperException(ErrorCodes.PhraseNotFound, string.Join(",", wanted.Take(3)));
        return found;
    }

    /// <summary>The last namings, for «Deshacer» (226): by project and character, the «No» answers as they were and whether the
    /// character was created by it. Kept while Clipper runs, as the deck's own «Deshacer» is.</summary>
    readonly Dictionary<(Guid Project, Guid Voice), (List<LabelRecord> Before, bool Created)> _newVoiceUndo = [];

    /// <summary>A possible new character named: a new name creates the character (a name that is already a character's means that
    /// character), and each of the «No» answers becomes its reference, in one write.</summary>
    public VoiceDto NameNewVoice(Guid projectId, NewVoiceNameRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = RecognitionFor(projectId, folder).Data;
            var rejected = StillRejected(data, request.PhraseIds);
            VoiceRecord? created = null;
            Guid voiceId;
            if (request.VoiceId is { } id)
            {
                if (data.Voices.All(v => v.Id != id)) throw new ClipperException(ErrorCodes.VoiceNotFound, id.ToString("D"));
                voiceId = id;
            }
            else if (data.Voices.FirstOrDefault(v => string.Equals(v.Name, request.NewVoiceName?.Trim(), StringComparison.OrdinalIgnoreCase)) is { } same)
                voiceId = same.Id;
            else
            {
                created = NewVoice(request.NewVoiceName, data.Voices);
                voiceId = created.Id;
            }
            var now = _time.GetUtcNow();
            ProjectStore.SetLabels(folder, rejected.Select(l => l with { Kind = PhraseLabelKind.Voice, VoiceId = voiceId, LabeledUtc = now }).ToList(), created);
            _newVoiceUndo[(projectId, voiceId)] = (rejected, created is not null);
            var name = created?.Name ?? data.Voices.First(v => v.Id == voiceId).Name;
            if (created is not null) Log(DiagnosticLevels.Info, EventCodes.VoiceAdded, ClipperException.Arg("name", created.Name));
            Log(DiagnosticLevels.Info, EventCodes.NewVoiceNamed, new Dictionary<string, string>
            {
                ["name"] = name, ["count"] = rejected.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
            });
            VoicesChanged(projectId);
            return VoiceOf(projectId, folder, voiceId);
        }
    }

    /// <summary>«Deshacer» after a possible new character was named: its «No» answers come back as they were (those still its
    /// references), and a character the naming created goes when nothing else is its.</summary>
    public void UndoNewVoice(Guid projectId, Guid voiceId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (!_newVoiceUndo.Remove((projectId, voiceId), out var undo)) throw new ClipperException(ErrorCodes.InvalidRequest, "nothing to undo");
            var data = RecognitionFor(projectId, folder).Data;
            var still = data.Labels.Where(l => l.VoiceId == voiceId && l.Kind == PhraseLabelKind.Voice).Select(l => l.PhraseId).ToHashSet(StringComparer.Ordinal);
            var back = undo.Before.Where(l => still.Contains(l.PhraseId)).ToList();
            ProjectStore.SetLabels(folder, back);
            if (undo.Created && data.Voices.FirstOrDefault(v => v.Id == voiceId) is { } voice
                && data.Labels.All(l => l.VoiceId != voiceId || back.Any(b => b.PhraseId == l.PhraseId)) && data.Answers.All(a => a.VoiceId != voiceId))
            {
                ProjectStore.DeleteVoice(folder, voiceId);
                Log(DiagnosticLevels.Info, EventCodes.VoiceRemoved, ClipperException.Arg("name", voice.Name));
            }
            VoicesChanged(projectId);
        }
    }

    /// <summary>«No me interesa»: the «No» answers stay «No» and are not offered again as a possible new character.</summary>
    public void SetAsideNewVoice(Guid projectId, NewVoiceSetAsideRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var rejected = StillRejected(RecognitionFor(projectId, folder).Data, request.PhraseIds);
            var aside = NewVoicesAside(folder);
            foreach (var label in rejected) aside.Add(label.PhraseId);
            ProjectStore.WriteSetting(folder, NewVoicesAsideKey, JsonSerializer.Serialize(aside.Order(StringComparer.Ordinal).ToList()));
            Log(DiagnosticLevels.Info, EventCodes.NewVoiceSetAside,
                ClipperException.Arg("count", rejected.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            VoicesChanged(projectId);
        }
    }
}
