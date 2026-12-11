"""Move members of a C# class, whole, into another file (round 135).

Usage, from the repository's folder:
  python cut.py <source.cs> <target.cs> <member> [<member> ...]

Each member is named as members.py names it: "ApplyLook", "_beacon", or with its interface,
"ISceneKeyActions.ViewKey". It is taken with the comments right above it and removed from
the source with one blank line beside it. The members are written into the target where a
line holds only "//@MEMBERS@", in the order given, a blank line between them. The target
is made by hand first, with that line in it. compare.py then holds every moved member to
its old text.
"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from members import members, read_lines, write_lines  # noqa: E402


def main():
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    source_path, target_path, names = sys.argv[1], sys.argv[2], sys.argv[3:]
    source, newline = read_lines(source_path)
    target, target_newline = read_lines(target_path)
    if newline != target_newline:
        raise SystemExit("the two files have different line ends")

    blocks = []
    for name in names:
        found = [(start, end) for (member, start, end) in members(source) if member == name]
        if len(found) != 1:
            raise SystemExit(f"{name}: found {len(found)} times in {source_path}, not once")
        start, end = found[0]
        blocks.append(source[start:end + 1])
        if end + 1 < len(source) and source[end + 1].strip() == "":
            del source[start:end + 2]
        elif start > 0 and source[start - 1].strip() == "":
            del source[start - 1:end + 1]
        else:
            del source[start:end + 1]

    markers = [number for number, line in enumerate(target) if line.strip() == "//@MEMBERS@"]
    if len(markers) != 1:
        raise SystemExit(f"the target has {len(markers)} marker lines, not one")
    joined = []
    for index, block in enumerate(blocks):
        if index > 0:
            joined.append("")
        joined.extend(block)
    target[markers[0]:markers[0] + 1] = joined

    write_lines(source_path, source, newline)
    write_lines(target_path, target, newline)
    print(f"moved {len(blocks)} members, {sum(len(block) for block in blocks)} lines")


main()
