"""Round 113: prove that reordering the manual moved its sections whole and lost nothing.

It shares no code with reorder-manual.py. It reads the manual as a commit has it and as
the working folder has it, and requires:

  - the same opening, up to the first section;
  - the same set of sections, each named once;
  - every section's lines the same, in the same order, blank lines at its end aside;
  - the same lines overall, counted, blank lines aside.

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/prove-manual-reorder.py <commit> PLAYING.md
"""
import collections
import io
import subprocess
import sys


def blocks(text):
    """The opening and the sections of a manual, each as a tuple of its lines."""
    found = collections.OrderedDict()
    name = None
    for line in text.split("\n"):
        if line[:3] == "## ":
            name = line
            if name in found:
                raise SystemExit("NOT PROVEN: two sections are named " + name)
        found.setdefault(name, []).append(line)
    for key in found:
        while found[key] and found[key][-1] == "":
            found[key].pop()
    return found


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    commit, path = sys.argv[1], sys.argv[2]
    before = subprocess.run(["git", "show", commit + ":" + path], stdout=subprocess.PIPE, check=True).stdout.decode("utf-8").replace("\r\n", "\n")
    after = io.open(path, encoding="utf-8", newline="").read().replace("\r\n", "\n")

    old, new = blocks(before), blocks(after)
    problems = []
    if set(old) != set(new):
        problems.append("the sections differ: only before %s, only after %s" % (sorted(set(old) - set(new), key=str), sorted(set(new) - set(old), key=str)))
    for name in old:
        if name in new and old[name] != new[name]:
            problems.append("the lines of %s differ" % (name or "the opening"))
    count_before = collections.Counter(line for line in before.split("\n") if line != "")
    count_after = collections.Counter(line for line in after.split("\n") if line != "")
    if count_before != count_after:
        problems.append("the lines differ overall: %d lines lost, %d lines new" % (
            sum((count_before - count_after).values()), sum((count_after - count_before).values())))
    moved = [name for name, other in zip(old, new) if name != other]

    if problems:
        for problem in problems:
            print("NOT PROVEN: " + problem)
        raise SystemExit(1)
    print("PROVEN: %d sections, %d lines that are not blank, the same before and after; %d sections stand in another place."
          % (len(old) - 1, sum(count_before.values()), len(moved)))


if __name__ == "__main__":
    main()
