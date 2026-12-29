"""D322: where a clip starts and ends, on sounds made here. Run by the suite with the engine's Python when it is on the PC, or by hand:

    python tests/inference/test_clip_cuts.py
"""

import sys
import unittest
from pathlib import Path

import numpy as np

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "src" / "inference"))
import clip_cuts  # noqa: E402
import scene_joins  # noqa: E402

RATE = 48000


def scene(seconds, *sounds, floor=0.0005, hum=0.0):
    """Quiet with a voice in each stretch: (start, end, loudness), and a hum under everything."""
    t = np.arange(int(seconds * RATE)) / RATE
    audio = np.random.default_rng(1).normal(0, floor, len(t)) + hum * np.sin(2 * np.pi * 50 * t)
    for start, end, loud in sounds:
        a, b = int(start * RATE), int(end * RATE)
        audio[a:b] += loud * sum(np.sin(2 * np.pi * 180 * k * t[a:b]) / k for k in range(1, 6))
    return audio.astype("float32")


class Edges(unittest.TestCase):
    def near(self, value, wanted, within=0.02):
        self.assertLessEqual(abs(value - wanted), within, f"{value} for {wanted}")

    def test_the_voice_and_not_the_words_times(self):
        # The transcription says 1.0 and the voice starts at 1.2, or before what it says.
        for voice in (1.2, 0.85):
            start, end, doubtful = clip_cuts.edges(scene(3.2, (voice, 2.0, .2)), (1.0, 1.5), 2.0)
            self.near(start, voice - .05)
            self.near(end, 2.35)
            self.assertFalse(doubtful)

    def test_a_hum_is_not_a_voice(self):
        start, end, _ = clip_cuts.edges(scene(3.2, (1.2, 2.0, .2), hum=.1), (1.0, 1.5), 2.0)
        self.near(start, 1.15)
        self.near(end, 2.35)

    def test_what_was_said_before_stays_out(self):
        start, _, doubtful = clip_cuts.edges(scene(3.2, (.2, .85, .2), (1.1, 2.0, .2)), (.98, 1.5), 2.0, previous=.86)
        self.near(start, 1.05)
        self.assertFalse(doubtful)

    def test_another_sound_running_into_the_word_is_doubtful(self):
        start, _, doubtful = clip_cuts.edges(scene(3.2, (.2, 1.02, .2), (1.03, 2.0, .2)), (1.0, 1.5), 2.0, previous=.99)
        self.near(start, 1.02, .03)
        self.assertTrue(doubtful)

    def test_the_end_never_enters_the_next_word(self):
        _, end, _ = clip_cuts.edges(scene(3.2, (1.0, 2.0, .2), (2.2, 3.0, .2)), (1.0, 1.5), 2.0, following=2.2)
        self.assertGreater(end, 1.98)
        self.assertLess(end, 2.2)
        # One the transcription does not know of: another voice after a pause.
        _, end, _ = clip_cuts.edges(scene(3.6, (1.0, 2.0, .2), (2.2, 3.4, .2)), (1.0, 1.5), 2.0)
        self.assertGreater(end, 1.98)
        self.assertLess(end, 2.2)

    def test_a_last_word_said_to_end_too_soon_is_worth_hearing(self):
        # The next word is at 2.3 and something sounds after the last one's end: it may be the rest of it.
        said = ((1.0, 1.95, .2), (2.05, 2.2, .2), (2.35, 3.0, .2))
        self.assertTrue(clip_cuts.edges(scene(3.2, *said), (1.0, 1.5), 2.0, following=2.3)[2])
        self.assertFalse(clip_cuts.edges(scene(3.2, said[0], said[2]), (1.0, 1.5), 2.0, following=2.3)[2])

    def test_a_word_still_sounding_is_not_cut(self):
        _, end, _ = clip_cuts.edges(scene(4, (1.0, 2.5, .2)), (1.0, 1.5), 2.0)
        self.assertGreater(end, 2.49)

    def test_a_file_that_starts_or_ends_there(self):
        start, end, _ = clip_cuts.edges(scene(1.0, (0, .95, .2)), (0, .4), .95)
        self.assertGreaterEqual(start, 0)
        self.assertLessEqual(end, 1.0)
        self.assertGreater(end, .94)


class Listening(unittest.TestCase):
    """The clip hears itself: «hear» is told what each stretch of a made scene says."""

    def cut(self, said, first, last_end, text, before="", after="", start=None, end=None, previous=None, following=None, quiet=()):
        audio = scene(4, *[(a, b, .2) for a, b, _ in said])
        for a, b in quiet:
            audio[int(a * RATE):int(b * RATE)] *= .002
        start, end = start if start is not None else said[0][0] - .02, end if end is not None else said[-1][1] + .02
        spans = []

        def hear(piece):
            # What lies whole in the piece is heard: its place is told by its own samples.
            at = next(i for i in range(int(3.99 * RATE)) if np.array_equal(audio[i + 600:i + 700], piece[600:700])) / RATE
            spans.append((at, at + len(piece) / RATE))
            return " ".join(word for a, b, word in said if a >= at - .01 and b <= at + len(piece) / RATE + .01)

        return clip_cuts.listen(audio, start, end, first, last_end, text, before, after, hear, previous, following)

    def test_a_scrap_goes(self):
        start, end = self.cut([(1.0, 1.08, "uh"), (1.12, 2.0, "come here")], (1.1, 1.5), 2.0, "Come here.")
        self.assertGreater(start, 1.07)
        self.assertLess(start, 1.13)
        self.assertGreaterEqual(end, 2.0)

    def test_a_longer_word_of_the_same_moment_stays(self):
        start, _ = self.cut([(1.0, 1.3, "oh"), (1.35, 2.0, "sure yeah")], (1.1, 1.8), 2.0, "Sure, yeah.")
        self.assertLess(start, 1.0)

    def test_the_next_phrases_word_goes_however_long(self):
        said = [(1.0, 1.9, "you know rick"), (1.96, 2.3, "who")]
        _, end = self.cut(said, (1.0, 1.3), 1.95, "You know, Rick.", after=" Who's that?")
        self.assertGreater(end, 1.89)
        self.assertLess(end, 1.98)
        _, end = self.cut(said, (1.0, 1.3), 1.95, "You know, Rick.", after=" Get out.")
        self.assertGreater(end, 2.3)

    def test_nothing_changes_when_a_word_would_go(self):
        # The only dip is inside the phrase.
        start, end = self.cut([(1.0, 1.5, "uh come"), (1.56, 2.0, "here")], (1.4, 1.7), 2.0, "Come here.")
        self.assertLess(start, 1.0)
        self.assertGreaterEqual(end, 2.0)

    def test_a_last_word_cut_in_two_is_whole_again(self):
        # «stupid» goes on after a consonant, and the transcription ends it there.
        said = [(1.0, 1.5, "what are you"), (1.56, 2.0, "stupid"), (2.1, 2.7, "we")]
        inside = dict(last_end=1.75, text="What are you, stupid?", end=1.76, following=2.08, quiet=[(1.74, 1.82)])
        start, end = self.cut(said, (1.0, 1.2), **inside)
        self.assertLess(start, 1.0)
        self.assertGreater(end, 1.99)
        self.assertLess(end, 2.11)
        # With the next word stuck to it there is no place where it is alone.
        said[2] = (2.0, 2.7, "we")
        self.assertEqual(self.cut(said, (1.0, 1.2), **inside)[1], 1.76)

    def test_a_first_word_cut_in_two_is_whole_again(self):
        said = [(1.0, 1.4, "grandpa"), (1.46, 2.0, "come here")]
        start, end = self.cut(said, (1.2, 1.4), 2.0, "Grandpa, come here.", start=1.21, quiet=[(1.16, 1.2)])
        self.assertLess(start, 1.0)
        self.assertGreater(start, .9)
        self.assertGreaterEqual(end, 2.0)

    def test_a_sound_apart_from_the_phrase_is_not_its_word(self):
        # The transcription hears one word less in the clip alone, and before it there is only a knock and a pause.
        said = [(.8, .9, "piss"), (1.2, 1.6, "suit")]
        self.assertEqual(self.cut(said, (1.1, 1.5), 1.6, "Piss suit!", start=1.15)[0], 1.15)

    def test_words_of_any_language(self):
        self.assertEqual(clip_cuts.words("¡Mañana, Señor! It’s well-known…"), ["mañana", "señor", "it's", "well", "known"])
        self.assertEqual(clip_cuts.words("行くぞ!"), ["行", "く", "ぞ"])
        self.assertTrue(clip_cuts.alike("who", "who's") and clip_cuts.alike("mr", "mr") and not clip_cuts.alike("oh", "sure"))


class JoinedLine(unittest.TestCase):
    def test_a_line_starts_and_ends_as_a_clip_does(self):
        # What was said just before its first sentence, and just after its last one, stays out.
        audio = scene(12, (.6, 1.3, .2), (1.5, 2.6, .2), (6.0, 7.0, .2), (7.2, 7.9, .2)).astype("float64")
        made = [(int(1.35 * RATE), int(2.7 * RATE)), (int(5.9 * RATE), int(7.3 * RATE))]
        line, parts, doubtful = scene_joins.outer_edges(
            {"joins": [{"first": [1.4, 2.6], "firstLimit": [1.3, 5], "second": [6.0, 7.0], "secondLimit": [3, 7.2]}], "opens": 1.9},
            np.zeros(sum(b - a for a, b in made)), made, audio, audio, 0.0)
        self.assertLessEqual(abs(parts[0][0] / RATE - 1.45), .03)
        self.assertTrue(6.98 < parts[1][1] / RATE < 7.2)
        self.assertEqual(len(line), sum(b - a for a, b in parts))
        self.assertEqual((parts[0][1], parts[1][0]), (int(2.7 * RATE), int(5.9 * RATE)))
        self.assertFalse(doubtful)


if __name__ == "__main__":
    unittest.main()
