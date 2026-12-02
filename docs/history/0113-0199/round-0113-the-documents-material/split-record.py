"""Round 113: cut the old project record into the frozen archive, word for word.

The old CLAUDE.md is read from git at a given commit and cut between its sections.
Nothing is added to a file and nothing is left out: every file is a plain slice.
Only the byte order mark that opened the old file is dropped.

  rounds 88 to 112          one file each
  the earlier sections      bundled, cut between sections at CEILING characters
  the old live status       one section larger than a file: cut at its paragraph breaks
  the three notes at the end one file

It also writes the index (README.md) with the line range of every section, and the
checksums (SHA256SUMS.txt). prove-split.py, which shares no code with this script,
puts the files back together and compares them with the original.

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/split-record.py <commit> <output folder>
"""
import hashlib
import io
import os
import subprocess
import sys

CEILING = 40000

ROUND_NAMES = {
    88: "game-update-1-5-7",
    89: "first-1-5-7-session-and-approach-review",
    90: "clan-drill-and-board-game",
    91: "seats-conversations-popup-closes",
    92: "the-games-own-prompt",
    93: "four-research-answers",
    94: "activity-words-and-menus",
    95: "partners-heading-key-installer",
    96: "event-log-weapon-mode-enter",
    97: "privacy-scan-and-horses",
    98: "scrubbed-copy-and-sound-research",
    99: "scrubbed-history-in-place",
    100: "sound-plan-and-first-step",
    101: "sound-check-and-licensing",
    102: "sound-step-1b",
    103: "auditions-judged-and-first-fight",
    104: "license-second-fight-comparison",
    105: "hostile-category-third-fight",
    106: "hearing-quiz-friendly-neutral",
    107: "quiz-read-chest-horse-turn",
    108: "path-beacon",
    109: "beacon-tick-and-tracking",
    110: "options-screen",
    111: "order-panel-and-sweep",
    112: "code-review",
}

EARLY_NAMES = [
    "early-1-walking-skeleton-to-overlays.md",
    "early-2-mission-navigation-to-battle-orders.md",
    "early-3-field-round-21-to-round-39.md",
    "early-4-rounds-040-to-058.md",
    "early-5-rounds-059-to-072.md",
    "early-6-rounds-073-to-084.md",
    "early-7-rounds-085-to-087.md",
]

INTRO = """# The project record up to round 112

This folder is the old `CLAUDE.md` as it stood after round 112, cut into files and otherwise unchanged. Every section of it is here, word for word, in exactly one file.

- It was moved here in round 113, from the file as it stood in commit %(commit)s. That file's SHA-256, without the byte order mark that opened it, was %(sha)s.
- Put back together in the order below, these files equal that file, character for character. `docs/history/0113-0199/round-0113-the-documents-material/prove-split.py` checks it.
- The files are frozen. `SHA256SUMS.txt` holds their checksums, and a test compares them.
- Where the text says "this file", "above" or "below", it means the record as it stood then.
- A record is true on its date. Later rounds changed keys, wording and behavior. The code and the living documents win.

## How to find something

Search this folder for a word. Each round from 88 on is one file, so a hit names its round. The earlier, smaller sections are bundled; the list below says which file holds which section, and on which lines.

## The files, in the record's order
"""


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    commit, out = sys.argv[1], sys.argv[2]
    raw = subprocess.run(["git", "show", commit + ":CLAUDE.md"], stdout=subprocess.PIPE, check=True).stdout
    if raw[:3] == b"\xef\xbb\xbf":
        raw = raw[3:]
    if b"\r" in raw:
        raise SystemExit("The stored file holds carriage returns; this script expects LF.")
    full_commit = subprocess.run(["git", "rev-parse", commit], stdout=subprocess.PIPE, check=True).stdout.decode().strip()
    text = raw.decode("utf-8")
    lines = text.split("\n")

    # Sections: a line that starts with "## " opens one. What stands before the first is the opening.
    starts = [i for i, line in enumerate(lines) if line.startswith("## ")]
    bounds = [0] + starts + [len(lines)]
    sections = [(a, b) for a, b in zip(bounds, bounds[1:]) if b > a]

    def find(prefix):
        hits = [n for n, (a, _) in enumerate(sections) if lines[a].startswith(prefix)]
        if len(hits) != 1:
            raise SystemExit("%r: expected one section, found %d" % (prefix, len(hits)))
        return hits[0]

    def size(a, b):
        return sum(len(line) + 1 for line in lines[a:b])

    files = []  # (name, first line, end line), in the record's order

    def add(name, first_section, end_section):
        files.append((name, sections[first_section][0], sections[end_section - 1][1]))

    principles = find("## Who's building this")
    first_early = find("## State as of 2026-07-15")
    round_88 = find("## Round 88:")
    status = find("## CURRENT STATE")
    tail = find("## Early roadmap")

    add("origins-1-opening-and-layout-as-of-round-112.md", 0, principles)
    add("origins-2-principles-research-design.md", principles, first_early)

    group_start, group_size, bundle = first_early, 0, 0
    for n in range(first_early, round_88):
        chars = size(*sections[n])
        if group_size + chars > CEILING and n > group_start:
            add(EARLY_NAMES[bundle], group_start, n)
            bundle += 1
            group_start, group_size = n, 0
        group_size += chars
    add(EARLY_NAMES[bundle], group_start, round_88)
    if bundle + 1 != len(EARLY_NAMES):
        raise SystemExit("The early sections made %d bundles, not %d: the names no longer fit." % (bundle + 1, len(EARLY_NAMES)))

    for number in range(88, 113):
        n = find("## Round %d:" % number)
        add("round-%04d-%s.md" % (number, ROUND_NAMES[number]), n, n + 1)
    if find("## Round 112:") + 1 != status:
        raise SystemExit("Something stands between round 112 and the live status.")

    # The live status is one section larger than a file: cut where a blank line ends a paragraph.
    a, b = sections[status]
    part_start, part_size, part = a, 0, 0
    paragraph_start = a
    for i in range(a, b):
        if lines[i] == "" or i == b - 1:
            paragraph_end = i + 1
            chars = size(paragraph_start, paragraph_end)
            if part_size + chars > CEILING and paragraph_start > part_start:
                part += 1
                files.append(("status-after-round-112-part-%d.md" % part, part_start, paragraph_start))
                part_start, part_size = paragraph_start, 0
            part_size += chars
            paragraph_start = paragraph_end
    part += 1
    files.append(("status-after-round-112-part-%d.md" % part, part_start, b))

    add("early-notes-from-the-end-of-the-record.md", tail, len(sections))

    # The files cover the record once, in order.
    position = 0
    for name, first, end in files:
        if first != position:
            raise SystemExit("%s does not start where the last file ended." % name)
        position = end
    if position != len(lines):
        raise SystemExit("The files do not reach the record's end.")

    os.makedirs(out, exist_ok=True)
    index = [INTRO % {"commit": full_commit, "sha": hashlib.sha256(raw).hexdigest()}]
    total = 0
    for name, first, end in files:
        body = "\n".join(lines[first:end])
        if end < len(lines):
            body += "\n"  # the line end that separated this file's last line from the next file's first
        with io.open(os.path.join(out, name), "w", encoding="utf-8", newline="") as handle:
            handle.write(body)
        total += len(body)
        index.append("\n### %s\n" % name)
        heads = [i for i in range(first, end) if lines[i].startswith("## ")]
        marks = ([first] if not heads or heads[0] != first else []) + heads
        for k, at in enumerate(marks):
            until = marks[k + 1] if k + 1 < len(marks) else end
            last = until - first
            if until == len(lines) and lines[-1] == "":
                last -= 1  # the record's final line end makes an empty last piece, which is not a line
            if not lines[at].startswith("## "):
                title = "The title and the opening lines" if first == 0 else "The section goes on (it began in the file before)"
            else:
                title = lines[at][3:]
            index.append("- %s (lines %d to %d)" % (title, at - first + 1, last))
        print("%7d characters  %5d lines  %s" % (len(body), end - first, name))
    if total != len(text):
        raise SystemExit("The files hold %d characters, the record %d." % (total, len(text)))

    with io.open(os.path.join(out, "README.md"), "w", encoding="utf-8", newline="") as handle:
        handle.write("\n".join(index) + "\n")

    names = sorted(name for name in os.listdir(out) if name != "SHA256SUMS.txt")
    with io.open(os.path.join(out, "SHA256SUMS.txt"), "w", encoding="utf-8", newline="") as handle:
        for name in names:
            with open(os.path.join(out, name), "rb") as data:
                handle.write("%s  %s\n" % (hashlib.sha256(data.read()).hexdigest(), name))

    print("%d files, %d characters in all; the record has %d" % (len(files), total, len(text)))
    print("commit %s, SHA-256 of the record without its byte order mark: %s" % (full_commit, hashlib.sha256(raw).hexdigest()))


if __name__ == "__main__":
    main()
