"""D322: where a clip starts and ends, found in its sound and not at a fixed distance from Whisper's words, whose times are often one or two
tenths off. One rule for the clips of one phrase and for the outer edges of the lines joined inside a scene (scene_joins.py).

- «start» goes back from the first word to where the voice begins and leaves up to 50 ms before it; when another sound runs into the word,
  the quietest point between the two.
- «end» leaves 350 ms after the last word, up to the quietest point before the next one, never into another voice, and longer when the
  word is still sounding there.
- «listen» is the second look at the edges that may hold a bit of something else, or miss the end of a word the transcription gave too short:
  the clip is transcribed on its own. A word that is not its phrase's makes that edge step back to the dip before it, and one of its own that
  is missing makes it go on to the next pause.

Measured on 2026-12-29 over 514 clips of six projects (EXPERIMENT_LOG). Times are seconds of the samples given, which are 48 kHz and best
without noise. numpy only: the caller gives the transcription.
"""

import difflib
import re
import unicodedata

import numpy as np

from scene_joins import RATE, clear_of

# Everything is measured in steps of 5 ms, each averaged with its neighbours.
STEP = 240
PER_SECOND = RATE // STEP
# A piece shorter than this can go whatever it says: what lasts longer stays unless it is what the phrase beside it says.
SHORT = 0.15
# What an edge goes on for has at least this many steps of voice: a quiet stretch is not the word that was missing.
VOICED = 8
# And before the phrase it runs into it: a sound, a pause of 120 ms and then the phrase is another sound.
APART = 24
TRIES = 5


def steps(seconds):
    return int(round(seconds * PER_SECOND))


def levels(audio):
    """The loudness of each step in dB, without what is below a voice: a hum is not one."""
    count = len(audio) // STEP
    if not count:
        return np.array([-90.0])
    wave = np.fft.rfft(np.asarray(audio, dtype="float64"))
    wave *= np.clip((np.fft.rfftfreq(len(audio), 1 / RATE) - 70) / 60, 0, 1)
    power = (np.fft.irfft(wave, len(audio))[:count * STEP].reshape(count, STEP) ** 2).mean(1)
    return 10 * np.log10(np.convolve(np.pad(power, 1, mode="edge"), np.ones(3) / 3, "valid") + 1e-9)


def smooth(level):
    return np.convolve(np.pad(level, 1, mode="edge"), np.ones(3) / 3, "valid")


class Phrase:
    """The sound around a phrase and its words' times, in steps: its first word, the end of its last one and the words beside it."""

    def __init__(self, audio, first, last_end, previous=None, following=None):
        self.audio = audio
        self.level = levels(audio)
        self.first, self.first_end, self.last_end = steps(first[0]), steps(first[1]), steps(last_end)
        self.previous = None if previous is None else steps(previous)
        self.following = None if following is None else steps(following)
        self.seconds = last_end, following
        said = self.level[max(0, self.first):max(self.first + 1, self.last_end)]
        self.top = float(np.percentile(said, 95)) if len(said) else float(self.level.max())
        floor = np.percentile(self.level, 8)
        # A voice is what stands over the quiet of the scene, and never what is 30 dB under the phrase's own.
        self.voice = max(self.top - 30, min(floor + 8, self.top - 18))
        self.on = self.level > self.voice
        self.end_of = len(self.level) - 1

    def quietest(self, low, high):
        """The last of the quietest points of a stretch."""
        low, high = max(0, low), min(len(self.level), high)
        if high - low < 2:
            return min(max(low, 0), len(self.level))
        part = smooth(self.level[low:high])
        near = np.flatnonzero(part <= part.min() + 1)
        run = np.split(near, np.flatnonzero(np.diff(near) > 1) + 1)[-1]
        return low + int(run[part[run].argmin()])

    def start(self):
        """The step the clip starts at, and whether another sound runs into the phrase there."""
        on, word, before = self.on, self.first, self.previous
        far = max(0, word - 50)
        low = far if before is None or before <= far else max(far, before - 8)
        beside = before is not None and word - before < 24
        # Something sounds nearly all the way to the word: a laugh, a shout or another voice.
        busy = not beside and on[low:max(low + 1, word)].mean() > .6
        a, b = max(low, word - 4), max(word + 4, min(self.first_end, word + 120)) + 1
        i = min(self.end_of, a + int(self.level[a:b].argmax())) if len(self.level[a:b]) else min(self.end_of, a)
        found = i
        if busy:
            after = self.after_pause()
            if after is not None:
                i = found = after
        gap = 0
        while i >= low:
            if on[i]:
                found, gap = i, 0
            else:
                gap += 1
                # Inside the word a consonant can be a gap of 130 ms; before it, one of 45 ms ends the voice.
                inside = i > word + 6 and found > word + 6 and not (found == i + gap and gap > 8 and busy)
                if gap > (26 if inside else 9):
                    break
            i -= 1
        if i < low and gap <= 5:
            near = before is not None and (beside or before > word - 34)
            return self.quietest(max(low, word - 28, before - 6 if near else 0), word + 4), True
        q = found - 1
        while q >= 0 and not on[q] and found - q <= 16:
            q -= 1
        return max(0, found - min(10, max(2, (found - q) * 2 // 3))), False

    def after_pause(self):
        """The voice that follows the last pause of 40 ms or more around the start of the first word, or None."""
        half = self.first + int(.6 * (self.first_end - self.first))
        i, best = self.first - 10, None
        while i < half:
            if not self.on[min(max(i, 0), self.end_of)]:
                k = i
                while k < self.end_of and not self.on[k]:
                    k += 1
                if k - i >= 8 and k <= half:
                    best = k
                i = k
            i += 1
        return best

    def end(self):
        """The step the clip ends at."""
        level, on, word, limit = self.level, self.on, self.last_end, self.following
        reach = min(word + 70, self.end_of)
        if limit is not None and limit < reach:
            last_end, following = self.seconds
            place = lambda seconds: min(max(int(round(seconds * RATE)), 0), len(self.audio))
            return clear_of(self.audio, place, last_end, following, .35, 1) / STEP
        if not on[reach]:
            return reach
        # Something still sounds there: the phrase itself, or another voice after a pause.
        q = reach
        while q > word - 10 and (on[q] or on[q - 1]):
            q -= 1
        k = q
        while k > word - 40 and not on[k]:
            k -= 1
        pause = q - k
        own = level[max(0, word - 60):k + 1].max() if k >= 0 else self.top
        if q > word - 10 and pause >= 6 and (pause >= 16 or level[q:reach + 1].max() > own + 6 or limit is not None and limit - q <= 40):
            return k + max(2, min(30, pause * 2 // 3))
        far = min(self.end_of, word + 130, limit - 2 if limit is not None else 10 ** 9)
        r = reach
        while r < far and (on[r] or on[min(r + 1, self.end_of)]):
            r += 1
        fading = r < far and level[reach:r + 1].max() <= level[max(0, reach - 12):reach + 1].max() + 2
        return min(r + 10, far) if fading else reach

    def pauses(self, low, high, side):
        """Where the sound stops or dips in a stretch, in order: in a pause, up to 150 ms after the voice before it for an end (1), and up to 50 ms
        before the voice after it for a start (-1)."""
        low, high = max(0, low), min(len(self.level), high)
        found, i = set(dips(self.level, low, high)), low
        while i < high:
            k = i
            while k < len(self.on) and not self.on[k]:
                k += 1
            if k - i >= 4:
                found.add(i + min(30, (k - i) * 2 // 3) if side > 0 else k - min(10, (k - i) * 2 // 3))
            i = max(k, i + 1)
        return sorted(p for p in found if low <= p < high)

    def longest_pause(self, low, high):
        """The longest stretch without voice from a step to the first voice after another."""
        while high < self.end_of and not self.on[high]:
            high += 1
        voiced = np.flatnonzero(self.on[low:high + 1])
        return int(np.diff(voiced).max()) if len(voiced) > 1 else 0

    def edges(self):
        """The clip's start and end in seconds, and whether either is worth hearing: it may hold a bit of something else, or miss some of its own."""
        start, runs_in = self.start()
        end = self.end()
        loud = self.voice + 18
        inside = lambda a, b: self.level[max(0, a):max(0, b)]
        s, e = int(start), int(end)
        doubtful = runs_in or bool((inside(s + 2, s + 6) > loud).any()) or bool((inside(e - 5, e) > loud).any())
        # Something sounds between the end and the next word: the last one may end later than it is said to.
        if self.following is not None and e < self.following - 2:
            doubtful = doubtful or int(self.on[e + 2:self.following].sum()) >= 4
        return start / PER_SECOND, end / PER_SECOND, doubtful


def edges(audio, first, last_end, previous=None, following=None):
    """The edges of a phrase: «first» is its first word's start and end, «last_end» the end of its last one, «previous» where the word
    before it ends and «following» where the one after it starts."""
    return Phrase(audio, first, last_end, previous, following).edges()


# ------------------------------------------------------------------ the second listening
def words(text):
    """A text's words to compare: no case, no signs, and one by one the characters of a language written without spaces."""
    result = []
    for word in re.split(r"[\s\-–—]+", unicodedata.normalize("NFKC", text).casefold()):
        word = "".join(c for c in word if c.isalnum() or unicodedata.category(c) in ("Mn", "Mc") or c in "'’").replace("’", "'").strip("'")
        if any("\u0e00" <= c <= "\u0eff" or "\u3040" <= c <= "\u30ff" or "\u3400" <= c <= "\u9fff" for c in word):
            result.extend(word)
        elif word:
            result.append(word)
    return result


def compare(want, got):
    """How many words are missing and how many are extra at the start, and the same at the end; None when nothing is the same."""
    same = [b for b in difflib.SequenceMatcher(None, want, got, autojunk=False).get_matching_blocks() if b.size]
    if not same:
        return None
    first, last = same[0], same[-1]
    return first.a, first.b, len(want) - last.a - last.size, len(got) - last.b - last.size


def alike(a, b):
    """Whether two words may be one heard twice: a cut word is heard as a shorter or a similar one."""
    a, b = a.replace("'", ""), b.replace("'", "")
    return min(len(a), len(b)) >= 2 and (a.startswith(b) or b.startswith(a)) or difflib.SequenceMatcher(None, a, b, autojunk=False).ratio() >= .6


def dips(level, low, high):
    """The points where the sound falls at least 3 dB under what is within 50 ms on both sides."""
    v = smooth(level)
    return [i for i in range(max(2, low), min(len(v) - 2, high))
            if v[i] == v[max(0, i - 4):i + 5].min() and v[max(0, i - 10):i].max() > v[i] + 3 and v[i + 1:i + 11].max() > v[i] + 3]


def listen(audio, start, end, first, last_end, text, before, after, hear, previous=None, following=None):
    """The clip's edges once it has been heard on its own. «hear» gives the text of some samples; «before» and «after» are the words said
    beside the phrase, and «previous» and «following» where the nearest ones end and start. An extra word at an edge makes it step back to a dip
    where the word is gone and the phrase still says all of its own; it only counts when the piece that goes is a scrap or says what the phrase
    beside it says: a character's «oh» before the phrase stays. A word of the phrase that is missing makes the edge go on to the first pause where
    it is heard, if nothing else is heard with it."""
    def said(a, b):
        piece = np.array(audio[max(0, int(a * RATE)):int(b * RATE)], dtype="float32")
        fade = min(480, len(piece) // 2)
        if fade:
            ramp = np.linspace(0, 1, fade, dtype="float32")
            piece[:fade] *= ramp
            piece[-fade:] *= ramp[::-1]
        return words(hear(piece))

    want, phrase = words(text), Phrase(audio, first, last_end, previous, following)
    if not want:
        return start, end
    level, step = phrase.level, lambda seconds: int(seconds * PER_SECOND)
    got = said(start, end)
    found = compare(want, got)
    of = lambda extra, beside: any(alike(a, b) for a in extra for b in beside)
    new_start, new_end = start, end
    if found is None or found[2] > 0:
        far = last_end + .35 if following is None else min(last_end + .35, following + .06)
        points = [p for p in phrase.pauses(step(end) + 4, step(far), 1) if phrase.on[step(end):p].sum() >= VOICED]
        for point in points[:TRIES]:
            now = compare(want, said(start, (point + 1) / PER_SECOND))
            if now is not None and now[2] == 0:
                if now[3] == 0:
                    new_end, found = (point + 1) / PER_SECOND, now
                break
    if found is None or found[0] > 0:
        far = first[0] - .35 if previous is None else max(first[0] - .35, previous - .06)
        points = [p for p in phrase.pauses(step(far), step(start) - 3, -1)
                  if phrase.on[p:step(start)].sum() >= VOICED and phrase.longest_pause(p, step(start)) < APART]
        for point in points[::-1][:TRIES]:
            now = compare(want, said(max(0, point - 1) / PER_SECOND, new_end))
            if now is not None and now[0] == 0:
                if now[1] == 0:
                    new_start = max(0, point - 1) / PER_SECOND
                break
    if found is None:
        return new_start, new_end
    if found[2] == 0 and found[3] > 0:
        theirs = of(got[-found[3]:], words(after)[:3])
        for dip in sorted(dips(level, int((last_end - .08) * PER_SECOND), int(end * PER_SECOND) - 4), reverse=True)[:TRIES]:
            at = (dip + 1) / PER_SECOND
            now = compare(want, said(start, at))
            if now is None or now[2] > 0:
                break
            if now[3] == 0:
                if theirs or end - at < SHORT:
                    new_end = at
                break
    if found[0] == 0 and found[1] > 0:
        theirs = of(got[:found[1]], words(before)[-3:])
        for dip in dips(level, int(start * PER_SECOND) + 4, int((first[0] + first[1]) / 2 * PER_SECOND) + 8)[:TRIES]:
            at = (dip - 1) / PER_SECOND
            now = compare(want, said(at, new_end))
            if now is None or now[0] > 0:
                break
            if now[1] == 0:
                if theirs or at - start < SHORT:
                    new_start = at
                break
    return new_start, new_end
