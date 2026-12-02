"""Round 113: prove that the frozen archive is the old project record, word for word.

This script shares no code with split-record.py. It reads the archive's index for the
order of the files, joins the files in that order, and compares the result with the old
CLAUDE.md as git stores it at the given commit, byte for byte. The one difference
allowed is the byte order mark that opened the old file.

It also checks the index itself: every section it lists stands in the named file on
the named lines.

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/prove-split.py <commit> <archive folder>
Exit code 0 means proven.
"""
import hashlib
import re
import subprocess
import sys


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    commit, folder = sys.argv[1], sys.argv[2].rstrip("/\\")

    original = subprocess.run(["git", "show", commit + ":CLAUDE.md"], stdout=subprocess.PIPE, check=True).stdout
    mark = b"\xef\xbb\xbf"
    had_mark = original.startswith(mark)
    if had_mark:
        original = original[len(mark):]

    index = open(folder + "/README.md", "rb").read().decode("utf-8")
    order = []
    listed = []  # (file, title, first line, last line)
    current = None
    for line in index.split("\n"):
        if line.startswith("### "):
            current = line[4:].strip()
            order.append(current)
            continue
        entry = re.match(r"^- (.*) \(lines (\d+) to (\d+)\)$", line)
        if entry and current is not None:
            listed.append((current, entry.group(1), int(entry.group(2)), int(entry.group(3))))

    if len(order) != len(set(order)):
        raise SystemExit("NOT PROVEN: the index names a file twice.")

    joined = b""
    contents = {}
    for name in order:
        data = open(folder + "/" + name, "rb").read()
        contents[name] = data
        joined += data

    problems = []
    if joined != original:
        at = next((i for i, (x, y) in enumerate(zip(joined, original)) if x != y), min(len(joined), len(original)))
        problems.append("the files joined differ from the original at byte %d (%d bytes against %d)" % (at, len(joined), len(original)))

    for name, title, first, last in listed:
        file_lines = contents[name].decode("utf-8").split("\n")
        if first < 1 or last > len(file_lines) or first > last:
            problems.append("%s: lines %d to %d do not exist" % (name, first, last))
            continue
        head = file_lines[first - 1]
        if head.startswith("## "):
            if head[3:] != title:
                problems.append("%s line %d: the index says %r" % (name, first, title[:50]))
        elif first != 1:
            problems.append("%s line %d: a listed section does not start with a heading" % (name, first))
        inside = [n for n in range(first, last) if file_lines[n].startswith("## ")]
        if inside:
            problems.append("%s: another section starts inside lines %d to %d" % (name, first, last))

    headings = sum(1 for line in original.decode("utf-8").split("\n") if line.startswith("## "))
    listed_headings = sum(1 for name, title, first, _ in listed if contents[name].decode("utf-8").split("\n")[first - 1].startswith("## "))
    if headings != listed_headings:
        problems.append("the original has %d sections, the index lists %d" % (headings, listed_headings))

    print("commit: %s" % subprocess.run(["git", "rev-parse", commit], stdout=subprocess.PIPE, check=True).stdout.decode().strip())
    print("the original: %d bytes after its byte order mark (%s), SHA-256 %s" % (
        len(original), "it had one" if had_mark else "it had none", hashlib.sha256(original).hexdigest()))
    print("the archive: %d files, %d bytes joined, SHA-256 %s" % (len(order), len(joined), hashlib.sha256(joined).hexdigest()))
    print("sections: %d in the original, %d listed in the index" % (headings, listed_headings))
    if problems:
        for problem in problems:
            print("NOT PROVEN: " + problem)
        raise SystemExit(1)
    print("PROVEN: put back together, the files equal the original, and the index is true.")


if __name__ == "__main__":
    main()
