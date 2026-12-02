"""Makes one commit per concern out of a working folder, also where one file carries two concerns.

A file with two concerns is staged hunk by hunk: `git diff -U0` gives each change by
itself, the hunks of one concern are chosen by what they contain, and
`git apply --cached --unidiff-zero` stages them. Nothing is interactive.

Usage, from the repository's folder:
  python tools/dev/stage-by-hunk.py <plan file> plan
  python tools/dev/stage-by-hunk.py <plan file> commit [<message file> ...]

"plan" shows which hunk goes where and touches nothing. "commit" makes the commits, all
of them or only those whose message files are named.

The plan file is Python. It sets:
  MSG      the folder that holds the commit message files
  COMMITS  a list of (message file, [paths staged whole], [(path, wanted, label), ...])
where `wanted` takes a hunk's bytes and says whether it belongs to this commit. The
helpers has(...) and has_none(...) are given to the plan file: has(b"word") chooses
the hunks that hold one of the given byte strings.

Build each commit by itself afterwards (check-each-commit.py): a chosen hunk that needs
one that was left out shows only there.
"""
import os
import re
import runpy
import subprocess
import sys
import tempfile


def git(*args, data=None):
    done = subprocess.run(("git",) + args, input=data, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if done.returncode != 0:
        raise SystemExit("git %s failed: %s" % (" ".join(args), done.stderr.decode("utf-8", "replace")))
    return done.stdout


def hunks_of(path):
    """The file's unstaged changes as a header and single hunks."""
    patch = git("diff", "-U0", "--", path)
    if not patch:
        return b"", []
    lines = patch.split(b"\n")
    first = next(i for i, line in enumerate(lines) if line.startswith(b"@@"))
    header = b"\n".join(lines[:first]) + b"\n"
    hunks, current = [], None
    for line in lines[first:]:
        if line.startswith(b"@@"):
            if current is not None:
                hunks.append(b"\n".join(current) + b"\n")
            current = [line]
        elif line != b"":
            # A line of a patch is never empty (a blank line of the file still has its sign):
            # the one empty piece is what follows the patch's last line end.
            current.append(line)
    if current is not None:
        hunks.append(b"\n".join(current) + b"\n")
    return header, hunks


HUNK_HEADER = re.compile(rb"^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@(.*)$")


def renumber(chosen):
    """The chosen hunks with the new side's line numbers as they are when only these are applied.

    A hunk without context is placed by its line numbers, and for an insertion by the NEW side's number.
    The numbers `git diff` wrote count every hunk before it, also the ones left out here: an insertion
    then lands a line or more too late (found in round 111 by building each commit by itself: two did
    not build). The convention: an insertion "-N,0" goes after old line N and starts at new line
    N + delta + 1; a removal "+M,0" has M = N + delta - 1; anything else starts at N + delta, where
    delta is what the chosen hunks before it added.
    """
    delta = 0
    renumbered = []
    for hunk in chosen:
        first, rest = hunk.split(b"\n", 1)
        match = HUNK_HEADER.match(first)
        if match is None:
            raise SystemExit("not a hunk header: %r" % first)
        old_start = int(match.group(1))
        old_count = int(match.group(2)) if match.group(2) is not None else 1
        new_count = int(match.group(4)) if match.group(4) is not None else 1
        if old_count == 0:
            new_start = old_start + delta + 1
        elif new_count == 0:
            new_start = old_start + delta - 1
        else:
            new_start = old_start + delta
        renumbered.append(b"@@ -%d,%d +%d,%d @@%s\n" % (old_start, old_count, new_start, new_count, match.group(5)) + rest)
        delta += new_count - old_count
    return renumbered


def stage_hunks(path, wanted, plan_only, label):
    header, hunks = hunks_of(path)
    chosen = [hunk for hunk in hunks if wanted(hunk)]
    print("  %s: %d of %d hunks for %s" % (path, len(chosen), len(hunks), label))
    for hunk in chosen:
        first = hunk.split(b"\n")[1][:90].decode("utf-8", "replace") if b"\n" in hunk else ""
        print("      " + hunk.split(b"\n")[0].decode() + "  " + first)
    if plan_only or not chosen:
        return
    with tempfile.NamedTemporaryFile(delete=False, suffix=".patch") as handle:
        handle.write(header + b"".join(renumber(chosen)))
        name = handle.name
    try:
        git("apply", "--cached", "--unidiff-zero", "--whitespace=nowarn", name)
    finally:
        os.remove(name)


def has(*markers):
    return lambda hunk: any(marker in hunk for marker in markers)


def has_none(*markers):
    return lambda hunk: not any(marker in hunk for marker in markers)


def main():
    if len(sys.argv) < 3 or sys.argv[2] not in ("plan", "commit"):
        raise SystemExit(__doc__)
    plan = runpy.run_path(sys.argv[1], init_globals={"has": has, "has_none": has_none})
    messages, commits = plan["MSG"], plan["COMMITS"]
    mode = sys.argv[2]
    only = sys.argv[3:]  # message files to make now, in order; none: all

    for message, whole, partial in commits:
        if mode == "commit" and only and message not in only:
            continue
        print(open(os.path.join(messages, message), encoding="utf-8").readline().strip())
        if mode == "plan":
            for path in whole:
                print("  " + path + ("" if os.path.exists(path) else "   MISSING"))
            for path, wanted, label in partial:
                stage_hunks(path, wanted, True, label)
            continue
        for path, wanted, label in partial:
            stage_hunks(path, wanted, False, label)
        git("add", "--", *whole)
        git("commit", "-q", "-F", os.path.join(messages, message))
        print("  committed " + git("rev-parse", "--short", "HEAD").decode().strip())

    if mode == "commit":
        print(git("status", "--short").decode() or "working tree clean")


if __name__ == "__main__":
    main()
