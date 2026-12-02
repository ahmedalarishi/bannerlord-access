"""Round 113: cut the old live status and the manual's old testing section into entries.

Nothing tracked may be lost when the old status is rewritten into short documents. So
every entry of the old texts gets an id here, and where-it-went.txt gives each id one
line saying where the entry went. count-where-it-went.py checks both sides.

The entries, each with the letter its ids start with:
  S  a block of the old status that is taken as one piece
  W  a bullet of "What works"
  H  a bullet of the handoff checklist
  A  a check awaiting a field test: the numbered items, cut at semicolons
  X  the watch items, one piece for each round they name
  O  a bullet of the open items
  N  a numbered next target
  M  a bullet of the manual's "Testing status" section

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/list-old-status.py <commit> [--marks] [--full=<id start>]
With --marks only the entries are printed that carry a mark of untested work.
With --full=A the entries whose id starts with A are printed whole; without it each entry is cut short.
"""
import io
import re
import subprocess
import sys

MARKS = ("AWAITING", "awaiting field", "unexercised", "not verified", "Not verified", "not exercised", "Not exercised",
         "awaits the user", "await the user", "AWAIT")

BLOCKS = [
    ("S-MILESTONES", "**Milestones reached, in order**"),
    ("W", "**What works**"),
    ("S-TOOLBOX", "**The generic mechanics toolbox**"),
    ("S-DEPLOY", "**Deploy loop**"),
    ("S-METHOD", "**The method that works (keep it)**"),
    ("S-KEYS", "**Keys in use by us**"),
    ("H", "**HANDOFF CHECKLIST"),
    ("A", "**AWAITING FIELD VERIFICATION"),
    ("S-VERIFIED", "**Field-verified since the last snapshot"),
    ("X", "**Watch items"),
    ("O", "**Open items**"),
    ("N", "**Next targets, user-priority order**"),
]


def git_show(commit, path):
    raw = subprocess.run(["git", "show", commit + ":" + path], stdout=subprocess.PIPE, check=True).stdout
    return raw.decode("utf-8-sig").replace("\r\n", "\n")


def entries(commit):
    record = git_show(commit, "CLAUDE.md")
    start = record.index("\n## CURRENT STATE")
    end = record.index("\n## ", start + 5)
    status = record[start + 1:end]
    lines = status.split("\n")

    # Which block each line belongs to: a block starts at the line that opens with its bold lead-in.
    owner = []
    current = "S-OPENING"
    for line in lines:
        for key, lead in BLOCKS:
            if line.startswith(lead):
                current = key
        owner.append(current)

    out = []  # (id, text)
    pieces = {}
    for line, key in zip(lines, owner):
        pieces.setdefault(key, []).append(line)

    for key, block in pieces.items():
        if key.startswith("S-"):
            text = " ".join(part for part in block if part)
            out.append((key, text))
        elif key in ("W", "H", "O"):
            n = 0
            lead = block[0]
            out.append((key + "00", lead))
            for line in block[1:]:
                if line.startswith("- "):
                    n += 1
                    out.append(("%s%02d" % (key, n), line[2:]))
                elif line.strip():
                    out.append(("%s%02d+" % (key, n), line.strip()))
        elif key == "N":
            for line in block:
                match = re.match(r"^(\d+)\. (.*)$", line)
                if match:
                    out.append(("N%d" % int(match.group(1)), match.group(2)))
                elif line.strip() and not line.startswith("**Next targets"):
                    out.append(("N+", line.strip()))
        elif key == "A":
            for line in block:
                match = re.match(r"^(\d+)\. (.*)$", line)
                if match:
                    number = int(match.group(1))
                    for k, clause in enumerate(split_checks(match.group(2)), 1):
                        out.append(("A%02d.%d" % (number, k), clause))
                elif line.startswith("**Before anything else"):
                    for k, clause in enumerate(split_checks(line), 1):
                        out.append(("A00.%d" % k, clause))
                elif line.strip() and not line.startswith("**AWAITING"):
                    out.append(("A+", line.strip()))
                elif line.startswith("**AWAITING"):
                    out.append(("A-HEAD", line))
        elif key == "X":
            text = " ".join(part for part in block if part)
            parts = re.split(r"(?=\*\*round \d+\*\*)", text)
            out.append(("X-HEAD", parts[0]))
            for part in parts[1:]:
                number = re.match(r"\*\*round (\d+)\*\*", part).group(1)
                out.append(("X%s" % number, part))

    manual = git_show(commit, "PLAYING.md")
    a = manual.index("\n## Testing status")
    b = manual.index("\n## ", a + 5)
    section = manual[a + 1:b].split("\n")
    n = 0
    buffer = []

    def flush():
        if buffer:
            out.append(("M%02d" % n, " ".join(part.strip() for part in buffer)))

    head = []
    for line in section[1:]:
        if line.startswith("- "):
            if n == 0 and head:
                out.append(("M00", " ".join(part.strip() for part in head if part.strip())))
            flush()
            buffer[:] = [line[2:]]
            n += 1
        elif n == 0:
            head.append(line)
        elif line.strip():
            if line.startswith("  "):
                buffer.append(line)
            else:
                flush()
                buffer[:] = []
                out.append(("M-END", line.strip()))
    flush()

    seen = {}
    unique = []
    for key, text in out:
        seen[key] = seen.get(key, 0) + 1
        unique.append((key if seen[key] == 1 else "%s~%d" % (key, seen[key]), text))
    return unique


def split_checks(text):
    """An awaiting item's single checks: cut at semicolons that stand outside brackets and quotes."""
    parts, depth, quote, current = [], 0, False, []
    for char in text:
        if char == '"':
            quote = not quote
        elif char == "(" and not quote:
            depth += 1
        elif char == ")" and not quote and depth > 0:
            depth -= 1
        if char == ";" and depth == 0 and not quote:
            parts.append("".join(current).strip())
            current = []
        else:
            current.append(char)
    if "".join(current).strip():
        parts.append("".join(current).strip())
    return parts


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", newline="\n")
    only_marks = "--marks" in sys.argv
    whole = [arg[len("--full="):] for arg in sys.argv if arg.startswith("--full=")]
    found = entries(sys.argv[1])
    for key, text in found:
        marked = any(mark in text for mark in MARKS)
        if only_marks and not marked:
            continue
        if whole and not key.startswith(whole[0]):
            continue
        shown = text if whole else text[:78]
        print("%-10s %s %s" % (key, "!" if marked else " ", shown.replace("\n", " ")))
    print("--- %d entries, %d of them carry a mark of untested work" % (
        len(found), sum(1 for _, text in found if any(mark in text for mark in MARKS))))


if __name__ == "__main__":
    main()
