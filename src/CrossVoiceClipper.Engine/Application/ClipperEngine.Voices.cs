using System.Globalization;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

/// <summary>Slice S4, voices (D13, D15, D85–D88): a project's characters, the references the user
/// confirms, recognition across all its sources, the varied samples to assign and the single-voice
/// question. Recognition is worked out from the stored fingerprints, never by running a model, and kept
/// until something it depends on changes.</summary>
public sealed partial class ClipperEngine
{
    public const int VoiceNameMaxLength = 40;

    readonly object _voicesSync = new();
    int _recognitionVersion;
    (Guid Project, int Version, string Sources, Recognition Value)? _recognitionCache;

    /// <summary>What recognition says about a project now.</summary>
    sealed class Recognition
    {
        public required IReadOnlyList<FileVoices> Files { get; init; }

        /// <summary>M2: every phrase's place in the order inventories are built in (files by their identity, phrases by their start), and
        /// each character's phrases in that order, worked out once per recognition.</summary>
        public IReadOnlyDictionary<string, (int Order, PhraseRecord Phrase)> InventoryOrder => _inventoryOrder ??= BuildInventoryOrder();
        public IReadOnlyList<(int Order, PhraseRecord Phrase)> InventoryPhrases(Guid voiceId)
        {
            _ = InventoryOrder;
            return _byVoice!.GetValueOrDefault(voiceId) ?? [];
        }
        public string FileStamp(Guid item) => (_stamps ??= Files.ToDictionary(f => f.Item, f => f.Stamp)).GetValueOrDefault(item) ?? "";
        Dictionary<string, (int, PhraseRecord)>? _inventoryOrder;
        Dictionary<Guid, List<(int, PhraseRecord)>>? _byVoice;
        Dictionary<Guid, string>? _stamps;

        Dictionary<string, (int, PhraseRecord)> BuildInventoryOrder()
        {
            var order = new Dictionary<string, (int, PhraseRecord)>(StringComparer.Ordinal);
            _byVoice = [];
            var at = 0;
            foreach (var file in Files.OrderBy(f => f.Item))
                foreach (var phrase in file.Phrases)
                {
                    order.TryAdd(phrase.Id, (at, phrase));
                    if (PhraseVoice.GetValueOrDefault(phrase.Id) is { } voice)
                        (_byVoice.TryGetValue(voice, out var list) ? list : _byVoice[voice] = []).Add((at, phrase));
                    at++;
                }
            return order;
        }
        public required ProjectSources Sources { get; init; }
        public required ProjectVoicesData Data { get; init; }
        public required IReadOnlyDictionary<Guid, PreparationRecord> Preparations { get; init; }
        /// <summary>Files whose preparation is finished and matches what they depend on now.</summary>
        public required HashSet<Guid> Current { get; init; }
        public required IReadOnlyDictionary<Guid, VoiceRecord> Voices { get; init; }
        public required IReadOnlyDictionary<Guid, VoiceModel> Models { get; init; }
        public required IReadOnlyDictionary<Guid, (double Min, double Margin, bool Automatic)> Strictness { get; init; }
        /// <summary>Recognition as it was before the project's last answers, for the meter (D93); null with fewer. M2: built the first
        /// time the meter asks for it, not with every recognition (it doubled the cost of each).</summary>
        public EarlierRecognition? Previous
        {
            get
            {
                if (_previousBuilt) return _previous;
                _previous = PreviousBuilder?.Invoke();
                _previousBuilt = true;
                return _previous;
            }
        }
        public Func<EarlierRecognition?>? PreviousBuilder { get; init; }

        /// <summary>The meter's earlier recognition is still to be worked out.</summary>
        public bool PreviousPending => !_previousBuilt && PreviousBuilder is not null;
        EarlierRecognition? _previous;
        bool _previousBuilt;

        /// <summary>The phrases recognition gave each character by itself (the meter, D93), worked out once.</summary>
        public HashSet<string> MatchedTo(Guid voiceId)
        {
            if (_matchedTo is null)
            {
                _matchedTo = [];
                foreach (var (id, match) in Matches)
                    if (match.VoiceId is { } voice)
                        (_matchedTo.TryGetValue(voice, out var set) ? set : _matchedTo[voice] = new HashSet<string>(StringComparer.Ordinal)).Add(id);
            }
            return _matchedTo.GetValueOrDefault(voiceId) ?? [];
        }
        Dictionary<Guid, HashSet<string>>? _matchedTo;

        /// <summary>For each phrase, where the previous one of its file ends and the next one starts (D94).</summary>
        public IReadOnlyDictionary<string, (long? PreviousEnd, long? NextStart)> Neighbours => _neighbours ??= BuildNeighbours();
        IReadOnlyDictionary<string, (long? PreviousEnd, long? NextStart)>? _neighbours;

        Dictionary<string, (long? PreviousEnd, long? NextStart)> BuildNeighbours()
        {
            var result = new Dictionary<string, (long?, long?)>();
            foreach (var file in Data.Phrases.GroupBy(p => p.ItemId))
            {
                var ordered = file.OrderBy(p => p.StartMs).ToList();
                long? reached = null;
                for (var i = 0; i < ordered.Count; i++)
                {
                    // The latest end of every earlier phrase, so a longer overlapping one is not entered either.
                    result[ordered[i].Id] = (reached, i + 1 < ordered.Count ? ordered[i + 1].StartMs : null);
                    reached = Math.Max(reached ?? long.MinValue, ordered[i].EndMs);
                }
            }
            return result;
        }
        public required IReadOnlyDictionary<string, LabelRecord> Labels { get; init; }
        public required IReadOnlyDictionary<Guid, AnswerRecord> Answers { get; init; }
        /// <summary>The character of every phrase of a current file, or null.</summary>
        public required IReadOnlyDictionary<string, Guid?> PhraseVoice { get; init; }
        /// <summary>What automatic recognition said about the phrases nobody labeled or answered.</summary>
        public required IReadOnlyDictionary<string, VoiceMatch> Matches { get; init; }
        public required IReadOnlyDictionary<Guid, long> Speech { get; init; }
        public required IReadOnlyDictionary<Guid, long> Unrecognized { get; init; }
        public required IReadOnlyDictionary<Guid, Dictionary<Guid, long>> VoiceSpeech { get; init; }
        public HashSet<Guid> Asking { get; } = [];
        /// <summary>D314: the characters whose answers were already enough once, as the project keeps them; and what was worked out for each
        /// character with these answers.</summary>
        public HashSet<Guid> Settled { get; init; } = [];
        public Dictionary<Guid, VoiceEnough> Enough { get; } = [];

        public PreparationRecord? Preparation(Guid itemId) => Preparations.GetValueOrDefault(itemId);

        /// <summary>D278: whose voice my answers say a phrase nobody answered is: a recognized character's, «No» (a voice I turned
        /// away: <c>Known</c> with no character), or nothing known yet (a character still learning counts as not known yet, since it
        /// needs more references). Worked out once per phrase for this recognition.</summary>
        public (bool Known, Guid? Voice) Standing(PhraseRecord phrase)
        {
            lock (_standings)
            {
                if (_standings.TryGetValue(phrase.Id, out var known)) return known;
                _nearest ??= new NearestAnswers(Data.Labels);
                var standing = (false, (Guid?)null);
                if (phrase.Vector is not null && _nearest.Nearest(phrase.Vector) is (true, var voice) && (voice is null || Recognizes(voice.Value)))
                    standing = (true, voice);
                _standings[phrase.Id] = standing;
                return standing;
            }
        }
        readonly Dictionary<string, (bool, Guid?)> _standings = new(StringComparer.Ordinal);
        NearestAnswers? _nearest;

        /// <summary>D279: the groups of my «No» answers, worked out once for this recognition.</summary>
        public List<List<LabelRecord>> RejectionGroups
        {
            get { lock (_standings) return _rejectionGroups ??= NewVoiceGroups.Group(Data.Labels); }
        }
        List<List<LabelRecord>>? _rejectionGroups;

        /// <summary>D307: what was found near each character's name, worked out once for this recognition and the names looked for.</summary>
        public Dictionary<Guid, NamedSearch> Named { get; } = [];

        public int References(Guid voiceId) => Models.TryGetValue(voiceId, out var model) ? model.References.Count : 0;

        public bool Recognizes(Guid voiceId) => References(voiceId) >= VoiceRules.MinReferences;

        public double UnrecognizedShare(Guid itemId) =>
            Speech.GetValueOrDefault(itemId) is > 0 and var speech ? Unrecognized.GetValueOrDefault(itemId) / (double)speech : 0;

        public ItemVoicesDto? ItemVoices(Guid itemId)
        {
            if (!Current.Contains(itemId)) return null;
            var speech = Speech.GetValueOrDefault(itemId);
            var heard = VoiceSpeech.GetValueOrDefault(itemId) ?? [];
            var names = heard.Where(v => v.Value >= Math.Max(1500, speech * 0.05) && Voices.ContainsKey(v.Key))
                .OrderByDescending(v => v.Value).Select(v => Voices[v.Key].Name).ToList();
            // The Sources column (53 A) still shows the speech nobody recognizes where it matters: a file that
            // asks the single-voice question, or one with more than a quarter of it once a character is
            // recognized. D90 removed only the left-panel notice for those files.
            var worth = Asking.Contains(itemId) || !Answers.ContainsKey(itemId) && Voices.Keys.Any(Recognizes)
                && UnrecognizedShare(itemId) > VoiceRules.UnrecognizedShare;
            return new ItemVoicesDto(names, speech, Unrecognized.GetValueOrDefault(itemId), worth);
        }
    }

    void InvalidateRecognition()
    {
        lock (_voicesSync)
        {
            _recognitionVersion++;
            _recognitionCache = null;
        }
    }

    /// <summary>Recognition of the open project changed (Settings' strictness): tell its pages.</summary>
    void RaiseOpenVoices()
    {
        Guid? project;
        lock (_acquisitionSync) project = _openProject;
        if (project is { } id)
        {
            RaiseVoices(id);
            RaiseSources(id);
        }
    }

    /// <summary>The project's recognition, from the cache while nothing it depends on changed: the voices
    /// data (any write invalidates it) and the sources as they are now (files added, copied again,
    /// renamed, or their states), compared by a short signature (review 6). Called inside the Engine's lock.</summary>
    Recognition RecognitionFor(Guid projectId, string folder, ProjectSources? sources = null)
    {
        sources ??= ProjectStore.ReadSources(folder);
        var signature = SourcesSignature(sources);
        int version;
        lock (_voicesSync)
        {
            if (_recognitionCache is { } cache && cache.Project == projectId && cache.Version == _recognitionVersion && cache.Sources == signature)
                return cache.Value;
            version = _recognitionVersion;
        }
        // M2: the voices data without its phrases, then each file's phrases from what is kept, read again only for files prepared
        // again (or given their style) since; the matches of a file are kept for the answers they were worked out with.
        var light = ProjectStore.ReadVoices(folder, withPhrases: false);
        var files = FilesFor(projectId, folder, light.Preparations);
        var value = BuildRecognition(sources, light with { Phrases = AllPhrases(files) }, files);
        value.Settled.UnionWith(ReadSettled(folder));
        lock (_voicesSync)
            if (version == _recognitionVersion) _recognitionCache = (projectId, version, signature, value);
        return value;
    }

    /// <summary>M2: one file's phrases as stored, read once for each preparation (and style run) of it, with the matches recognition
    /// worked out for them, for the last few sets of answers (now, before the last answers for the meter).</summary>
    sealed class FileVoices(Guid item, string stamp, IReadOnlyList<PhraseRecord> phrases)
    {
        public Guid Item { get; } = item;
        public string Stamp { get; } = stamp;
        public IReadOnlyList<PhraseRecord> Phrases { get; } = phrases;
        readonly List<(string Key, VoiceMatch?[] Matches)> _matches = [];
        ulong[]? _runs;

        /// <summary>M7.4: the runs of five words said in the file, worked out once for its phrases (two threads at once work out the same).</summary>
        public ulong[] Runs => _runs ??= TextRepeats.Runs(Phrases.OrderBy(p => p.StartMs).Select(p => p.Text));

        public VoiceMatch?[]? MatchesFor(string key)
        {
            foreach (var (k, matches) in _matches)
                if (k == key) return matches;
            return null;
        }

        public void Keep(string key, VoiceMatch?[] matches)
        {
            _matches.RemoveAll(m => m.Key == key);
            _matches.Add((key, matches));
            if (_matches.Count > 2) _matches.RemoveAt(0);
        }
    }

    (Guid Project, Dictionary<Guid, FileVoices> Files)? _voiceFiles;
    /// <summary>Counts each file's style runs, so a file given its style is read again (M2).</summary>
    readonly Dictionary<(Guid Project, Guid Item), int> _styleRuns = [];

    /// <summary>The project's prepared files (any preparation record) with their phrases, ordered as the store orders phrases.</summary>
    List<FileVoices> FilesFor(Guid projectId, string folder, IReadOnlyList<PreparationRecord> preparations)
    {
        lock (_voicesSync)
        {
            var known = _voiceFiles is { } kept && kept.Project == projectId ? kept.Files : [];
            var wanted = new Dictionary<Guid, string>();
            foreach (var p in preparations)
                wanted[p.ItemId] = string.Create(System.Globalization.CultureInfo.InvariantCulture,
                    $"{p.Identity}|{p.State}|{p.PreparedUtc:O}|{_styleRuns.GetValueOrDefault((projectId, p.ItemId))}");
            var stale = wanted.Where(w => !known.TryGetValue(w.Key, out var file) || file.Stamp != w.Value).Select(w => w.Key).ToList();
            if (stale.Count > 0)
            {
                var read = ProjectStore.ReadPhrases(folder, stale);
                foreach (var id in stale) known[id] = new FileVoices(id, wanted[id], read.GetValueOrDefault(id) ?? []);
            }
            foreach (var id in known.Keys.Where(k => !wanted.ContainsKey(k)).ToList()) known.Remove(id);
            _voiceFiles = (projectId, known);
            return [.. known.Values.OrderBy(f => f.Item.ToString("D"), StringComparer.Ordinal)];
        }
    }

    static List<PhraseRecord> AllPhrases(IReadOnlyList<FileVoices> files)
    {
        var all = new List<PhraseRecord>(files.Sum(f => f.Phrases.Count));
        foreach (var file in files) all.AddRange(file.Phrases);
        return all;
    }

    /// <summary>What recognition's matches depend on besides the phrase: the characters' strictness and references, every answer with
    /// its fingerprint and style, and Settings' values; two builds with the same key match every phrase alike.</summary>
    static string SpaceKey(ProjectVoicesData data, ProcessingSettingsDto defaults, Guid? overrideVoice, double overrideMin, double overrideMargin)
    {
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        void Text(string value) => hash.AppendData(System.Text.Encoding.UTF8.GetBytes(value + "|"));
        Text(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{defaults.VoiceMinSimilarity:R}/{defaults.VoiceMargin:R}/{overrideVoice}/{overrideMin:R}/{overrideMargin:R}"));
        foreach (var v in data.Voices) Text(string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{v.Id}/{v.MinSimilarity:R}/{v.Margin:R}"));
        foreach (var l in data.Labels)
        {
            Text($"{l.PhraseId}/{l.ItemId}/{l.Kind}/{l.VoiceId}");
            if (l.Vector is not null) hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(l.Vector.AsSpan()));
            Text("s");
            if (l.Style is not null) hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(l.Style.AsSpan()));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    static string SourcesSignature(ProjectSources sources)
    {
        var text = new System.Text.StringBuilder();
        foreach (var s in sources.Sources) text.Append(s.Id).Append(s.Name).Append(s.ManualLanguage).Append(s.RangeStartMs).Append(s.RangeEndMs).Append('|');
        foreach (var i in sources.Items)
            text.Append(i.Id).Append(i.Name).Append(i.State).Append(i.AudioSha256).Append(i.AudioFile).Append(i.ManualLanguage).Append(i.DetectedLanguage).Append('|');
        return Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text.ToString())));
    }

    Recognition BuildRecognition(ProjectSources sources, ProjectVoicesData data, IReadOnlyList<FileVoices> files, Guid? overrideVoice = null, double overrideMin = 0,
        double overrideMargin = 0, bool withPrevious = true)
    {
        var defaults = ReadProcessing();
        var preparations = data.Preparations.ToDictionary(p => p.ItemId);
        var sourceOf = sources.Sources.ToDictionary(s => s.Id);
        var current = new HashSet<Guid>();
        foreach (var item in sources.Items)
            if (item.State == SourceItemState.Ready && !item.Excluded && sourceOf.TryGetValue(item.SourceId, out var source)
                && preparations.TryGetValue(item.Id, out var preparation) && preparation.State == PreparationState.Prepared && IsCurrent(source, item, preparation))
                current.Add(item.Id);
        var voices = data.Voices.ToDictionary(v => v.Id);
        var (strictness, models, usable, others, against, classifier) = Models(data, defaults, overrideVoice, overrideMin, overrideMargin);
        var labels = data.Labels.ToDictionary(l => l.PhraseId);
        var answers = data.Answers.ToDictionary(a => a.ItemId);
        // M2: sized for every phrase at once (a project of 640,000 phrases grew them twenty times over).
        var phraseCount = files.Sum(f => current.Contains(f.Item) ? f.Phrases.Count : 0);
        var phraseVoice = new Dictionary<string, Guid?>(phraseCount);
        var matches = new Dictionary<string, VoiceMatch>(phraseCount);
        var speech = new Dictionary<Guid, long>();
        var unrecognized = new Dictionary<Guid, long>();
        var voiceSpeech = new Dictionary<Guid, Dictionary<Guid, long>>();
        var fileMatches = MatchFiles(files, current, SpaceKey(data, defaults, overrideVoice, overrideMin, overrideMargin),
            () => new MatchSpace(usable, models, others, against, classifier), keep: overrideVoice is null);
        foreach (var file in files)
        {
            if (!fileMatches.TryGetValue(file.Item, out var fileMatch)) continue;
            for (var index = 0; index < file.Phrases.Count; index++)
            {
            var phrase = file.Phrases[index];
            Guid? voice = null;
            // A reference or «con ruido» (D92) is its character's; only references shape the voice.
            if (labels.TryGetValue(phrase.Id, out var label)) voice = label.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy ? label.VoiceId : null;
            else if (answers.TryGetValue(phrase.ItemId, out var answer)) voice = answer.VoiceId;
            else if (fileMatch[index] is { } match)
            {
                matches[phrase.Id] = match;
                voice = match.VoiceId;
            }
            phraseVoice[phrase.Id] = voice;
            speech[phrase.ItemId] = speech.GetValueOrDefault(phrase.ItemId) + phrase.DurationMs;
            if (voice is { } v)
            {
                if (!voiceSpeech.TryGetValue(phrase.ItemId, out var heard)) voiceSpeech[phrase.ItemId] = heard = [];
                heard[v] = heard.GetValueOrDefault(v) + phrase.DurationMs;
            }
            else unrecognized[phrase.ItemId] = unrecognized.GetValueOrDefault(phrase.ItemId) + phrase.DurationMs;
            }
        }
        // The meter (D93) needs recognition without the project's last answers; M2: only when the meter is read, and only which phrases
        // it gave each character.
        Func<EarlierRecognition?>? previous = withPrevious && overrideVoice is null && data.Labels.Count >= VoiceRules.LearningAnswers && usable.Count > 0
            ? () => Earlier(data with { Labels = data.Labels.OrderBy(l => l.LabeledUtc).SkipLast(VoiceRules.LearningAnswers).ToList() }, defaults, files, current)
            : null;
        var recognition = new Recognition
        {
            Files = files, Sources = sources, Data = data, Preparations = preparations, Current = current, Voices = voices, Models = models,
            Strictness = strictness, Labels = labels, Answers = answers, PhraseVoice = phraseVoice, Matches = matches,
            Speech = speech, Unrecognized = unrecognized, VoiceSpeech = voiceSpeech, PreviousBuilder = previous,
        };
        foreach (var item in Questions(recognition)) recognition.Asking.Add(item);
        return recognition;
    }

    /// <summary>The characters as recognition sees them from the answers: their strictness (their own, or automatic, D91), their models,
    /// the ones that recognize, the rejections (D237) and the project's classifier (D234).</summary>
    (Dictionary<Guid, (double, double, bool)> Strictness, Dictionary<Guid, VoiceModel> Models, List<VoiceModel> Usable, List<float[]> Others,
        Dictionary<Guid, IReadOnlyList<float[]>> Against, VoiceClassifier? Classifier)
        Models(ProjectVoicesData data, ProcessingSettingsDto defaults, Guid? overrideVoice, double overrideMin, double overrideMargin)
    {
        var referencesOf = data.Voices.ToDictionary(v => v.Id, v =>
            (IReadOnlyList<float[]>)data.Labels.Where(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == v.Id && l.Vector is not null).Select(l => l.Vector!).ToList());
        var (others, against) = Rejections(data.Labels);
        // A character without its own values follows the automatic strictness (D91), from Settings' values; a «No» said on its own
        // suggestions counts against it (D237).
        var strictness = data.Voices.ToDictionary(v => v.Id, v => v.Id == overrideVoice
            ? (overrideMin, overrideMargin, false)
            : v.MinSimilarity is { } own ? (own, v.Margin ?? defaults.VoiceMargin, false)
            : (AutoStrictness.Minimum(referencesOf[v.Id], [.. others, .. against.GetValueOrDefault(v.Id) ?? []], defaults.VoiceMinSimilarity), defaults.VoiceMargin, true));
        var models = data.Voices.ToDictionary(v => v.Id, v => new VoiceModel(v.Id, referencesOf[v.Id], strictness[v.Id].Item1, strictness[v.Id].Item2));
        var usable = models.Values.Where(m => m.References.Count >= VoiceRules.MinReferences).ToList();
        // D234: between characters, the project's classifier decides some of the phrases recognition leaves doubtful.
        var classifier = ClassifierFor(data, usable);
        return (strictness, models, usable, others, against, classifier);
    }

    /// <summary>M2: every current file's phrases with a fingerprint matched for one set of answers (<paramref name="key"/>), in parallel
    /// against the rejections laid out for speed; with <paramref name="keep"/>, kept with the file, so a file prepared later or a new read
    /// matches only what is new.</summary>
    static Dictionary<Guid, VoiceMatch?[]> MatchFiles(IReadOnlyList<FileVoices> files, HashSet<Guid> current, string key, Func<MatchSpace> space, bool keep)
    {
        var fileMatches = new Dictionary<Guid, VoiceMatch?[]>();
        var missing = new List<(FileVoices File, int Index)>();
        foreach (var file in files)
        {
            if (!current.Contains(file.Item)) continue;
            if (file.MatchesFor(key) is { } known) { fileMatches[file.Item] = known; continue; }
            fileMatches[file.Item] = new VoiceMatch?[file.Phrases.Count];
            for (var i = 0; i < file.Phrases.Count; i++)
                if (file.Phrases[i].Vector is not null) missing.Add((file, i));
        }
        if (missing.Count == 0) return fileMatches;
        var computed = space().MatchAll(missing.Select(m => m.File.Phrases[m.Index]).ToList());
        for (var i = 0; i < missing.Count; i++) fileMatches[missing[i].File.Item][missing[i].Index] = computed[i];
        if (keep)
            foreach (var file in missing.Select(m => m.File).Distinct()) file.Keep(key, fileMatches[file.Item]);
        return fileMatches;
    }

    /// <summary>D93's recognition before the last answers, as the meter reads it: the characters it recognized and the phrases it gave
    /// each of them by itself.</summary>
    sealed class EarlierRecognition(IReadOnlyDictionary<Guid, VoiceModel> models, IReadOnlyDictionary<Guid, HashSet<string>> phrases)
    {
        public bool Recognizes(Guid voiceId) => models.TryGetValue(voiceId, out var model) && model.References.Count >= VoiceRules.MinReferences;
        public HashSet<string> PhrasesOf(Guid voiceId) => phrases.GetValueOrDefault(voiceId) ?? [];
    }

    EarlierRecognition Earlier(ProjectVoicesData data, ProcessingSettingsDto defaults, IReadOnlyList<FileVoices> files, HashSet<Guid> current)
    {
        var (_, models, usable, others, against, classifier) = Models(data, defaults, null, 0, 0);
        var fileMatches = MatchFiles(files, current, SpaceKey(data, defaults, null, 0, 0), () => new MatchSpace(usable, models, others, against, classifier), keep: true);
        var labeled = data.Labels.Select(l => l.PhraseId).ToHashSet(StringComparer.Ordinal);
        var answered = data.Answers.Select(a => a.ItemId).ToHashSet();
        var phrases = new Dictionary<Guid, HashSet<string>>();
        foreach (var file in files)
        {
            if (!fileMatches.TryGetValue(file.Item, out var matches) || answered.Contains(file.Item)) continue;
            for (var i = 0; i < file.Phrases.Count; i++)
                if (matches[i] is { VoiceId: { } voice } && !labeled.Contains(file.Phrases[i].Id))
                    (phrases.TryGetValue(voice, out var set) ? set : phrases[voice] = new HashSet<string>(StringComparer.Ordinal)).Add(file.Phrases[i].Id);
        }
        return new EarlierRecognition(models, phrases);
    }

    /// <summary>M2: what a recognition compares the phrases nobody answered with: the recognizing characters' centroids, the rejections
    /// laid out for speed and the project's classifier (D234).</summary>
    sealed class MatchSpace(IReadOnlyList<VoiceModel> usable, IReadOnlyDictionary<Guid, VoiceModel> models, IReadOnlyList<float[]> others,
        IReadOnlyDictionary<Guid, IReadOnlyList<float[]>> against, VoiceClassifier? classifier)
    {
        readonly FingerprintSet _others = new(others);
        readonly Dictionary<Guid, FingerprintSet> _against = against.ToDictionary(a => a.Key, a => new FingerprintSet(a.Value));

        int Scratch => Math.Max(_against.Values.Select(a => a.ScratchLength).Append(_others.ScratchLength).Max(), 4 * _others.ScratchLength);

        public VoiceMatch Match(PhraseRecord phrase, float[] scratch, double? othersMax = null)
        {
            var match = VoiceMatcher.Match(phrase.Vector!, usable, _others, _against, scratch, othersMax);
            if (classifier is not null && match.BestId is { } likeliest)
                match = VoiceClassifier.Combine(match, models.GetValueOrDefault(likeliest), phrase.Vector!, phrase.Style, classifier);
            return match;
        }

        /// <summary>Every phrase's match, in their order, the phrases split among the processor's cores.</summary>
        public VoiceMatch[] MatchAll(IReadOnlyList<PhraseRecord> phrases)
        {
            var result = new VoiceMatch[phrases.Count];
            if (phrases.Count == 0) return result;
            var scratch = Scratch;
            var chunk = Math.Max(256, phrases.Count / (Environment.ProcessorCount * 8) + 1);
            Parallel.For(0, (phrases.Count + chunk - 1) / chunk, () => new float[scratch], (c, _, buffer) =>
            {
                Span<double> highest = stackalloc double[4];
                int i = c * chunk, end = Math.Min(phrases.Count, i + chunk);
                // The «No es de la lista» answers are compared four phrases at a time (M2).
                for (; i + 4 <= end; i += 4)
                {
                    _others.Max4(phrases[i].Vector!, phrases[i + 1].Vector!, phrases[i + 2].Vector!, phrases[i + 3].Vector!, highest, buffer);
                    for (var k = 0; k < 4; k++) result[i + k] = Match(phrases[i + k], buffer, highest[k]);
                }
                for (; i < end; i++) result[i] = Match(phrases[i], buffer);
                return buffer;
            }, _ => { });
            return result;
        }
    }

    /// <summary>D237: the «No es de la lista» answers with a fingerprint, split by what they say. One given in «Muestras por asignar» (no
    /// character) is «none of the list» for every character; one given on a character's suggestion only says «not this character»,
    /// so it counts against that character alone (its lead and its automatic strictness) and teaches the classifier nothing.</summary>
    internal static (List<float[]> General, Dictionary<Guid, IReadOnlyList<float[]>> Against) Rejections(IEnumerable<LabelRecord> labels)
    {
        var rejected = labels.Where(l => l.Kind == PhraseLabelKind.Other && l.Vector is not null).ToList();
        return (rejected.Where(l => l.VoiceId is null).Select(l => l.Vector!).ToList(),
            rejected.Where(l => l.VoiceId is not null).GroupBy(l => l.VoiceId!.Value)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<float[]>)g.Select(l => l.Vector!).ToList()));
    }

    readonly object _classifierSync = new();
    readonly List<(string Key, VoiceClassifier? Value)> _classifiers = [];

    /// <summary>D234: the classifier trained on the project's answered phrases (references and «con ruido» for their
    /// character, «No es de la lista» for none, but not one said on a character's suggestion, D237) that have a fingerprint and a
    /// style; null below its minimum. The last few
    /// are kept by what they were trained on, so recognition rebuilt for another reason (a file prepared, the meter's
    /// recognition before the last answers, a strictness tried) does not train again.</summary>
    VoiceClassifier? ClassifierFor(ProjectVoicesData data, IReadOnlyList<VoiceModel> usable)
    {
        var samples = data.Labels
            .Where(l => l.Vector is not null && l.Style is not null && l.Kind is PhraseLabelKind.Voice or PhraseLabelKind.Noisy or PhraseLabelKind.Other
                && (l.Kind == PhraseLabelKind.Other ? l.VoiceId is null : l.VoiceId is not null))
            .Select(l => new ClassifierSample(l.Vector!, l.Style!, l.Kind == PhraseLabelKind.Other ? null : l.VoiceId, l.ItemId))
            .ToList();
        if (usable.Count < 2 || samples.Count(s => s.Voice is null) < VoiceClassifier.MinAnswers) return null;
        var characters = usable.Select(m => m.Id).Order().ToList();
        using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        foreach (var id in characters) hash.AppendData(id.ToByteArray());
        foreach (var s in samples.OrderBy(s => s.Group).ThenBy(s => s.Voice).ThenBy(s => s.Vector[0]))
        {
            hash.AppendData(s.Group.ToByteArray());
            hash.AppendData((s.Voice ?? Guid.Empty).ToByteArray());
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(s.Vector.AsSpan()));
            hash.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes(s.Style.AsSpan()));
        }
        var key = Convert.ToHexString(hash.GetHashAndReset());
        lock (_classifierSync)
            foreach (var (k, value) in _classifiers)
                if (k == key) return value;
        var trained = VoiceClassifier.Train(samples, characters);
        lock (_classifierSync)
        {
            _classifiers.Add((key, trained));
            if (_classifiers.Count > 4) _classifiers.RemoveAt(0);
        }
        return trained;
    }

    /// <summary>Files that ask the single-voice question (D85): one voice holds nearly all their speech,
    /// nobody answered for them, the user did not say «No, hay más voces», and the confirmed voices do
    /// not already recognize them.</summary>
    static IEnumerable<Guid> Questions(Recognition r) => r.Sources.Items
        .Where(i => r.Current.Contains(i.Id) && !r.Answers.ContainsKey(i.Id) && !r.Data.Flagged(i.Id, ItemFlags.SingleVoiceDeclined)
            && r.Preparations[i.Id].LargestShare >= VoiceRules.SingleVoiceShare && r.Speech.GetValueOrDefault(i.Id) > 0
            && r.UnrecognizedShare(i.Id) > VoiceRules.UnrecognizedShare)
        .Select(i => i.Id);

    // ------------------------------------------------------------------ reading (51 A)

    /// <summary>The Voices tab: the characters, «Muestras por asignar» (<paramref name="pool"/> samples,
    /// or only one file's with <paramref name="itemId"/>, which the Desktop no longer asks for since D90),
    /// the single-voice questions and the answered sources.</summary>
    public ProjectVoicesDto GetVoices(Guid projectId, int pool = VoiceRules.SampleLimit, Guid? itemId = null)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            var questions = Questions(r).ToList();
            var asking = questions.ToHashSet();
            var visible = r.Sources.Sources.SelectMany(s => Visible(r.Sources, s.Id)).ToList();
            // Samples come from the prepared files that nobody answered for and that do not ask the question.
            var poolItems = visible.Where(i => r.Current.Contains(i.Id) && !r.Answers.ContainsKey(i.Id) && !asking.Contains(i.Id)
                && (itemId is null || i.Id == itemId)).ToList();
            var samplesOf = r.Data.Phrases.Where(p => p.SampleRank is not null).GroupBy(p => p.ItemId).ToDictionary(g => g.Key, g => g.ToList());
            var byItem = poolItems.Select(i => (samplesOf.GetValueOrDefault(i.Id) ?? [])
                    .Where(p => r.Labels.ContainsKey(p.Id) || r.PhraseVoice.GetValueOrDefault(p.Id) is null)
                    .OrderBy(p => p.SampleRank).ToList())
                .Where(list => list.Count > 0).ToList();
            var interleaved = new List<PhraseRecord>();
            for (var round = 0; byItem.Any(l => l.Count > round); round++)
                foreach (var list in byItem.Where(l => l.Count > round)) interleaved.Add(list[round]);
            // D278: the answered samples, then pool samples still to answer, in the order of PoolOrder; a tab opened again after many
            // answers still has its cards.
            var answered = interleaved.Where(p => r.Labels.ContainsKey(p.Id)).ToList();
            var take = Math.Clamp(pool, 1, 500);
            var open = PoolOrder(r, interleaved.Where(p => !r.Labels.ContainsKey(p.Id))).Take(take).ToList();
            var shown = answered.Concat(open).Select(p => Phrase(folder, r, p)).ToList();
            var voices = r.Data.Voices.Select(v => VoiceDtoOf(folder, r, v)).ToList();
            var prepared = visible.Count(i => r.Current.Contains(i.Id));
            var modelsReady = _preparer.Ready;
            var preparing = visible.Count(i => i.State == SourceItemState.Ready && i.AudioFile is not null
                && PreparationOf(projectId, r.Sources.Sources.First(s => s.Id == i.SourceId), i, r.Preparation(i.Id), modelsReady).State
                    is PreparationState.Queued or PreparationState.Transcribing or PreparationState.AnalyzingVoices);
            string? restarted;
            lock (_prepareSync)
                restarted = _prepareRestarted is { } notice && notice.Project == projectId
                    && visible.Any(i => i.Id == notice.Item) && !r.Current.Contains(notice.Item) ? notice.Name : null;
            return new ProjectVoicesDto(projectId, voices, shown, shown.Count(p => p.Label is not null), Math.Max(0, interleaved.Count - shown.Count),
                byItem.Count, questions.Select(id => Question(folder, r, id)).ToList(),
                r.Data.Answers.Where(a => r.Sources.Items.Any(i => i.Id == a.ItemId)).Select(a => AnsweredOf(r, a)).ToList(),
                prepared, visible.Count, preparing, modelsReady, VoiceRules.MinReferences, restarted, NewVoices(folder, r), EnoughOf(r, voices));
        }
    }

    /// <summary>D278: the order of the pool samples still to answer, from the files' turns (<paramref name="open"/>): first the varied
    /// samples (each file's first <see cref="VoiceRules.SampleLimit"/>) whose voice my answers do not know yet; then those my nearest
    /// answers name as a recognized character's (its suggestions show them anyway) or a voice I said «No» to; then the rest of the
    /// files' phrases, as before. Never the same voice twice in a row when another sample can come between. The order of a sample
    /// depends only on the samples before it, so «Otras 10» goes on where the first read stopped.</summary>
    static IEnumerable<PhraseRecord> PoolOrder(Recognition r, IEnumerable<PhraseRecord> open)
    {
        var later = new List<PhraseRecord>();
        var rest = new List<PhraseRecord>();
        IEnumerable<PhraseRecord> Unknown()
        {
            foreach (var phrase in open)
            {
                if (phrase.SampleRank >= VoiceRules.SampleLimit || phrase.Vector is null) rest.Add(phrase);
                else if (r.Standing(phrase).Known) later.Add(phrase);
                else yield return phrase;
            }
        }
        bool Same(PhraseRecord a, PhraseRecord b)
        {
            if (r.Standing(a) is (true, { } va) && r.Standing(b) is (true, { } vb) && va == vb) return true;
            return a.Vector is not null && b.Vector is not null && VoiceMath.Dot(a.Vector, b.Vector) >= VoiceRules.SameVoice;
        }
        foreach (var phrase in VoiceSpread.Spread(Unknown(), Same)) yield return phrase;
        foreach (var phrase in VoiceSpread.Spread(later, Same)) yield return phrase;
        foreach (var phrase in rest) yield return phrase;
    }

    /// <summary>A character's detail (51, shared): its references, suggestions that look like it, and
    /// how much of the project its strictness recognizes.</summary>
    public VoiceDetailDto GetVoice(Guid projectId, Guid voiceId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var r = RecognitionFor(projectId, folder);
            var voice = r.Voices.GetValueOrDefault(voiceId) ?? throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
            var references = r.Data.Labels.Where(l => l.Kind == PhraseLabelKind.Voice && l.VoiceId == voiceId)
                .OrderBy(l => l.LabeledUtc).Select(l => Phrase(folder, r, l)).Where(p => p is not null).Select(p => p!).ToList();
            var suggestions = Suggestions(folder, r, voiceId);
            var (named, near) = Named(folder, r, voice);
            var shown = suggestions.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
            return new VoiceDetailDto(projectId, VoiceDtoOf(folder, r, voice), references, [.. suggestions, .. near.Where(n => !shown.Contains(n.Id))], Count(r, voiceId), named);
        }
    }

    /// <summary>The character of every phrase of the project's prepared files (the live check compares it
    /// with a known truth).</summary>
    internal IReadOnlyDictionary<string, Guid?> PhraseVoices(Guid projectId)
    {
        lock (_sync) return RecognitionFor(projectId, ProjectFolder(projectId)).PhraseVoice;
    }

    /// <summary>D234: what automatic recognition said about each phrase nobody labeled or answered (the live check
    /// compares two runs).</summary>
    internal IReadOnlyDictionary<string, VoiceMatch> PhraseMatches(Guid projectId)
    {
        lock (_sync) return RecognitionFor(projectId, ProjectFolder(projectId)).Matches;
    }

    /// <summary>M2: what recognition says about every phrase of the prepared files, for comparing two builds of it (the live check): the
    /// character it is, and for the phrases recognition decides itself, the likeliest character, its score, its lead and whether the
    /// phrase is doubtful for it.</summary>
    internal IReadOnlyList<(string Phrase, Guid? Voice, Guid? Best, double Score, double Lead, bool Doubtful)> RecognitionSnapshot(Guid projectId)
    {
        lock (_sync)
        {
            var r = RecognitionFor(projectId, ProjectFolder(projectId));
            return r.PhraseVoice.Select(p => r.Matches.TryGetValue(p.Key, out var m)
                    ? (p.Key, p.Value, m.BestId, m.BestScore, m.Lead, m.BestId is { } b && r.Models.TryGetValue(b, out var model) && VoiceMatcher.Doubtful(m, model))
                    : (p.Key, p.Value, (Guid?)null, double.NaN, double.NaN, false))
                .OrderBy(p => p.Key, StringComparer.Ordinal).ToList();
        }
    }

    /// <summary>M2: the cost of a project's first extraction read, part by part, from nothing kept (timings of the live check).</summary>
    internal string FirstReadParts(Guid projectId)
    {
        var text = new System.Text.StringBuilder();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        void Step(string name)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"{name} {watch.Elapsed.TotalMilliseconds:0} ms; ");
            watch.Restart();
        }
        ForgetRecognition();
        lock (_inventories) { _inventories.Clear(); _inventoryParts = null; }
        lock (_sync)
        {
            var project = Readable(Find(RequireRoot(), projectId));
            var light = ProjectStore.ReadVoices(project.Folder, withPhrases: false);
            Step("the voices without phrases");
            FilesFor(projectId, project.Folder, light.Preparations);
            Step("the phrases");
            var r = RecognitionFor(projectId, project.Folder);
            Step("recognition from them");
            var phrases = r.Files.SelectMany(f => f.Phrases).Where(p => p.Vector is not null).ToList();
            var (_, models, usable, others, against, classifier) = Models(r.Data, ReadProcessing(), null, 0, 0);
            Step("the phrases and the models");
            new MatchSpace(usable, models, others, against, classifier).MatchAll(phrases);
            Step($"matching {phrases.Count} phrases with {others.Count} rejections");
            _ = r.Previous;
            Step("meter's earlier recognition");
            var clips = ProjectStore.ReadClipVoices(project.Folder);
            Step("clips for the inventories");
            PartsWordsTicks = PartsPeaksTicks = PartsCutTicks = PartsPhrases = 0;
            PrefetchInventories(projectId, project.Folder, r, r.Voices.Keys, clips);
            Step(string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"inventories' parts ({PartsPhrases} phrases; summed over the cores: words {PartsWordsTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0} ms, peaks {PartsPeaksTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0} ms, cutting {PartsCutTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency:0} ms)"));
            foreach (var voice in r.Voices.Values) InventoryOf(projectId, project.Folder, r, voice.Id, clips);
            Step("inventories put together");
            GetExtraction(projectId);
            Step("the extraction read with all that kept");
        }
        return text.ToString();
    }

    /// <summary>M2: recognition is worked out again at the next read, from the files' phrases and matches it keeps (timings).</summary>
    internal void InvalidateRecognitionForTests() => InvalidateRecognition();

    /// <summary>D234: recognition and the trained classifiers are forgotten, so the next read builds them again (timings).</summary>
    internal void ForgetRecognition()
    {
        InvalidateRecognition();
        lock (_voicesSync) _voiceFiles = null;
        lock (_classifierSync) _classifiers.Clear();
    }

    /// <summary>What a strictness would recognize for one character, before it is chosen (D87 point 8).</summary>
    public VoiceCountDto GetVoiceCount(Guid projectId, Guid voiceId, double minSimilarity, double margin)
    {
        CheckStrictness(minSimilarity, margin);
        lock (_sync)
        {
            var r = RecognitionFor(projectId, ProjectFolder(projectId));
            if (r.Data.Voices.All(v => v.Id != voiceId)) throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
            return Count(BuildRecognition(r.Sources, r.Data, r.Files, voiceId, minSimilarity, margin), voiceId);
        }
    }

    static VoiceDto VoiceDtoOf(string folder, Recognition r, VoiceRecord v)
    {
        var references = r.References(v.Id);
        var answered = r.Data.Answers.Count(a => a.VoiceId == v.Id);
        var state = references >= VoiceRules.MinReferences ? VoiceState.Recognized
            : references > 0 ? VoiceState.NeedsMore
            : answered > 0 ? VoiceState.AnsweredOnly : VoiceState.NoReferences;
        var (min, margin, automatic) = r.Strictness[v.Id];
        return new VoiceDto(v.Id, v.Name, references, state, new VoiceStrictnessDto(min, margin, automatic), answered, Security(r, v.Id), Learning(r, v.Id),
            SearchesName(r, v), Enough(folder, r, v.Id), Progress(folder, r, v.Id));
    }

    /// <summary>D314: whether a character needs more answers. The doubtful phrases do not count: they never reach zero, and go up and down
    /// with the automatic strictness. Nor does <see cref="Learning"/> once it was high enough: it compares only my last answers, so it goes
    /// down again when they teach something, and the notice came and went with each one. Only taking answers back withdraws it.</summary>
    static VoiceEnough Enough(string folder, Recognition r, Guid voiceId)
    {
        if (r.Enough.TryGetValue(voiceId, out var known)) return known;
        var references = r.References(voiceId);
        var before = r.Settled.Contains(voiceId);
        var could = r.Recognizes(voiceId) && references >= VoiceRules.EnoughReferences;
        var settled = could && (before || Learning(r, voiceId) >= VoiceRules.EnoughSettled);
        var nothing = !settled && r.Recognizes(voiceId) && references < VoiceRules.EnoughAnyway && !HasSuggestions(r, voiceId);
        // Nothing left to answer is enough too, and stays so when a later answer or a new file brings something.
        if ((settled || could && nothing) != before) KeepSettled(folder, r, voiceId, !before);
        return r.Enough[voiceId] = !r.Recognizes(voiceId) ? VoiceEnough.Missing
            : references >= VoiceRules.EnoughAnyway ? VoiceEnough.Many
            : settled ? VoiceEnough.Settled
            : nothing ? VoiceEnough.NothingLeft
            : references >= VoiceRules.EnoughReferences ? VoiceEnough.Almost : VoiceEnough.More;
    }

    /// <summary>The project setting with the characters whose answers were enough once, as a JSON list of ids.</summary>
    internal const string SettledKey = "voices_enough";

    static HashSet<Guid> ReadSettled(string folder)
    {
        try { return ProjectStore.ReadSetting(folder, SettledKey) is { } json ? JsonSerializer.Deserialize<HashSet<Guid>>(json) ?? [] : []; }
        catch (JsonException) { return []; }
    }

    static void KeepSettled(string folder, Recognition r, Guid voiceId, bool settled)
    {
        if (settled) r.Settled.Add(voiceId);
        else r.Settled.Remove(voiceId);
        r.Settled.IntersectWith(r.Voices.Keys);
        // It is written while the page is read: a library that cannot be written to still shows it.
        try { ProjectStore.WriteSetting(folder, SettledKey, r.Settled.Count == 0 ? null : JsonSerializer.Serialize(r.Settled.Order())); }
        catch (ClipperException) { }
    }

    /// <summary>D314: how far a character's answers are from enough, 0–1, for the bar of its page and Extraction's list: a tenth for each
    /// reference it needs, then a little more for each one until they settle, and 1 with enough. Answering never takes it down. Null while
    /// it is not recognized.</summary>
    static double? Progress(string folder, Recognition r, Guid voiceId)
    {
        var references = r.References(voiceId);
        const int Least = VoiceRules.EnoughReferences, Many = VoiceRules.EnoughAnyway;
        return Enough(folder, r, voiceId) switch
        {
            VoiceEnough.Missing => r.Data.Answers.Any(a => a.VoiceId == voiceId) && references == 0 ? 1 : null,
            >= VoiceEnough.Settled => 1,
            VoiceEnough.More => Math.Round(references / (double)Least, 2),
            _ => Math.Round(0.91 + 0.08 * (references - Least) / (Many - 1 - Least), 2),
        };
    }

    /// <summary>D314: how many characters need no more answers, the one they help most, and what all of them recognize once none does.
    /// The next one is the one with the fewest references among those with something to answer on their own page.</summary>
    static VoicesEnoughDto EnoughOf(Recognition r, IReadOnlyList<VoiceDto> voices)
    {
        static bool Ready(VoiceDto v) => v.Enough >= VoiceEnough.Settled || v.State == VoiceState.AnsweredOnly;
        var next = voices.Where(v => !Ready(v)).OrderBy(v => v.State == VoiceState.NoReferences && !v.SearchesName).ThenBy(v => v.References).FirstOrDefault();
        var ready = voices.Count(Ready);
        return new VoicesEnoughDto(VoiceRules.EnoughReferences, VoiceRules.EnoughSettled, VoiceRules.EnoughAnyway, VoiceClassifier.MinAnswers,
            ready, next?.Id, ready > 0 && next is null ? CountAll(r) : null);
    }

    /// <summary>How little the last answers changed (D93): of the phrases recognition gives the character by itself now, the share
    /// the project's last answers left as they were (given before and now); references, «con ruido» and whole
    /// answered sources are left out, since they never change (review). A phrase it already had and I confirmed did
    /// not change either (D314): counted as a change, few phrases could never reach the top. Null until it was already
    /// recognized before those answers. To the hundredth, as it is shown, so the rule and the page never disagree.</summary>
    static double? Learning(Recognition r, Guid voiceId)
    {
        if (!r.Recognizes(voiceId) || r.Previous is not { } before || !before.Recognizes(voiceId)) return null;
        var now = r.MatchedTo(voiceId);
        var then = before.PhrasesOf(voiceId);
        if (now.Count == 0) return null;
        var changed = now.Count(p => !then.Contains(p)) + then.Count(p => r.PhraseVoice.GetValueOrDefault(p) != voiceId);
        return Math.Round(Math.Clamp(1 - changed / (double)now.Count, 0, 1), 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>The meter (D91): of the phrases recognition decides on its own that look like the character
    /// (recognized as it, or doubtful for it), the share recognized; 1 when nothing is left undecided
    /// (everything like it is confirmed, review 7); null while it is not recognized.</summary>
    static double? Security(Recognition r, Guid voiceId)
    {
        if (!r.Recognizes(voiceId) || !r.Models.TryGetValue(voiceId, out var model)) return null;
        int recognized = 0, doubtful = 0;
        foreach (var match in r.Matches.Values)
        {
            if (match.VoiceId == voiceId) recognized++;
            else if (VoiceMatcher.Doubtful(match, model)) doubtful++;
        }
        return recognized + doubtful == 0 ? 1.0 : Math.Round(recognized / (double)(recognized + doubtful), 3);
    }

    static VoiceCountDto Count(Recognition r, Guid voiceId)
    {
        var phrases = r.Data.Phrases.Where(p => r.PhraseVoice.TryGetValue(p.Id, out var v) && v == voiceId).ToList();
        var model = r.Models.GetValueOrDefault(voiceId);
        var doubtful = model is null ? 0 : r.Matches.Values.Count(m => VoiceMatcher.Doubtful(m, model));
        return new VoiceCountDto(phrases.Count, phrases.Sum(p => p.DurationMs), phrases.Select(p => p.ItemId).Distinct().Count(), doubtful);
    }

    /// <summary>What every character recognizes together, as <see cref="Count"/> counts one (D314).</summary>
    static VoiceCountDto CountAll(Recognition r)
    {
        var phrases = r.Data.Phrases.Where(p => r.PhraseVoice.GetValueOrDefault(p.Id) is not null).ToList();
        return new VoiceCountDto(phrases.Count, phrases.Sum(p => p.DurationMs), phrases.Select(p => p.ItemId).Distinct().Count(),
            r.Matches.Values.Count(m => r.Models.Values.Any(model => VoiceMatcher.Doubtful(m, model))));
    }

    /// <summary>A character's suggestions, which learn from every answer (D90): first phrases that look like
    /// it and nobody attributed to anyone, most alike first; then a few phrases already attributed to it,
    /// one per file, least alike first, to catch a voice that slipped in. From prepared files nobody
    /// answered for; never a phrase confirmed for a character. A phrase marked «No es de la lista» from
    /// this character's suggestions is not suggested to it again, but may be to another character; one
    /// marked in «Muestras por asignar» is suggested only to a character added after it was marked: a new
    /// character starts its confirmations from zero. D278: a doubtful phrase my nearest answers name as a «No» that
    /// counts against this character, or another character's reference, is not suggested either, so after a few
    /// «No» to one other voice the suggestions go on to different phrases (the Nixon case).</summary>
    static List<PhraseDto> Suggestions(string folder, Recognition r, Guid voiceId)
    {
        if (!r.Models.TryGetValue(voiceId, out var model) || model.References.Count == 0) return [];
        var (min, _, _) = r.Strictness[voiceId];
        var candidates = r.Data.Phrases
            .Where(p => SuggestionLength(p) && MaySuggest(r, voiceId, p))
            .Select(p => (Phrase: p, Score: VoiceMath.Dot(p.Vector!, model.Centroid)))
            .ToList();
        var nearest = AnswersAgainst(r, voiceId);
        bool Elsewhere(PhraseRecord phrase) => nearest.Nearest(phrase.Vector!) is (true, var voice) && voice != voiceId;
        var doubtful = candidates
            .Where(x => r.PhraseVoice.GetValueOrDefault(x.Phrase.Id) is null && x.Score >= min - VoiceRules.DoubtfulBand)
            .OrderByDescending(x => x.Score).Where(x => !Elsewhere(x.Phrase)).Take(VoiceRules.SuggestionLimit)
            .Select(x => Phrase(folder, r, x.Phrase) with { Similarity = Math.Round(x.Score, 3) });
        var attributed = candidates
            .Where(x => !r.Labels.ContainsKey(x.Phrase.Id) && r.PhraseVoice.GetValueOrDefault(x.Phrase.Id) == voiceId)
            .GroupBy(x => x.Phrase.ItemId).Select(g => g.MinBy(x => x.Score))
            .OrderBy(x => x.Score).Take(VoiceRules.AttributedLimit)
            .Select(x => Phrase(folder, r, x.Phrase) with { Similarity = Math.Round(x.Score, 3), Attributed = true });
        return [.. doubtful, .. attributed];
    }

    static bool SuggestionLength(PhraseRecord p) => p.DurationMs is >= (long)(VoiceRules.SampleMin * 1000) and <= (long)(VoiceRules.SampleMax * 1000);

    /// <summary>Whether <see cref="Suggestions"/> would bring any (D314): a phrase of theirs to check, found at once in nearly every
    /// project, or else a doubtful one.</summary>
    static bool HasSuggestions(Recognition r, Guid voiceId)
    {
        if (!r.Models.TryGetValue(voiceId, out var model) || model.References.Count == 0) return false;
        var open = r.Data.Phrases.Where(p => SuggestionLength(p) && MaySuggest(r, voiceId, p));
        if (open.Any(p => !r.Labels.ContainsKey(p.Id) && r.PhraseVoice.GetValueOrDefault(p.Id) == voiceId)) return true;
        var (min, _, _) = r.Strictness[voiceId];
        var nearest = AnswersAgainst(r, voiceId);
        return open.Any(p => r.PhraseVoice.GetValueOrDefault(p.Id) is null && VoiceMath.Dot(p.Vector!, model.Centroid) >= min - VoiceRules.DoubtfulBand
            && !(nearest.Nearest(p.Vector!) is (true, var voice) && voice != voiceId));
    }

    /// <summary>A phrase that may be suggested to a character: with a steady fingerprint, of a prepared file nobody answered for, and
    /// not answered in a way that keeps it from this character.</summary>
    static bool MaySuggest(Recognition r, Guid voiceId, PhraseRecord p) =>
        r.Current.Contains(p.ItemId) && p.Vector is not null && !p.Unstable && !r.Answers.ContainsKey(p.ItemId)
        && (!r.Labels.TryGetValue(p.Id, out var label) || label.Kind == PhraseLabelKind.Other
            && (label.VoiceId is { } from ? from != voiceId : label.LabeledUtc < r.Voices[voiceId].CreatedUtc));

    /// <summary>The answers that tell a character's phrases from others: every reference, and the «No» that count against it (on its
    /// suggestions, or in «Muestras por asignar» once it existed).</summary>
    static NearestAnswers AnswersAgainst(Recognition r, Guid voiceId) => new(r.Data.Labels.Where(l => l.Kind != PhraseLabelKind.Other
        || (l.VoiceId is { } against ? against == voiceId : l.LabeledUtc >= r.Voices[voiceId].CreatedUtc)));

    SingleVoiceQuestionDto Question(string folder, Recognition r, Guid itemId)
    {
        var item = r.Sources.Items.First(i => i.Id == itemId);
        var source = r.Sources.Sources.First(s => s.Id == item.SourceId);
        var phrases = r.Data.Phrases.Where(p => p.ItemId == itemId).ToList();
        var samples = phrases.Where(p => p.SampleRank is not null).OrderBy(p => p.SampleRank).Take(3).Select(p => Phrase(folder, r, p)).ToList();
        // A character whose references resemble the file's voice is proposed by name.
        Guid? suggested = null;
        var vectors = phrases.Where(p => p.Vector is not null).Select(p => p.Vector!).ToList();
        if (vectors.Count > 0)
        {
            var center = VoiceMath.Normalize(VoiceMath.Mean(vectors));
            var best = r.Models.Values.Where(m => m.References.Count > 0)
                .Select(m => (m.Id, Score: VoiceMath.Dot(center, m.Centroid))).OrderByDescending(x => x.Score).FirstOrDefault();
            if (best.Id != Guid.Empty && best.Score >= r.Strictness[best.Id].Min) suggested = best.Id;
        }
        return new SingleVoiceQuestionDto(itemId, item.Name, source.Id, source.Name, source.Kind, samples, suggested);
    }

    static AnsweredItemDto AnsweredOf(Recognition r, AnswerRecord answer)
    {
        var item = r.Sources.Items.First(i => i.Id == answer.ItemId);
        var source = r.Sources.Sources.First(s => s.Id == item.SourceId);
        return new AnsweredItemDto(item.Id, item.Name, source.Id, source.Name, answer.VoiceId);
    }

    static PhraseDto Phrase(string folder, Recognition r, PhraseRecord p)
    {
        var item = r.Sources.Items.First(i => i.Id == p.ItemId);
        var source = r.Sources.Sources.First(s => s.Id == item.SourceId);
        var label = r.Labels.GetValueOrDefault(p.Id);
        var (playStart, playEnd) = PlayWindow(r, p.Id, p.StartMs, p.EndMs, item.DurationMs);
        return new PhraseDto(p.Id, item.Id, item.Name, source.Id, source.Name, p.StartMs, p.EndMs, p.Text,
            item.AudioFile is null ? null : AudioPath(folder, item.AudioFile), label?.Kind, label?.VoiceId, PlayStartMs: playStart, PlayEndMs: playEnd);
    }

    /// <summary>What a sample plays (D94): 0.10 s before its start and 0.25 s after its end, never into the
    /// previous or next phrase of its file, nor before 0 or past the file's end.</summary>
    static (long Start, long End) PlayWindow(Recognition r, string phraseId, long start, long end, long? duration)
    {
        var (previousEnd, nextStart) = r.Neighbours.GetValueOrDefault(phraseId);
        var playStart = Math.Max(Math.Max(0, start - VoiceRules.PlayLeadMs), Math.Min(start, previousEnd ?? 0));
        var playEnd = end + VoiceRules.PlayTailMs;
        if (nextStart is { } next) playEnd = Math.Min(playEnd, Math.Max(end, next));
        if (duration is { } length) playEnd = Math.Min(playEnd, Math.Max(end, length));
        return (playStart, playEnd);
    }

    static PhraseDto? Phrase(string folder, Recognition r, LabelRecord l)
    {
        var item = r.Sources.Items.FirstOrDefault(i => i.Id == l.ItemId);
        if (item is null) return null;
        var source = r.Sources.Sources.First(s => s.Id == item.SourceId);
        var (playStart, playEnd) = PlayWindow(r, l.PhraseId, l.StartMs, l.EndMs, item.DurationMs);
        return new PhraseDto(l.PhraseId, item.Id, item.Name, source.Id, source.Name, l.StartMs, l.EndMs, l.Text,
            item.AudioFile is null ? null : AudioPath(folder, item.AudioFile), l.Kind, l.VoiceId, PlayStartMs: playStart, PlayEndMs: playEnd);
    }

    // ------------------------------------------------------------------ characters

    /// <summary>Names are unique in the project and safe in a file name, since they name the exported
    /// files (D26, D87 point 9).</summary>
    static string CheckVoiceName(string? name, IEnumerable<VoiceRecord> voices, Guid? except = null)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new ClipperException(ErrorCodes.VoiceNameEmpty);
        if (trimmed.Length > VoiceNameMaxLength)
            throw new ClipperException(ErrorCodes.VoiceNameTooLong, trimmed, ClipperException.Arg("max", VoiceNameMaxLength.ToString(CultureInfo.InvariantCulture)));
        // L1: Windows' rules on every OS, since the exported files go to Overlay on Windows (D140).
        if (trimmed.Any(ProjectName.IsInvalidNameChar) || trimmed.EndsWith('.') || ProjectName.IsReservedDeviceName(trimmed))
            throw new ClipperException(ErrorCodes.VoiceNameInvalid, trimmed, ClipperException.Arg("name", trimmed));
        if (voices.Any(v => v.Id != except && string.Equals(v.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            throw new ClipperException(ErrorCodes.VoiceNameTaken, trimmed, ClipperException.Arg("name", trimmed));
        return trimmed;
    }

    VoiceRecord NewVoice(string? name, IReadOnlyList<VoiceRecord> voices) =>
        new(Guid.NewGuid(), CheckVoiceName(name, voices), voices.Count == 0 ? 0 : voices.Max(v => v.Position) + 1, _time.GetUtcNow(), null, null);

    public VoiceDto AddVoice(Guid projectId, VoiceCreateRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false);
            var voice = NewVoice(request.Name, data.Voices);
            ProjectStore.AddVoice(folder, voice);
            Log(DiagnosticLevels.Info, EventCodes.VoiceAdded, ClipperException.Arg("name", voice.Name));
            VoicesChanged(projectId);
            return VoiceOf(projectId, folder, voice.Id);
        }
    }

    public VoiceDto RenameVoice(Guid projectId, Guid voiceId, VoiceNameRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var data = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false);
            var voice = data.Voices.FirstOrDefault(v => v.Id == voiceId) ?? throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
            var name = CheckVoiceName(request.Name, data.Voices, voiceId);
            if (name != voice.Name)
            {
                ProjectStore.RenameVoice(folder, voiceId, name);
                Log(DiagnosticLevels.Info, EventCodes.VoiceRenamed, new Dictionary<string, string> { ["from"] = voice.Name, ["to"] = name });
            }
            VoicesChanged(projectId);
            return VoiceOf(projectId, folder, voiceId);
        }
    }

    /// <summary>Removes a character (D87 point 9): its references go back to the samples to assign and
    /// its answers are undone.</summary>
    public void RemoveVoice(Guid projectId, Guid voiceId)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var voice = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false).Voices.FirstOrDefault(v => v.Id == voiceId)
                ?? throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
            ProjectStore.DeleteVoice(folder, voiceId);
            Log(DiagnosticLevels.Info, EventCodes.VoiceRemoved, ClipperException.Arg("name", voice.Name));
            VoicesChanged(projectId);
        }
    }

    static void CheckStrictness(double minSimilarity, double margin)
    {
        if (minSimilarity is < ProcessingLimits.MinSimilarityLow - 1e-9 or > ProcessingLimits.MinSimilarityHigh + 1e-9
            || margin is < ProcessingLimits.MarginLow - 1e-9 or > ProcessingLimits.MarginHigh + 1e-9)
            throw new ClipperException(ErrorCodes.SettingsOutOfRange, $"{minSimilarity}/{margin}");
    }

    /// <summary>A character's own strictness (D15); null values follow Settings again.</summary>
    public VoiceDto SetVoiceStrictness(Guid projectId, Guid voiceId, VoiceStrictnessRequest request)
    {
        if (request.MinSimilarity is { } min && request.Margin is { } margin) CheckStrictness(min, margin);
        else if (request.MinSimilarity is not null || request.Margin is not null)
            throw new ClipperException(ErrorCodes.InvalidRequest, "both values or neither");
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var voice = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false).Voices.FirstOrDefault(v => v.Id == voiceId)
                ?? throw new ClipperException(ErrorCodes.VoiceNotFound, voiceId.ToString("D"));
            ProjectStore.SetVoiceStrictness(folder, voiceId,
                request.MinSimilarity is { } m ? Math.Round(m, 2) : null, request.Margin is { } g ? Math.Round(g, 2) : null);
            Log(DiagnosticLevels.Info, EventCodes.VoiceStrictnessChanged, new Dictionary<string, string>
            {
                ["name"] = voice.Name,
                ["value"] = request.MinSimilarity is null ? "default" : $"{request.MinSimilarity:0.00}/{request.Margin:0.00}",
            });
            VoicesChanged(projectId);
            return VoiceOf(projectId, folder, voiceId);
        }
    }

    // ------------------------------------------------------------------ confirming

    /// <summary>What the user says about a phrase (D87 point 4): a character's (a reference), «No es de la
    /// lista», «Varias voces», or nothing. «+ Otro personaje» creates the character with the label.</summary>
    public void SetPhraseLabel(Guid projectId, string phraseId, PhraseLabelRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            // The cached recognition holds the voices data as stored now (every write invalidates it).
            var data = RecognitionFor(projectId, folder).Data;
            var existing = data.Labels.FirstOrDefault(l => l.PhraseId == phraseId);
            var phrase = data.Phrases.FirstOrDefault(p => p.Id == phraseId);
            if (phrase is null && existing is null) throw new ClipperException(ErrorCodes.PhraseNotFound, phraseId);
            if (request.Kind is null)
            {
                ProjectStore.SetLabel(folder, phraseId, null);
                VoicesChanged(projectId);
                return;
            }
            VoiceRecord? created = null;
            Guid? voiceId = null;
            if (request.Kind == PhraseLabelKind.Other && request.VoiceId is { } from)
            {
                // «No» on a character's suggestion (D90): «No es de la lista» for every character's recognition,
                // remembering whose suggestion it was, so only that character is not suggested it again.
                if (data.Voices.All(v => v.Id != from)) throw new ClipperException(ErrorCodes.VoiceNotFound, from.ToString("D"));
                voiceId = from;
            }
            else if (request.Kind == PhraseLabelKind.Noisy)
            {
                // «Es X, con ruido» (D92) names an existing character.
                if (request.VoiceId is not { } noisy) throw new ClipperException(ErrorCodes.InvalidRequest, "a noisy phrase needs its character");
                if (data.Voices.All(v => v.Id != noisy)) throw new ClipperException(ErrorCodes.VoiceNotFound, noisy.ToString("D"));
                voiceId = noisy;
            }
            else if (request.Kind == PhraseLabelKind.Voice)
            {
                if (request.VoiceId is { } id)
                {
                    if (data.Voices.All(v => v.Id != id)) throw new ClipperException(ErrorCodes.VoiceNotFound, id.ToString("D"));
                    voiceId = id;
                }
                else if (data.Voices.FirstOrDefault(v => string.Equals(v.Name, request.NewVoiceName?.Trim(), StringComparison.OrdinalIgnoreCase)) is { } same)
                    // A name that is already a character's means that character, as «Sí, todo es de X» does (review 16).
                    voiceId = same.Id;
                else
                {
                    created = NewVoice(request.NewVoiceName, data.Voices);
                    voiceId = created.Id;
                }
            }
            var label = phrase is not null
                ? new LabelRecord(phrase.Id, phrase.ItemId, request.Kind.Value, voiceId, phrase.StartMs, phrase.EndMs, phrase.Text, phrase.Vector, _time.GetUtcNow(),
                    phrase.Style)
                : existing! with { Kind = request.Kind.Value, VoiceId = voiceId, LabeledUtc = _time.GetUtcNow() };
            ProjectStore.SetLabel(folder, phraseId, label, created);
            if (created is not null) Log(DiagnosticLevels.Info, EventCodes.VoiceAdded, ClipperException.Arg("name", created.Name));
            VoicesChanged(projectId);
        }
    }

    /// <summary>«Sí, todo es de X» (D85): the whole file is the character's, by the user's word, without
    /// references. Both values null undo it («Cambiar la respuesta»).</summary>
    public void AnswerSource(Guid projectId, Guid itemId, SourceAnswerRequest request)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            var sources = ProjectStore.ReadSources(folder);
            var item = sources.Items.FirstOrDefault(i => i.Id == itemId) ?? throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            var data = ProjectStore.ReadVoices(folder, withVectors: false, withPhrases: false);
            if (request.VoiceId is null && request.NewVoiceName is null)
            {
                ProjectStore.SetAnswer(folder, itemId, null);
                VoicesChanged(projectId);
                return;
            }
            var source = sources.Sources.First(s => s.Id == item.SourceId);
            if (!IsCurrent(source, item, data.Preparations.FirstOrDefault(p => p.ItemId == itemId)))
                throw new ClipperException(ErrorCodes.ItemNotPrepared, item.Name, ClipperException.Arg("name", item.Name));
            VoiceRecord? created = null;
            Guid voiceId;
            if (request.VoiceId is { } id)
            {
                if (data.Voices.All(v => v.Id != id)) throw new ClipperException(ErrorCodes.VoiceNotFound, id.ToString("D"));
                voiceId = id;
            }
            else
            {
                // A name that is already a character's means that character.
                var same = data.Voices.FirstOrDefault(v => string.Equals(v.Name, request.NewVoiceName!.Trim(), StringComparison.OrdinalIgnoreCase));
                if (same is not null) voiceId = same.Id;
                else
                {
                    created = NewVoice(request.NewVoiceName, data.Voices);
                    voiceId = created.Id;
                }
            }
            ProjectStore.SetAnswer(folder, itemId, new AnswerRecord(itemId, voiceId, _time.GetUtcNow()), created);
            ProjectStore.SetItemFlag(folder, itemId, ItemFlags.SingleVoiceDeclined, false, _time.GetUtcNow());
            Log(DiagnosticLevels.Info, EventCodes.SourceAnswered, new Dictionary<string, string>
            {
                ["name"] = item.Name, ["voice"] = created?.Name ?? data.Voices.First(v => v.Id == voiceId).Name,
            });
            VoicesChanged(projectId);
        }
    }

    /// <summary>«No, hay más voces» on the single-voice question: its samples go to the ones to assign.</summary>
    public void DeclineSingleVoice(Guid projectId, Guid itemId) => FlagItem(projectId, itemId, ItemFlags.SingleVoiceDeclined);

    void FlagItem(Guid projectId, Guid itemId, string flag)
    {
        lock (_sync)
        {
            var folder = ProjectFolder(projectId);
            if (ProjectStore.ReadSources(folder).Items.All(i => i.Id != itemId)) throw new ClipperException(ErrorCodes.SourceNotFound, itemId.ToString("D"));
            ProjectStore.SetItemFlag(folder, itemId, flag, true, _time.GetUtcNow());
            VoicesChanged(projectId);
        }
    }

    /// <summary>After a change: recognition is worked out again, and the Voices and Sources pages told.</summary>
    void VoicesChanged(Guid projectId)
    {
        InvalidateRecognition();
        RaiseVoices(projectId);
        RaiseSources(projectId);
    }

    VoiceDto VoiceOf(Guid projectId, string folder, Guid voiceId)
    {
        var r = RecognitionFor(projectId, folder);
        return VoiceDtoOf(folder, r, r.Voices[voiceId]);
    }
}
