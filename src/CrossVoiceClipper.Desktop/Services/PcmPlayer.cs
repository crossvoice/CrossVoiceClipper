using System.Runtime.InteropServices;

namespace CrossVoiceClipper.Desktop.Services;

/// <summary>Plays a stretch of a copied file from pieces the Host decodes exactly (48 kHz mono 16-bit),
/// one after another without a gap, through Windows' wave output. It replaces WPF's MediaPlayer, whose
/// FLAC decoder lands seconds to tens of seconds away from a requested time in a long copy while
/// reporting that time (my S4 check). Nothing is written to disk (D87 point 12). One stretch plays
/// at a time; public members and events belong to the thread that created it.</summary>
public sealed class PcmPlayer : IDisposable
{
    /// <summary>S9: where a failed playback is recorded (the Host's diagnostics); set once by the application.</summary>
    public static Action<Exception>? FailureRecorder { get; set; }

    public const int Rate = 48000;
    const long FirstPieceMs = 4_000;
    const long PieceMs = 15_000;
    const int Queued = 2;

    readonly SynchronizationContext? _owner = SynchronizationContext.Current;
    readonly object _deviceSync = new();
    CancellationTokenSource? _run;
    IntPtr _device;
    long _fromMs;
    // The last position read from the device, kept when the device closes at the end (review 5).
    long _heardMs;
    int _generation;

    /// <summary>A stretch is playing (or loading its first piece).</summary>
    public bool Playing { get; private set; }

    /// <summary>Where the sound heard now is in the file, in milliseconds.</summary>
    public long PositionMs
    {
        get
        {
            if (!Playing) return _fromMs;
            lock (_deviceSync)
            {
                if (_device != IntPtr.Zero) _heardMs = Read(_device, _fromMs, _heardMs);
                return _heardMs;
            }
        }
    }

    /// <summary>The stretch played to its end.</summary>
    public event Action? Ended;

    /// <summary>A piece could not be decoded or Windows could not play it.</summary>
    public event Action<Exception>? Failed;

    /// <summary>Plays from <paramref name="fromMs"/> to <paramref name="toMs"/>; <paramref name="fetch"/>
    /// returns the samples of (start, length) in milliseconds, empty past the end of the file. An empty
    /// stretch ends at once (review 2).</summary>
    public void Play(Func<long, long, CancellationToken, Task<byte[]>> fetch, long fromMs, long toMs, bool fade = false)
    {
        Stop();
        var generation = ++_generation;
        _fromMs = _heardMs = fromMs;
        Playing = true;
        if (toMs <= fromMs)
        {
            Post(generation, () =>
            {
                Playing = false;
                Ended?.Invoke();
            });
            return;
        }
        var run = new CancellationTokenSource();
        _run = run;
        // Off the UI thread: opening the device and starting the first request take tens of milliseconds.
        _ = Task.Run(() => RunAsync(fetch, fromMs, toMs, generation, run, fade));
    }

    /// <summary>Stops at once; the position stays where the sound was.</summary>
    public void Stop()
    {
        if (!Playing) return;
        _fromMs = PositionMs;
        Playing = false;
        _generation++;
        // Cancelled before the reset: a piece is written only while not cancelled, under the same lock,
        // so none can slip in after it (review 4).
        _run?.Cancel();
        _run = null;
        lock (_deviceSync) if (_device != IntPtr.Zero) waveOutReset(_device);
    }

    public void Dispose() => Stop();

    async Task RunAsync(Func<long, long, CancellationToken, Task<byte[]>> fetch, long fromMs, long toMs, int generation, CancellationTokenSource run, bool fade)
    {
        var first = true;
        var stop = run.Token;
        var queue = new Queue<Piece>();
        IntPtr device = IntPtr.Zero;
        try
        {
            var format = new WaveFormat { Tag = 1, Channels = 1, SamplesPerSec = Rate, AvgBytesPerSec = Rate * 2, BlockAlign = 2, BitsPerSample = 16 };
            Check(waveOutOpen(out device, WaveMapper, ref format, IntPtr.Zero, IntPtr.Zero, 0), "waveOutOpen");
            lock (_deviceSync)
            {
                if (stop.IsCancellationRequested) return;
                _device = device;
            }
            // Pieces are asked for by time: the Engine returns whole requested pieces (up to 30 s, longer
            // than any piece asked for here) and an empty one past the end of the file.
            var next = fromMs;
            var length = Math.Min(FirstPieceMs, toMs - next);
            // A last piece shorter than this joins the one before, so the fade-out has room (review).
            if (toMs - next - length < 300) length = toMs - next;
            Task<byte[]>? pending = fetch(next, length, stop);
            while (true)
            {
                stop.ThrowIfCancellationRequested();
                while (queue.Count > 0 && queue.Peek().Done) queue.Dequeue().Release(device);
                if (pending is not null && queue.Count < Queued)
                {
                    var samples = await pending.ConfigureAwait(false);
                    pending = null;
                    next += length;
                    if (fade)
                    {
                        // A short fade in at the start and out at the end instead of a hard cut (D94).
                        if (first) Fade(samples, rising: true);
                        if (next >= toMs) Fade(samples, rising: false);
                    }
                    first = false;
                    if (samples.Length > 0)
                        lock (_deviceSync)
                        {
                            stop.ThrowIfCancellationRequested();
                            queue.Enqueue(Piece.Write(device, samples));
                        }
                    // An empty piece is the end of the file.
                    if (samples.Length > 0 && next < toMs)
                    {
                        length = Math.Min(PieceMs, toMs - next);
                        if (toMs - next - length < 300) length = toMs - next;
                        pending = fetch(next, length, stop);
                    }
                }
                if (pending is null && queue.Count == 0) break;
                await Task.Delay(15, stop).ConfigureAwait(false);
            }
            Post(generation, () =>
            {
                _fromMs = _heardMs = toMs;
                Playing = false;
                _run = null;
                Ended?.Invoke();
            });
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // S9: a playback that fails is recorded in the diagnostics, not only told at the button.
            FailureRecorder?.Invoke(ex);
            // A piece already being fetched is not needed any more.
            run.Cancel();
            Post(generation, () =>
            {
                _fromMs = _heardMs;
                Playing = false;
                _run = null;
                Failed?.Invoke(ex);
            });
        }
        finally
        {
            if (device != IntPtr.Zero)
            {
                lock (_deviceSync)
                {
                    if (_device == device)
                    {
                        _heardMs = Read(device, _fromMs, _heardMs);
                        _device = IntPtr.Zero;
                    }
                    waveOutReset(device);
                }
                while (queue.Count > 0) queue.Dequeue().Release(device);
                waveOutClose(device);
            }
        }
    }

    static long Read(IntPtr device, long fromMs, long fallback)
    {
        var time = new MmTime { Type = TimeSamples };
        if (waveOutGetPosition(device, ref time, Marshal.SizeOf<MmTime>()) != 0) return fallback;
        var samples = time.Type switch { TimeSamples => (long)time.Value, TimeBytes => time.Value / 2L, TimeMs => time.Value * (long)Rate / 1000, _ => -1 };
        return samples < 0 ? fallback : fromMs + samples * 1000 / Rate;
    }

    const int FadeSamples = Rate * 30 / 1000;

    /// <summary>A linear 30 ms fade over the first (rising) or last samples of a piece.</summary>
    static void Fade(byte[] pcm, bool rising)
    {
        var count = pcm.Length / 2;
        var length = Math.Min(FadeSamples, count);
        for (var i = 0; i < length; i++)
        {
            var index = rising ? i : count - 1 - i;
            var value = (short)(pcm[index * 2] | (pcm[index * 2 + 1] << 8));
            var scaled = (short)(value * (i / (double)length));
            pcm[index * 2] = (byte)scaled;
            pcm[index * 2 + 1] = (byte)(scaled >> 8);
        }
    }

    void Post(int generation, Action action)
    {
        void Run() { if (generation == _generation) action(); }
        if (_owner is null) Run();
        else _owner.Post(_ => Run(), null);
    }

    static void Check(int result, string what)
    {
        if (result != 0) throw new InvalidOperationException($"{what} failed with {result}");
    }

    /// <summary>One piece handed to Windows: its header and samples stay in unmanaged memory until
    /// Windows is done with them.</summary>
    sealed class Piece
    {
        static readonly int HeaderSize = Marshal.SizeOf<WaveHeader>();
        static readonly int FlagsOffset = (int)Marshal.OffsetOf<WaveHeader>(nameof(WaveHeader.Flags));
        IntPtr _header;
        IntPtr _data;

        public static Piece Write(IntPtr device, byte[] samples)
        {
            var piece = new Piece { _data = Marshal.AllocHGlobal(samples.Length), _header = Marshal.AllocHGlobal(HeaderSize) };
            Marshal.Copy(samples, 0, piece._data, samples.Length);
            Marshal.StructureToPtr(new WaveHeader { Data = piece._data, BufferLength = (uint)samples.Length }, piece._header, false);
            try
            {
                Check(waveOutPrepareHeader(device, piece._header, HeaderSize), "waveOutPrepareHeader");
                Check(waveOutWrite(device, piece._header, HeaderSize), "waveOutWrite");
            }
            catch
            {
                piece.Release(device);
                throw;
            }
            return piece;
        }

        public bool Done => (Marshal.ReadInt32(_header, FlagsOffset) & HeaderDone) != 0;

        public void Release(IntPtr device)
        {
            if (_header == IntPtr.Zero) return;
            waveOutUnprepareHeader(device, _header, HeaderSize);
            Marshal.FreeHGlobal(_header);
            Marshal.FreeHGlobal(_data);
            _header = _data = IntPtr.Zero;
        }
    }

    const uint WaveMapper = 0xFFFFFFFF;
    const int HeaderDone = 1;
    const uint TimeMs = 1, TimeSamples = 2, TimeBytes = 4;

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct WaveFormat
    {
        public ushort Tag;
        public ushort Channels;
        public int SamplesPerSec;
        public int AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WaveHeader
    {
        public IntPtr Data;
        public uint BufferLength;
        public uint BytesRecorded;
        public IntPtr User;
        public uint Flags;
        public uint Loops;
        public IntPtr Next;
        public IntPtr Reserved;
    }

    [StructLayout(LayoutKind.Explicit, Size = 12)]
    struct MmTime
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(4)] public uint Value;
    }

    [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr device, uint deviceId, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);
    [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr device);
    [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr device);
    [DllImport("winmm.dll")] static extern int waveOutGetPosition(IntPtr device, ref MmTime time, int size);
}
