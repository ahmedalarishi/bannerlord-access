"""Compares everything the tests said before a change with everything they said after it.

Passing tests do not prove that a player hears the same after a change of the code: at many
places a test reads only the last line that was said. This does, for all that the tests make
the mod say. Where the variable BANNERLORDACCESS_SPEECH_RECORD names a folder, the tests' two
stand-ins of the screen reader write every call they get into it
(tests/BannerlordAccess.Tests/Fakes/SpeechRecord.cs).

Run the same tests once before the change and once after it. Set the variable each time to
the whole path of a new folder, and take it away again afterwards.

Usage, from the repository's folder:
  python tools/dev/compare-speech.py <folder before> <folder after>

The lines of one stand-in, in their order, are a sequence. "The test looks" is a line too: it
says where the test read what was said so far, so the same words at another moment are seen.
Tests run in no fixed order, so the sequences are compared for each test class by
themselves, and each counts as often as it occurs. Where both runs have the same, one line
counts them, and the end is 0. Where not, the end is 1, and each class that differs is shown
with the sequences that one run alone has: two that belong together from the first line on
where they part, any other whole.

It does not see two things. One is the order between two stand-ins of one test: each is
compared by itself. The other is two runs that both ended early at the same place: they are
equal, with fewer classes in the count. So hold the number of tests that passed in each run
against the number you expect.

A record that is not whole is refused, and the end is 2. Before a difference is put down to
the change, two runs of the same code have to be equal.
"""
import collections
import io
import json
import os
import sys

# How many lines of each run are shown from the place on where two sequences part.
SHOWN = 3


class Refused(Exception):
    """There is nothing to compare, and why."""


class Run:
    """What one run of the tests said: the sequences of each class, and how often each test said each."""

    def __init__(self, when, folder):
        names = sorted(name for name in os.listdir(folder) if name.startswith("speech-") and name.endswith(".jsonl"))
        self.when = when
        self.classes = {}
        for name in names:
            for owner, test, calls in stand_ins(os.path.join(folder, name)):
                self.classes.setdefault(owner, {}).setdefault(tuple(calls), collections.Counter())[test] += 1
        if not self.classes:
            raise Refused("Nothing was recorded in %s. The tests write there where BANNERLORDACCESS_SPEECH_RECORD names it." % folder)

    def counted(self, *owners):
        """How much the classes said that are named, and how many they are where none is named and all count."""
        sequences = [pair for owner in owners or self.classes for pair in self.classes[owner].items()]
        parts = [counted(sum(sum(tests.values()) for _, tests in sequences), "stand-in", "stand-ins"),
                 counted(sum(len(calls) * sum(tests.values()) for calls, tests in sequences), "line", "lines")]
        return ", ".join(([] if owners else [counted(len(self.classes), "class", "classes")]) + parts)

    def alone(self, owner, other):
        """The sequences of a class that this run has more often than the other: how much more often, and the tests it is that say them more often."""
        found = {}
        for calls, tests in self.classes[owner].items():
            there = other.classes[owner].get(calls, collections.Counter())
            more = sum(tests.values()) - sum(there.values())
            if more > 0:
                found[calls] = more, sorted(test for test in tests - there if test)
        return found


def stand_ins(path):
    """Each stand-in of one process's file: the test class, the test's name where it has one, and the calls in their order."""
    pages = {}
    with io.open(path, "rb") as file:
        for number, line in enumerate(file, 1):
            try:
                if not line.endswith(b"\n"):
                    raise ValueError("it was cut off")
                page, what, *text = json.loads(line)
                if (what == "made") == (page in pages):
                    raise ValueError("a stand-in is made once, and before its first call")
                if what == "made":
                    pages[page] = [text[0], None, []]
                elif what == "test":
                    pages[page][1] = text[0]
                else:
                    pages[page][2].append((what, *text))
            except (IndexError, TypeError, ValueError) as why:
                raise Refused("%s, line %d: %s. The record is not whole: write it again, into a new folder." % (path, number, why))
    return pages.values()


def counted(number, one, more):
    return "%d %s" % (number, one if number == 1 else more)


def parting(one, other):
    """The place, counted from 0, of the first line where two sequences part."""
    return next((place for place, (mine, its) in enumerate(zip(one, other)) if mine != its), min(len(one), len(other)))


def together(only_before, only_after):
    """Pairs of what belongs together: from the same test, or with lines in common, and the most alike first."""
    pairs = []
    for one, (_, tests) in only_before.items():
        for other, (_, its_tests) in only_after.items():
            same_test = not set(tests).isdisjoint(its_tests)
            shared = sum((collections.Counter(one) & collections.Counter(other)).values())
            if same_test or shared:
                pairs.append(((same_test, shared / (len(one) + len(other)), parting(one, other)), one, other))
    found = {}
    for _, one, other in sorted(pairs, key=lambda pair: pair[0], reverse=True):
        if one not in found and other not in found.values():
            found[one] = other
    return found


def headed(when, calls, more, tests):
    """What a sequence is: how much more often this run has it, in which tests, and how long it is."""
    often = "  %s only %s," % (counted(more, "time", "times"), when)
    if not calls:
        return often + " a stand-in that nothing was said to."
    if tests:
        often += " in %s," % ", ".join(tests[:3] + ([counted(len(tests) - 3, "more test", "more tests")] if len(tests) > 3 else []))
    return "%s %s." % (often, counted(len(calls), "line", "lines"))


def shown(place, when, calls):
    """One line of a sequence, by its number: its text as Python writes it, so that no sign of it is hidden."""
    if place >= len(calls):
        said = "no more lines"
    else:
        what, *text = calls[place]
        said = "%s: %r" % (what, text[0]) if text else what
    return "    %3d %-6s  %s" % (place + 1, when, said)


def differences(owner, before, after):
    """The lines that show how one class differs, none where it does not."""
    for has, lacks in ((before, after), (after, before)):
        if owner not in lacks.classes:
            return ["  The class stands only %s: %s." % (has.when, has.counted(owner))]
    only_before, only_after = before.alone(owner, after), after.alone(owner, before)
    pairs = together(only_before, only_after)
    lines = []
    for one in sorted(only_before, key=repr):
        lines.append(headed("before", one, *only_before[one]))
        if one not in pairs:
            lines.extend(shown(place, "before", one) for place in range(len(one)))
            continue
        other = pairs[one]
        place = parting(one, other)
        lines.append("%s The two part at line %d." % (headed("after", other, *only_after[other]), place + 1))
        if place > 0:
            lines.append(shown(place - 1, "both", one))
        for when, calls in (("before", one), ("after", other)):
            lines.extend(shown(at, when, calls) for at in range(place, max(place + 1, min(place + SHOWN, len(calls)))))
    for other in sorted(set(only_after) - set(pairs.values()), key=repr):
        lines.append(headed("after", other, *only_after[other]))
        lines.extend(shown(place, "after", other) for place in range(len(other)))
    return lines


def main():
    if len(sys.argv) != 3 or not all(os.path.isdir(folder) for folder in sys.argv[1:]):
        print(__doc__, file=sys.stderr)
        return 2
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", newline="\n")
    try:
        if os.path.samefile(sys.argv[1], sys.argv[2]):
            raise Refused("Both names are the same folder, and a record is always equal to itself.")
        before, after = Run("before", sys.argv[1]), Run("after", sys.argv[2])
    except Refused as refused:
        print(refused, file=sys.stderr)
        return 2
    owners = sorted(set(before.classes) | set(after.classes))
    different = 0
    for owner in owners:
        lines = differences(owner, before, after)
        if lines:
            different += 1
            print("\n".join([owner] + lines))
    if different:
        print("Different: %d of %d classes. Before: %s. After: %s." % (different, len(owners), before.counted(), after.counted()))
        return 1
    print("Equal: %s." % before.counted())
    return 0


if __name__ == "__main__":
    sys.exit(main())
