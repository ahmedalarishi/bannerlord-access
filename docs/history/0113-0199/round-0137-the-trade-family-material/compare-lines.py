"""Hold the code lines of an old method to those of the class it was cut into (round 137).

Usage, from the repository's folder:
  python compare-lines.py <old text file> <new text file> [<from>=<to> ...]

The old text file holds the old method as the commit before had it, written out first.
Each line is trimmed, and blank lines and lines of only braces are left out. Every <from>
in the new text is put back as <to> first, so a field that took a new name compares as
the same. Prints the lines only the old has and those only the new has, each with how
many times, so that every difference can be named. Round 137 held the trade's and the
barter's lists to their old methods with it; a word changed on purpose in a copy was
listed on both sides.
"""
import collections
import sys


def lines(text):
    for line in text.split("\n"):
        line = line.strip()
        if line and line not in ("{", "}", "};", "});", "})", "},"):
            yield line


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    with open(sys.argv[1], encoding="utf-8") as f:
        old = f.read()
    with open(sys.argv[2], encoding="utf-8") as f:
        new = f.read()
    for pair in sys.argv[3:]:
        before, after = pair.split("=", 1)
        new = new.replace(before, after)
    a = collections.Counter(lines(old))
    b = collections.Counter(lines(new))
    only_old = a - b
    only_new = b - a
    print("old: %d lines, new: %d lines; the same: %d" % (sum(a.values()), sum(b.values()), sum((a & b).values())))
    print("only in the old (%d):" % sum(only_old.values()))
    for line, count in sorted(only_old.items()):
        print("  %dx %s" % (count, line))
    print("only in the new (%d):" % sum(only_new.values()))
    for line, count in sorted(only_new.items()):
        print("  %dx %s" % (count, line))
    return 0


if __name__ == "__main__":
    sys.exit(main())
