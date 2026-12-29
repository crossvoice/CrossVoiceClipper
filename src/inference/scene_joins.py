"""D317: parts a character said in one scene, joined so that the joins are not heard.

Two kinds of join, both measured and heard on 2026-12-28 (EXPERIMENT_LOG):
- «pause»: two whole sentences with a pause between them, as long as this character leaves between its own at the pace of these
  two, and made of the scene's own quiet;
- «word»: the first part goes into a word the second one also has, and the line changes from one to the other inside that word,
  where the two sound most alike.

«fit» only listens: how alike the parts of each possible join sound, and where in a shared word they are most alike. «join» makes
one line, of two parts or of more (D320): there a sentence is entered by one join and left by the next. Numbers only; which joins
are good enough is decided by the Host (SceneJoins.cs). numpy and scipy, no model: the caller gives the cleaning.
"""

import numpy as np

RATE = 48000
# A shared word is compared in frames of 10 ms: 24 bands from 100 Hz to 7.5 kHz, seven frames at a time, and the pitch.
WORD_RATE = 16000
WORD_AROUND = 0.09
WORD_FRAME, WORD_HOP, WORD_FFT, WORD_SIDE = 480, 160, 512, 3
WORD_BANDS = 24
VOICED = 0.4
# How far apart in the word, as a share of it, the two cuts may be.
WORD_SHIFT = 0.35
# The tone of a phrase: 21 thirds of an octave from 100 Hz, as ClipTone.cs measures a clip.
TONE_CENTRES = 100 * 2 ** (np.arange(21) / 3)
SCENE_AROUND = 2.0
# With less around it, the echo model does not know the room yet (ExtractionRules.EchoContextMs).
ECHO_AROUND = 4.0


def windows_of(x, size, hop):
    return np.lib.stride_tricks.sliding_window_view(x, size)[::hop]


class Source:
    """An audio copy read by stretches, always as 48 kHz mono."""

    def __init__(self, path):
        import soundfile

        self._file = soundfile.SoundFile(path)
        self.rate = self._file.samplerate
        self.seconds = self._file.frames / self.rate

    def __enter__(self):
        return self

    def __exit__(self, *_):
        self._file.close()

    def read(self, start, end):
        """The samples from «start» to «end» (seconds), and the second the first one is at."""
        first = min(max(int(round(start * self.rate)), 0), self._file.frames)
        self._file.seek(first)
        audio = self._file.read(max(int(round(end * self.rate)) - first, 0), dtype="float32", always_2d=True).mean(axis=1)
        if self.rate != RATE and len(audio):
            from math import gcd

            from scipy.signal import resample_poly

            g = gcd(RATE, self.rate)
            audio = resample_poly(audio, RATE // g, self.rate // g).astype("float32")
        return audio, first / self.rate


def decibels(power):
    return 10 * np.log10(power + 1e-10)


# ------------------------------------------------------------------ how alike two parts sound
def word_filters():
    hz = np.fft.rfftfreq(WORD_FFT, 1 / WORD_RATE)
    edges = np.geomspace(100, 7500, WORD_BANDS + 2)
    return np.array([np.clip(np.minimum((hz - edges[k]) / (edges[k + 1] - edges[k]), (edges[k + 2] - hz) / (edges[k + 2] - edges[k + 1])), 0, None)
                     for k in range(WORD_BANDS)]).T


def word_features(source, start, end, filters):
    """A word's frames: their bands in dB, their pitch in semitones (nan where there is no voice) and the second of the first one."""
    from scipy.signal import resample_poly

    audio, at = source.read(max(0.0, start - WORD_AROUND), end + WORD_AROUND)
    low = resample_poly(audio, 1, RATE // WORD_RATE) if len(audio) else audio
    if len(low) < WORD_FRAME:
        return None
    frames = windows_of(low, WORD_FRAME, WORD_HOP) * np.hanning(WORD_FRAME)
    bands = 10 * np.log10(np.abs(np.fft.rfft(frames, WORD_FFT)) ** 2 @ filters + 1e-9)
    own = np.fft.irfft(np.abs(np.fft.rfft(frames, 1024)) ** 2)[:, :300]
    own = own / (own[:, :1] + 1e-12)
    lag = 40 + own[:, 40:260].argmax(1)
    voiced = own[np.arange(len(own)), lag] > VOICED
    return bands, np.where(voiced, 12 * np.log2(WORD_RATE / lag / 100), np.nan), at


def word_fit(first, second):
    """Where two takes of a word are most alike: how far apart they sound there, the second of each one's cut and the pitch jump."""
    if first is None or second is None:
        return None
    (bands_a, pitch_a, at_a), (bands_b, pitch_b, at_b), side = first, second, WORD_SIDE
    if min(len(bands_a), len(bands_b)) < 2 * side + 3:
        return None
    a = np.lib.stride_tricks.sliding_window_view(bands_a, 2 * side + 1, axis=0).reshape(len(bands_a) - 2 * side, -1)
    b = np.lib.stride_tricks.sliding_window_view(bands_b, 2 * side + 1, axis=0).reshape(len(bands_b) - 2 * side, -1)
    apart = np.sqrt(np.maximum(0, (a ** 2).sum(1)[:, None] + (b ** 2).sum(1)[None] - 2 * a @ b.T) / a.shape[1])
    pitch_a, pitch_b = pitch_a[side:-side], pitch_b[side:-side]
    jump = np.abs(pitch_a[:, None] - pitch_b[None])
    # Two voiced frames differ by their pitch; a voiced one and an unvoiced one, by as much as four semitones.
    neither = np.isnan(pitch_a)[:, None] & np.isnan(pitch_b)[None]
    apart = apart + np.where(np.isnan(jump), np.where(neither, 0, 4), np.minimum(jump, 8))
    place = np.linspace(0, 1, apart.shape[0])[:, None] - np.linspace(0, 1, apart.shape[1])[None]
    apart = apart + np.where(np.abs(place) > WORD_SHIFT, 50, 0)
    i, j = np.unravel_index(apart.argmin(), apart.shape)
    middle = WORD_FRAME / 2 / WORD_RATE
    cut = lambda at, k: at + (k + side) * WORD_HOP / WORD_RATE + middle
    voiced = not np.isnan(jump[i, j])
    return {"cost": round(float(apart[i, j]), 2), "first": round(cut(at_a, i), 4), "second": round(cut(at_b, j), 4),
            "pitch": round(float(jump[i, j]), 2) if voiced else None}


def tone(audio):
    """A phrase's tone: its bands in dB around their own average, over the frames where it speaks."""
    if len(audio) < 4096:
        audio = np.pad(audio, (0, 4096 - len(audio)))
    power = np.abs(np.fft.rfft(windows_of(audio, 2048, 512) * np.hanning(2048), axis=1)) ** 2
    hz = np.fft.rfftfreq(2048, 1 / RATE)
    level = 10 * np.log10(power[:, (hz > 150) & (hz < 8000)].sum(1) + 1e-12)
    mean = power[level > np.percentile(level, 95) - 20].mean(0)
    bands = []
    for centre in TONE_CENTRES:
        inside = (hz >= centre / 2 ** (1 / 6)) & (hz < centre * 2 ** (1 / 6))
        bands.append(mean[inside].mean() if inside.any() else mean[np.abs(hz - centre).argmin()])
    bands = 10 * np.log10(np.array(bands) + 1e-14)
    return bands - bands.mean()


def pitch(audio):
    """A phrase's usual pitch in semitones over 100 Hz; nan when too little of it is voiced."""
    from scipy.signal import resample_poly

    low = resample_poly(audio, 1, 6) if len(audio) else audio
    if len(low) < 480:
        return float("nan")
    window = np.hanning(480)
    frames = windows_of(low, 480, 80) * window
    energy = (frames ** 2).sum(1)
    frames = frames[energy > np.percentile(energy, 90) / 20]
    own = np.fft.irfft(np.abs(np.fft.rfft(window, 1024)) ** 2)[:124]
    like = np.fft.irfft(np.abs(np.fft.rfft(frames, 1024, axis=1)) ** 2, axis=1)[:, :124]
    like = like / (like[:, :1] + 1e-12) / (own / own[0])
    found = []
    for row in like:
        # The first peak nearly as high as the highest one: a later one is an octave below.
        enough = 0.88 * row[20:121].max()
        if enough < 0.88 * 0.55:
            continue
        for lag in range(20, 122):
            if row[lag] >= enough and row[lag] >= row[lag - 1] and row[lag] >= row[lag + 1]:
                found.append(8000 / lag)
                break
    return float(12 * np.log2(np.median(found) / 100)) if len(found) >= 6 else float("nan")


def levels(audio, size=480):
    count = len(audio) // size
    return 10 * np.log10((audio[:count * size].reshape(count, size) ** 2).mean(1) + 1e-9) if count else np.array([-90.0])


def phrase_features(source, start, end):
    """What a phrase sounds like: its tone, its pitch, how loud it is and how loud what is behind it (200 ms on each side)."""
    margin = 0.2
    audio, at = source.read(max(0.0, start - margin), end + margin)
    first = int(round((start - at) * RATE))
    own = audio[first:first + int(round((end - start) * RATE))]
    if len(own) < 4800:
        return None
    return tone(own), pitch(own), float(np.percentile(levels(own), 90)), float(np.percentile(levels(audio), 5))


def phrase_fit(first, second):
    if first is None or second is None or np.isnan(first[1]) or np.isnan(second[1]):
        return None
    return {"tone": round(float(np.sqrt(np.mean((first[0] - second[0]) ** 2))), 2), "pitch": round(abs(first[1] - second[1]), 2),
            "loudness": round(abs(first[2] - second[2]), 2), "background": round(abs(first[3] - second[3]), 2)}


def fit(request):
    """For one file: «words» and «phrases» are spans in seconds, «wordPairs» and «phrasePairs» the ones to compare, by their place."""
    with Source(request["audio"]) as source:
        filters = word_filters()
        words = [word_features(source, start, end, filters) for start, end in request.get("words", [])]
        phrases = [phrase_features(source, start, end) for start, end in request.get("phrases", [])]
    return {"words": [word_fit(words[i], words[j]) for i, j in request.get("wordPairs", [])],
            "phrases": [phrase_fit(phrases[i], phrases[j]) for i, j in request.get("phrasePairs", [])]}


# ------------------------------------------------------------------ one line made
def voice_edges(audio):
    """Where the voice starts and ends, in samples: from the loud part outwards; a gap over 90 ms ends the voice, and a loose tick
    does not count."""
    step = 240
    level = np.convolve(np.pad(levels(audio, step), 1, mode="edge"), np.ones(3) / 3, "valid")
    top = np.percentile(level, 95)
    loud = np.where(level > top - 18)[0]
    if not len(loud):
        return 0, len(audio)

    def outwards(i, side):
        gap, last, origin, limit = 0, i, i, 24 if side < 0 else 40
        while 0 <= i < len(level) and gap <= 9 and abs(i - origin) <= limit:
            if level[i] > top - (22 if side < 0 and origin - i > 12 else 30):
                last, gap = i, 0
            else:
                gap += 1
            i += side
        return last

    groups = [g for g in np.split(loud, np.where(np.diff(loud) > 40)[0] + 1) if len(g) >= 4] or [loud]
    start, end = outwards(groups[0][0], -1), outwards(groups[-1][-1], 1) + 1
    clear = np.where(level > top - 24)[0]
    if level[:start].size and level[:start].max() > top - 17:
        start = max(0, clear[0] - 6)
    if level[end:].size and level[end:].max() > top - 17:
        end = min(len(level), clear[-1] + 12)
    return start * step, end * step


def quiet_start(part, lead, start):
    """A sentence that starts softly («It's like…») keeps its start: when something is heard before the edge found, the words' own
    start is the edge."""
    if start <= lead:
        return start
    before = part[lead:start - 240]
    heard = levels(before, 240).max() if len(before) >= 240 else -99
    return lead if heard - np.percentile(levels(part, 240), 95) > -27 else start


def clear_of(audio, place, edge, limit, reach, side):
    """How far a part can go past one of its words' edges (seconds): «reach», and never into the word on that side. Whisper gives two words
    said in a row one edge, and it is off by some hundredths: there the quietest point around it is taken."""
    far = edge + side * reach
    if (limit - far) * side >= 0:
        return place(far)
    near, other = edge - side * 0.03, (min if side > 0 else max)(far, (max if side > 0 else min)(limit, edge) + side * 0.04)
    a, b = sorted((place(near), place(other)))
    if b - a < 720:
        return place(edge)
    level = np.convolve(levels(audio[a:b], 120), np.ones(3) / 3, "valid")
    return a + (int(level.argmin()) + 1) * 120 + 60


def power(audio):
    return decibels(float((audio ** 2).mean())) if len(audio) else -100.0


def join(request, clean, echo=None):
    """One line from two or more parts of a file. «joins» are its joins in order, each with its «kind», «first» and «second», their spans in
    seconds, and «firstLimit» and «secondLimit», the stretch each one can take around it without reaching other words; the second sentence of
    one is the first of the next, and «opens» is where the first word of all ends. «clean» takes 48 kHz samples and gives them without noise; the parts are measured on the cleaned sound, and
    made of it unless «clean» is false in the request. «echo», when given, runs before it.

    Gives the samples and what the Host judges the line by: «noise», how much the cleaning took off each part (dB); «likes», how alike the two
    waves run at each cut (a word) or None; «runsOn», whether a sentence is still sounding where its stretch ends, or is entered and left with
    nothing between; «parts», each part's edges; and «doubtful», whether where the line starts or ends may hold a bit of something else. A line starts
    and ends as the clip of one phrase does (D322, clip_cuts.py)."""
    joins = request["joins"]
    spans = [span for one in joins for span in (one["first"], one["second"])]
    begin, finish = min(s for s, _ in spans), max(e for _, e in spans)
    around = SCENE_AROUND if echo is None else ECHO_AROUND
    with Source(request["audio"]) as source:
        scene, at = source.read(max(0.0, begin - around), finish + around)
    if echo is not None:
        scene = echo(scene)
    cleaned = np.asarray(clean(np.ascontiguousarray(scene)), dtype="float64")
    scene = np.asarray(scene, dtype="float64")
    place = lambda seconds: min(max(int(round((seconds - at) * RATE)), 0), len(scene))
    said = [joins[0]["first"], *([a["second"][0], b["first"][1]] for a, b in zip(joins, joins[1:])), joins[-1]["second"]]
    noise = [round(float(power(scene[place(a):place(b)]) - power(cleaned[place(a):place(b)])), 2) for a, b in said]
    used = cleaned if request.get("clean", True) else scene
    line, parts, likes, runs_on, pause, missing, before = None, [], [], False, 0.0, 0.0, None
    for one in joins:
        heard, taken, clear = cleaned, used, None
        if before is not None:
            # The sentence as the join before left it: on its way from the other part's loudness to its own.
            clear = before["clear"]
            if before["ramp"] is not None:
                start, ramp = before["ramp"]
                heard, taken = heard.copy(), taken.copy()
                heard[start:start + len(ramp)] *= ramp
                taken[start:start + len(ramp)] *= ramp
        make = word_join if one["kind"] == "word" else pause_join
        made, details = make({**one, "pause": request["pause"]}, heard, taken, place, clear)
        (start_a, end_a), (start_b, end_b) = details["spans"]
        if line is None:
            line, parts = made, [(start_a, end_a), (start_b, end_b)]
        else:
            # From one line to the next inside the sentence both have, once the join before is over and before this one starts.
            meet = max(clear, start_a)
            if meet >= details["leaves"]:
                runs_on, meet = True, max(details["leaves"], start_a)
            line = np.concatenate([line[:max(0, len(line) - (parts[-1][1] - meet))], made[meet - start_a:]])
            parts[-1] = (parts[-1][0], end_a)
            parts.append((start_b, end_b))
        likes.append(details["like"])
        runs_on, pause, missing, before = runs_on or details["runsOn"], pause + details["pause"], missing + details["missing"], details
    line, parts, doubtful = outer_edges(request, line, parts, cleaned, used, at)
    return line, {"doubtful": doubtful, "noise": noise, "likes": likes, "runsOn": runs_on, "pause": round(pause, 3), "missing": round(missing, 3),
                  "parts": [[round(at + s / RATE, 3), round(at + e / RATE, 3)] for s, e in parts]}


def outer_edges(request, line, parts, cleaned, used, at):
    """The line from where its first sentence starts to where its last one ends, each found in its own sound as a clip's are."""
    from clip_cuts import Phrase

    first, last = request["joins"][0], request["joins"][-1]

    def around(span, limits, opens):
        low, high = max(0, int(round((span[0] - 1 - at) * RATE))), min(len(cleaned), int(round((span[1] + 1 - at) * RATE)))
        zero = at + low / RATE
        # Without another word near, a limit is the start of the file or a time after its end.
        phrase = Phrase(cleaned[low:high], (span[0] - zero, opens - zero), span[1] - zero, limits[0] - zero, limits[1] - zero)
        start, end, doubtful = phrase.edges()
        return low + int(round(start * RATE)), low + int(round(end * RATE)), doubtful

    start, _, unsure_start = around(first["first"], first["firstLimit"], request["opens"])
    _, end, unsure_end = around(last["second"], last["secondLimit"], min(last["second"][1], last["second"][0] + 0.3))
    (was, leaves), (enters, until) = parts[0], parts[-1]
    start, end = min(start, leaves - 480), max(end, enters + 480)
    line = np.concatenate([used[start:was], line]) if start < was else line[start - was:]
    line = np.concatenate([line, used[until:end]]) if end > until else line[:len(line) - (until - end)]
    parts = [(start, leaves), *parts[1:]]
    return line, [*parts[:-1], (parts[-1][0], end)], unsure_start or unsure_end


def pause_join(request, cleaned, used, place, _):
    """Two sentences and the character's pause between them, 60 % of it from after the first and the rest from before the second. Besides the
    line, where each part is («spans»), where the first starts to go («leaves») and where the second is alone («clear»)."""
    (a0, a1), (b0, b1) = request["first"], request["second"]
    (la0, la1), (lb0, lb1) = request["firstLimit"], request["secondLimit"]
    sa, ea = clear_of(cleaned, place, a0, la0, 0.25, -1), clear_of(cleaned, place, a1, la1, 0.5, 1)
    sb, eb = clear_of(cleaned, place, b0, lb0, 0.5, -1), clear_of(cleaned, place, b1, lb1, 0.35, 1)
    part_a, part_b = cleaned[sa:ea], cleaned[sb:eb]
    lead_a, lead_b = max(0, place(a0) - sa), max(0, place(b0) - sb)
    start_a, end_a = voice_edges(part_a)
    start_b, end_b = voice_edges(part_b)
    pace = np.mean([letters / max(0.12, (e - s) / RATE) for letters, s, e in
                    ((request["letters"][0], start_a, end_a), (request["letters"][1], start_b, end_b))])
    start_a, start_b = quiet_start(part_a, lead_a, start_a), quiet_start(part_b, lead_b, start_b)
    # A quick exchange pauses less than a slow one: 12 letters a second is the middle.
    pause = int(request["pause"] * float(np.clip(12 / max(pace, 0.1), 0.6, 1.4)) * RATE)
    after = min(len(part_a) - end_a, int(0.6 * pause))
    before = min(start_b, pause - after)
    after = min(len(part_a) - end_a, pause - before)
    missing = pause - after - before
    p, q = used[sa:sa + end_a + after].copy(), used[sb + start_b - before:eb].copy()
    fade = min(1440, max(240, after // 2), max(240, before // 2), len(p), len(q))
    if missing > 480:
        # The scene has no more quiet of its own there: silence, which a cleaned pause already is.
        p[-fade:] *= np.linspace(1, 0, fade)
        p = np.concatenate([p, np.zeros(missing)])
    turn = np.sin(np.linspace(0, np.pi / 2, fade)) ** 2
    line = np.concatenate([p[:-fade], p[-fade:] * (1 - turn) + q[:fade] * turn, q[fade:]])
    head = max(0, start_a - 2400)
    return line[head:], {"spans": [(sa + head, sa + end_a + after), (sb + start_b - before, eb)], "like": None, "runsOn": bool(end_a >= len(part_a) - 480),
                         "pause": pause / RATE, "missing": max(0, int(missing)) / RATE, "leaves": sa + end_a + after - fade, "clear": sb + start_b - before + fade,
                         "ramp": None}


def word_join(request, cleaned, used, place, clear):
    """The first part up to the cut in the shared word and the second from its own cut, laid wave over wave, each brought half way to
    the other's loudness; the first one only from «clear» on, where the join before is over. Gives what pause_join does, and how the second one
    goes back to its own loudness («ramp»: from which sample, and by how much)."""
    (a0, _), (_, b1) = request["first"], request["second"]
    cut_a, cut_b = place(request["cut"][0]), place(request["cut"][1])
    reach, half = 480, 288
    limit = reach + 336
    cut_a = min(max(cut_a, limit), len(cleaned) - limit)
    cut_b = min(max(cut_b, limit), len(cleaned) - limit)
    here, best, shift = cleaned[cut_a - reach:cut_a + reach], -2.0, 0
    for k in range(-336, 337, 4):
        there = cleaned[cut_b + k - reach:cut_b + k + reach]
        if len(there) < 2 * reach:
            continue
        like = float((here * there).sum() / np.sqrt((here ** 2).sum() * (there ** 2).sum() + 1e-12))
        if like > best:
            best, shift = like, k
    cut_b += shift
    start = clear_of(cleaned, place, a0, request["firstLimit"][0], 0.12, -1)
    end = clear_of(cleaned, place, b1, request["secondLimit"][1], 0.22, 1)
    # A last «it» can end some hundredths after its cut.
    half = min(half, cut_a - start, end - cut_b)
    if half < 1:
        raise ValueError("nothing is left of a part at its cut")
    p, q = used[start:cut_a + half].copy(), used[cut_b - half:end].copy()
    step = float(np.clip(power(cleaned[max(0, cut_a - 1440):cut_a + 1440]) - power(cleaned[max(0, cut_b - 1440):cut_b + 1440]), -8, 8)) / 2
    n = min(int(0.3 * RATE), len(p))
    if clear is not None:
        n = min(n, max(2 * half, cut_a + half - clear))
    p[-n:] *= 10 ** (-step * np.linspace(0, 1, n) / 20)
    n = min(int(0.3 * RATE), len(q))
    ramp = 10 ** (step * np.linspace(1, 0, n) / 20)
    q[:n] *= ramp
    turn = np.linspace(0, 1, 2 * half)
    line = np.concatenate([p[:-2 * half], p[-2 * half:] * (1 - turn) + q[:2 * half] * turn, q[2 * half:]])
    return line, {"spans": [(start, cut_a), (cut_b, end)], "like": round(best, 3), "runsOn": False, "pause": 0.0, "missing": 0.0,
                  "leaves": cut_a - half, "clear": cut_b + half, "ramp": (cut_b - half, ramp)}
