"""Hold a method that was lifted out of a larger one to the lines it came from (round 135).

Usage, from the repository's folder:
  python lifted.py <old commit> <old file> <new file> <new method>=<old method> [...]

compare.py holds a moved member to its old text. A block cut out of a larger method into a
method of its own is "new" to it. This script takes the new method's body, the lines
between its braces, and looks for them in the old method, in one run and in their order,
at any one indentation. Each pair prints "found" or "not found"; the script ends with 1
when any is not found.
"""
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from members import members, read_lines  # noqa: E402


def member_lines(lines, name):
    found = [lines[start:end + 1] for (member, start, end) in members(lines) if member == name]
    if len(found) != 1:
        raise SystemExit(f"{name}: found {len(found)} times, not once")
    return found[0]


def body(lines):
    """The lines between a method's opening and closing brace at the members' indentation."""
    opening = lines.index("        {")
    return lines[opening + 1:-1]


def found_in(block, old):
    """Whether the block's lines stand in the old lines, in one run, at one indentation."""
    for shift in range(-12, 13, 4):
        moved = []
        for line in block:
            if not line.strip():
                moved.append("")
            elif shift >= 0:
                moved.append(" " * shift + line)
            elif line.startswith(" " * -shift):
                moved.append(line[-shift:])
            else:
                break
        else:
            for start in range(len(old) - len(moved) + 1):
                if old[start:start + len(moved)] == moved:
                    return True
    return False


def main():
    if len(sys.argv) < 5:
        raise SystemExit(__doc__)
    commit, old_path, new_path, pairs = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:]
    text = subprocess.run(
        ["git", "show", f"{commit}:{old_path}"], stdout=subprocess.PIPE, check=True).stdout.decode("utf-8")
    old_lines = text.replace("\r\n", "\n").split("\n")
    new_lines, _ = read_lines(new_path)
    missing = 0
    for pair in pairs:
        new_name, old_name = pair.split("=")
        block = body(member_lines(new_lines, new_name))
        old = member_lines(old_lines, old_name)
        if found_in(block, old):
            print(f"found      {new_name}: its {len(block)} lines stand in the old {old_name}")
        else:
            print(f"not found  {new_name}: its lines do not stand in the old {old_name}")
            missing += 1
    return 1 if missing else 0


sys.exit(main())
