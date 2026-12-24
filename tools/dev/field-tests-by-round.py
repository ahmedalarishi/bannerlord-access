"""Lists what awaits a test in the game by the round that last touched it.

Every item of the field tests ends with the rounds that built or changed it, in square
brackets. The status counts the items and names none of them by round; this prints
their short names for each round, the newest round first, so that such a list never has
to be kept by hand, and cannot go stale.

Usage, from the repository's folder:
  python tools/dev/field-tests-by-round.py <folder>

<folder> holds the field-test files, FIELD-TESTS.md and the files whose names begin the
same way: the repository's docs folder. The last line counts the items and names the
oldest round. An item whose line does not end with its rounds is named, and nothing is
listed then.
"""
import io
import os
import re
import sys

ITEM = re.compile(r"^- \*\*([A-Z]+)(\d+)\.\*\*.*$", re.MULTILINE)
ROUNDS = re.compile(r"\[(\d+(?:, \d+)*)\][ \t]*$")


def items(folder):
    """Each item as (letters, number, last round, file). The round is None where the line ends with none."""
    found = []
    for name in sorted(os.listdir(folder)):
        if not (name.startswith("FIELD-TESTS") and name.endswith(".md")):
            continue
        text = io.open(os.path.join(folder, name), encoding="utf-8").read().replace("\r\n", "\n")
        for line in ITEM.finditer(text):
            rounds = ROUNDS.search(line.group(0))
            last = max(int(number) for number in rounds.group(1).split(", ")) if rounds else None
            found.append((line.group(1), int(line.group(2)), last, name))
    return found


def in_words(names):
    """Short names in their order, three or more in a row as "P77 to P79"."""
    names = sorted(names)
    said = []
    start = 0
    while start < len(names):
        end = start
        while end + 1 < len(names) and names[end + 1] == (names[end][0], names[end][1] + 1):
            end += 1
        if end - start >= 2:
            said.append("%s%d to %s%d" % (names[start] + names[end]))
        else:
            said.extend("%s%d" % name for name in names[start:end + 1])
        start = end + 1
    return ", ".join(said)


def main():
    if len(sys.argv) != 2 or not os.path.isdir(sys.argv[1]):
        raise SystemExit(__doc__)
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", newline="\n")
    found = items(sys.argv[1])
    if not found:
        raise SystemExit("No item of the field tests was found in %s. It has to be the folder that holds FIELD-TESTS.md." % sys.argv[1])
    without = [item for item in found if item[2] is None]
    for letters, number, _, name in without:
        print("%s: the line of %s%d does not end with its rounds in square brackets, as in [165] or [118, 154]." % (name, letters, number))
    if without:
        raise SystemExit(1)
    by_round = {}
    for letters, number, last, _ in found:
        by_round.setdefault(last, []).append((letters, number))
    for last in sorted(by_round, reverse=True):
        print("Round %d: %s." % (last, in_words(by_round[last])))
    print("%d items, the oldest from round %d." % (len(found), min(by_round)))


if __name__ == "__main__":
    main()
