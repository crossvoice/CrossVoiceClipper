using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Engine.Domain;
using CrossVoiceClipper.Engine.Infrastructure.Export;
using CrossVoiceClipper.Engine.Infrastructure.Storage;

namespace CrossVoiceClipper.Engine.Application;

// D316: one tone for a character's clips, off by default. Like the levelling (D251), it is applied where a clip is heard or written, never to its
// master, so switching it off brings every clip back as it was cut.
public sealed partial class ClipperEngine
{
    const string TonePrefix = "tone:";

    /// <summary>A character's usual tone, kept with the project so every one of its clips is brought to the same one: taken again only when its
    /// clips have doubled, up to <see cref="ClipTone.MaxClips"/>, so a clip more does not move the others nor write a whole export again.</summary>
    internal sealed record UsualTone(int Clips, double[] Bands)
    {
        /// <summary>What an export's encoding key says of it (D118).</summary>
        public string Key => ClipTone.Revision + "-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(Bands))))[..8];

        public bool Enough(int clips) => Clips >= ClipTone.MaxClips || clips < 2 * Clips;
    }

    /// <summary>The pieces of a composed line that are evened out one by one: none in a real clip, nor in a line joined inside a scene (D317),
    /// whose parts have one tone already and are one stretch among the others (D319).</summary>
    internal static List<(long StartMs, long EndMs)>? PiecesToEven(ComposedRecord? line)
    {
        if (line is null || IsScene(line)) return null;
        var stretches = new List<(long StartMs, long EndMs)>();
        foreach (var piece in line.Pieces)
            if (piece is { Join: not null, JoinMs: { } length } && stretches.Count > 0) stretches[^1] = (0, length);
            else stretches.Add((piece.StartMs, piece.EndMs));
        return stretches;
    }

    /// <summary>What it takes to even out one clip: its character's tone and, in a composed line, the pieces it was joined from.</summary>
    internal sealed record Evening(UsualTone Tone, IReadOnlyList<(long StartMs, long EndMs)>? Pieces);

    readonly EvenedCache _evened = new();
    /// <summary>The characters found without enough clips for a tone, by how many they had, so they are not measured at every play.</summary>
    readonly Dictionary<(string Folder, Guid Voice), int> _toneless = [];
    /// <summary>How many clips each character had when they were last counted: counting reads the project's whole table, so playing does it at most
    /// once a minute.</summary>
    readonly Dictionary<(string Folder, Guid Voice), (int Clips, long At)> _toneCounts = [];
    const long ToneCountMs = 60_000;
    /// <summary>The tones that could not be stored (a full disk), used until Clipper closes.</summary>
    readonly Dictionary<(string Folder, Guid Voice), UsualTone> _unstoredTones = [];
    /// <summary>For the tests: called with a master open while a tone is measured.</summary>
    internal Action<string>? WhileMeasuringTone { get; set; }

    bool EvenToneOn() => _app.Get(AppStore.KeyEvenTone) is { } value ? value == "true" : ProcessingLimits.DefaultEvenTone;

    UsualTone? StoredTone(string folder, Guid voiceId)
    {
        if (_unstoredTones.TryGetValue((folder, voiceId), out var unstored)) return unstored;
        try
        {
            return ProjectStore.ReadSetting(folder, $"{TonePrefix}{voiceId:N}") is { } json && JsonSerializer.Deserialize<UsualTone>(json) is { Bands.Length: ClipTone.Bands } tone
                ? tone : null;
        }
        catch (JsonException) { return null; }
    }

    /// <summary>A character's usual tone, measured the first time it is asked for (a second or so for 200 clips); null while it has too few
    /// clips. Not called inside the Engine's lock: it reads audio. <paramref name="recount"/>, before an export, counts its clips even if
    /// they were counted just now.</summary>
    UsualTone? ToneOf(string folder, Guid voiceId, bool recount = false)
    {
        int count;
        IReadOnlyList<string> files;
        lock (_sync)
        {
            var stored = StoredTone(folder, voiceId);
            if (stored is { Clips: >= ClipTone.MaxClips }) return stored;
            count = ToneClips(folder, voiceId, recount);
            if (stored is not null && stored.Enough(count)) return stored;
            if (count < ClipTone.MinClips || _toneless.TryGetValue((folder, voiceId), out var had) && had == count) return stored;
            count = ToneClips(folder, voiceId, recount: true);
            files = ProjectStore.ReadToneClips(folder, voiceId, ClipTone.MaxClips);
            // A rename, a delete or a library move waits for it, as it does for FFmpeg.
            lock (_decodeSync) _decodes++;
        }
        var tones = new ClipTone.Tone[files.Count];
        try
        {
            Parallel.For(0, files.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i =>
            {
                // A master that is missing or broken says nothing; playing it or exporting it says so.
                try { tones[i] = MeasureMaster(Path.Combine(folder, files[i].Replace('/', Path.DirectorySeparatorChar))); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { tones[i] = new ClipTone.Tone([], 0); }
            });
        }
        // Before the lock below: whoever waits for it holds that lock.
        finally { EndDecode(); }
        var usual = ClipTone.Usual(tones);
        var tone = usual is null ? null : new UsualTone(count, [.. usual.Select(b => Math.Round(b, 2))]);
        lock (_sync)
        {
            try
            {
                // Another play may have measured it meanwhile: the first one written is everybody's.
                var stored = StoredTone(folder, voiceId);
                if (stored is not null && stored.Enough(count)) return stored;
                if (tone is null)
                {
                    _toneless[(folder, voiceId)] = count;
                    return stored;
                }
                ProjectStore.WriteSetting(folder, $"{TonePrefix}{voiceId:N}", JsonSerializer.Serialize(tone));
            }
            catch (ClipperException ex) when (ex.Code == ErrorCodes.StorageFailed && tone is not null)
            {
                // It could not be kept, but it is known: a clip is not left unheard for that.
                _unstoredTones[(folder, voiceId)] = tone;
            }
            return tone;
        }
    }

    int ToneClips(string folder, Guid voiceId, bool recount)
    {
        if (!recount && _toneCounts.TryGetValue((folder, voiceId), out var last) && Environment.TickCount64 - last.At < ToneCountMs) return last.Clips;
        var clips = ProjectStore.CountToneClips(folder, voiceId);
        _toneCounts[(folder, voiceId)] = (clips, Environment.TickCount64);
        return clips;
    }

    /// <summary>Read without holding on to it: a clip deleted, edited or extracted again meanwhile takes its file all the same.</summary>
    ClipTone.Tone MeasureMaster(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        WhileMeasuringTone?.Invoke(path);
        return ClipTone.Measure(ReadWavSamples(stream));
    }

    /// <summary>Has every character's tone ready before an export is planned: the plan is made inside the lock and only reads them.</summary>
    void ReadyTones(Guid projectId)
    {
        string folder;
        List<Guid> voices;
        lock (_sync)
        {
            if (!EvenToneOn()) return;
            folder = Readable(Find(RequireRoot(), projectId)).Folder;
            voices = [.. ProjectStore.ReadVoiceList(folder).Select(v => v.Id)];
        }
        foreach (var voice in voices) ToneOf(folder, voice, recount: true);
    }

    /// <summary>The stretches of a composed line's samples that came from each piece, as <see cref="Composition.Join"/> joined them; null when
    /// they do not add up to the line, which is then evened out as one clip.</summary>
    internal static List<(int Start, int End)>? Stretches(IReadOnlyList<(long StartMs, long EndMs)>? pieces, int samples)
    {
        if (pieces is not { Count: > 1 }) return null;
        var stretches = new List<(int Start, int End)>();
        var end = 0;
        foreach (var piece in pieces)
        {
            var length = (int)(piece.EndMs - piece.StartMs) * 48;
            if (length <= 0) return null;
            var start = end - Math.Min(Composition.CrossfadeMs * 48, Math.Min(end, length) / 3);
            end = start + length;
            stretches.Add((start, end));
        }
        if (Math.Abs(end - samples) > 48 * pieces.Count || stretches[^1].Start >= samples) return null;
        stretches[^1] = (stretches[^1].Start, samples);
        return stretches;
    }

    /// <summary>A clip's samples as they sound with its character's tone, levelled too when the project levels its clips; never past the peak
    /// ceiling, which a raised band could otherwise pass.</summary>
    static byte[] Evened(float[] samples, Evening evening, bool level)
    {
        var evened = ClipTone.Even(samples, evening.Tone.Bands, Stretches(evening.Pieces, samples.Length));
        var gain = level ? ClipLevel.GainDb(evened) : Math.Min(0, ClipLevel.PeakCeilingDb - ClipLevel.PeakDb(evened));
        var factor = ClipLevel.Factor(gain) * 32768;
        var pcm = new byte[evened.Length * 2];
        for (var i = 0; i < evened.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(pcm.AsSpan(i * 2), (short)Math.Clamp(Math.Round(evened[i] * factor), short.MinValue, short.MaxValue));
        return pcm;
    }

    /// <summary>An export's job for a clip that is evened out: the encoder reads a WAV written for it with what the Library plays, and deletes
    /// it, a few at a time, so an export of thousands of clips never holds them all.</summary>
    EncodeJob ToneJob(PlannedFile file, string output, bool level) => file.Evening is not { } evening ? new EncodeJob(file.Master, output) : new EncodeJob(file.Master, output)
    {
        Evened = () =>
        {
            Directory.CreateDirectory(_exportWork);
            var path = Path.Combine(_exportWork, Guid.NewGuid().ToString("N") + ".wav");
            try { WritePcmWav(path, Evened(ReadWavSamples(file.Master), evening, level)); }
            catch
            {
                DeleteTemporary(path);
                throw;
            }
            return path;
        },
    };

    /// <summary>A 48 kHz mono WAV of 16-bit samples.</summary>
    static void WritePcmWav(string path, byte[] pcm)
    {
        Span<byte> header = stackalloc byte[44];
        "RIFF"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], 36 + pcm.Length);
        "WAVEfmt "u8.CopyTo(header[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(header[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(header[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(header[24..], 48000);
        BinaryPrimitives.WriteInt32LittleEndian(header[28..], 48000 * 2);
        BinaryPrimitives.WriteInt16LittleEndian(header[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(header[34..], 16);
        "data"u8.CopyTo(header[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(header[40..], pcm.Length);
        using var stream = File.Create(path);
        stream.Write(header);
        stream.Write(pcm);
    }

    /// <summary>The last clips evened out, so playing one again, or a long one piece by piece, does not work it out each time.</summary>
    internal sealed class EvenedCache
    {
        const long Capacity = 64 << 20;
        readonly object _gate = new();
        readonly LinkedList<(string Key, byte[] Pcm)> _last = [];
        long _bytes;

        public byte[] Read(string path, Evening evening, bool level)
        {
            var info = new FileInfo(path);
            if (!info.Exists) throw new FileNotFoundException("the master is missing", path);
            var key = $"{path}|{info.Length}|{info.LastWriteTimeUtc.Ticks}|{evening.Tone.Key}|{level}";
            lock (_gate)
            {
                for (var node = _last.First; node is not null; node = node.Next)
                {
                    if (node.Value.Key != key) continue;
                    _last.Remove(node);
                    _last.AddFirst(node);
                    return node.Value.Pcm;
                }
            }
            var pcm = Evened(ReadWavSamples(path), evening, level);
            lock (_gate)
            {
                _last.AddFirst((key, pcm));
                _bytes += pcm.Length;
                while (_bytes > Capacity && _last.Count > 1)
                {
                    _bytes -= _last.Last!.Value.Pcm.Length;
                    _last.RemoveLast();
                }
            }
            return pcm;
        }
    }
}
