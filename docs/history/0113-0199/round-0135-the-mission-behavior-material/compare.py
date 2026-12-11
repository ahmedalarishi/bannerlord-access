"""Hold every member of the scene's parts to its old text (round 135).

Usage, from the repository's folder:
  python compare.py <old commit> <old file> <file> [<file> ...]

The old file is read as the old commit has it; the other files as they are now, the old
file's new text among them. Every member of those files is compared with the old member
of the same name. A member whose name the old file does not have is compared with an old
explicit interface member of that name, so a part's "ViewKey" is held to the old
"ISceneKeyActions.ViewKey". Each is "same", or "differs" with the lines that differ, or
"new" where the old file had neither. Last come the old members that no member was held
to: "gone", and the script then ends with 1. A member that differs is read by eye, and
the record says why it differs.
"""
import difflib
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from members import members, read_lines  # noqa: E402


def old_members(commit, path):
    text = subprocess.run(
        ["git", "show", f"{commit}:{path}"], stdout=subprocess.PIPE, check=True).stdout.decode("utf-8")
    lines = text.replace("\r\n", "\n").split("\n")
    found = {}
    for name, start, end in members(lines):
        if name in found:
            raise SystemExit(f"the old file has two members named {name}")
        found[name] = lines[start:end + 1]
    return found


def old_name_for(name, old):
    """The old member a member is held to: the same name, else an interface member of that name."""
    if name in old:
        return name
    interface_members = [key for key in old if "." in key and key.split(".")[-1] == name]
    return interface_members[0] if len(interface_members) == 1 else None


def main():
    if len(sys.argv) < 4:
        raise SystemExit(__doc__)
    commit, old_path, paths = sys.argv[1], sys.argv[2], sys.argv[3:]
    old = old_members(commit, old_path)

    held = set()
    same = differs = new = 0
    for path in paths:
        lines, _ = read_lines(path)
        print(f"== {path}")
        for name, start, end in members(lines):
            body = lines[start:end + 1]
            key = old_name_for(name, old)
            if key is None:
                print(f"new      {name}")
                new += 1
                continue
            held.add(key)
            shown = name if key == name else f"{name} (was {key})"
            if body == old[key]:
                print(f"same     {shown}")
                same += 1
                continue
            print(f"differs  {shown}")
            differs += 1
            for line in difflib.unified_diff(old[key], body, lineterm="", n=0):
                if not line.startswith(("---", "+++", "@@")):
                    print(f"         {line}")

    gone = [name for name in old if name not in held]
    for name in gone:
        print(f"gone     {name}")
    print(f"{same} same, {differs} differ, {new} new, {len(gone)} gone")
    return 1 if gone else 0


sys.exit(main())
