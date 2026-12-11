"""Replace one method of a C# file, with the doc comment above it, by new text (round 137).

Usage, from the repository's folder:
  python cut-method.py <file> <signature substring> <replacement file>

Round 137 cut the trade's and the barter's list builders out of the trade family's file
with it: each method gave way to its entry of three lines, once its parts had been
written into a class of their own. compare-lines.py then held the class to the old method.

The method is found by the substring of its signature line, which must stand once. Its
doc comment is the run of "///" lines right above it. The method ends where its braces
close. The file keeps LF line ends and no byte-order mark. Prints the lines it replaced.
"""
import sys


def main():
    if len(sys.argv) != 4:
        raise SystemExit(__doc__)
    path, signature, replacement_path = sys.argv[1], sys.argv[2], sys.argv[3]
    with open(path, encoding="utf-8") as f:
        text = f.read()
    if "\r" in text:
        print("the file has CR characters; refusing")
        return 1
    lines = text.split("\n")
    starts = [i for i, line in enumerate(lines) if signature in line]
    if len(starts) != 1:
        print("the signature is found %d times; refusing" % len(starts))
        return 1
    sig = starts[0]
    first = sig
    while first > 0 and lines[first - 1].strip().startswith("///"):
        first -= 1
    depth = 0
    seen = False
    last = None
    for i in range(sig, len(lines)):
        for c in lines[i]:
            if c == "{":
                depth += 1
                seen = True
            elif c == "}":
                depth -= 1
        if seen and depth == 0:
            last = i
            break
    if last is None:
        print("the method's end was not found; refusing")
        return 1
    with open(replacement_path, encoding="utf-8") as f:
        replacement = f.read().rstrip("\n").split("\n")
    new_lines = lines[:first] + replacement + lines[last + 1:]
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(new_lines))
    print("replaced lines %d to %d (%d lines) with %d" % (first + 1, last + 1, last - first + 1, len(replacement)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
