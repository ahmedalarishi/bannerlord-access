"""List every read of a game key or a hot key in the game's decompiled code (round 153).

Usage: python -I tools/dev/game-key-reads.py <decompiled folder> <list file>

The decompiled folder is the game's libraries as ilspycmd writes them, in the session's
scratch folder (the skill game-research). The list goes to a file of its own, beside it:
it holds lines of the game's code, which never go into the repository.

One line for each read: its kind, the key's number or name, the method, the file and
line, and the line itself. The kinds are gamekey, a key a player can move in the game's
options, read by its number; hotkey, a key a screen reads by its name; axis, a stick or
keys read as one; and hint-gamekey or hint-hotkey, where a key's binding is looked up.
The input system's own library is left out: it defines the reads and makes none.

Each reader is then followed to the layer it reads on, with the categories that layer
registers. That gives the table of what the game reads in each place,
src/BannerlordAccess/Services/GameKeyReads.cs. Comparing this list for two versions of
the game shows what an update changed there.
"""
import os
import re
import sys

GAME_KEY = re.compile(r"\b(IsGameKeyPressed|IsGameKeyDown|IsGameKeyReleased|IsGameKeyDownImmediate|GetGameKeyState)\(\s*(\d+)\s*\)")
HOT_KEY = re.compile(
    r"\b(IsHotKeyPressed|IsHotKeyDown|IsHotKeyReleased|IsHotKeyDoublePressed|IsHotKeyReleasedInAnyLayer"
    r"|IsHotKeyPressedInAnyLayer|IsHotKeyDownInAnyLayer|IsGameKeyReleasedInAnyLayer|IsGameKeyPressedInAnyLayer)"
    r"\(\s*\"([A-Za-z0-9_]+)\"\s*\)")
AXIS = re.compile(r"\bGetGameKeyAxis\(\s*\"([A-Za-z0-9_]+)\"\s*\)")
GET_GAME_KEY = re.compile(r"GetCategory\(\"([A-Za-z]+)\"\)\.GetGameKey\((\d+)\)")
GET_HOT_KEY = re.compile(r"GetCategory\(\"([A-Za-z]+)\"\)\.GetHotKey\(\"([A-Za-z0-9_]+)\"\)")

LEFT_OUT = ("InputSystem",)


def reads_in(root):
    """Every read under the folder, as (kind, key, method, file, line number, text)."""
    rows = []
    for folder, _, names in os.walk(root):
        if os.path.relpath(folder, root).split(os.sep)[0] in LEFT_OUT:
            continue
        for name in names:
            if not name.endswith(".cs"):
                continue
            path = os.path.join(folder, name)
            file = os.path.relpath(path, root)
            with open(path, encoding="utf-8", errors="replace") as source:
                for number, line in enumerate(source, 1):
                    text = line.strip()
                    for match in GAME_KEY.finditer(line):
                        rows.append(("gamekey", match.group(2), match.group(1), file, number, text))
                    for match in HOT_KEY.finditer(line):
                        rows.append(("hotkey", match.group(2), match.group(1), file, number, text))
                    for match in AXIS.finditer(line):
                        rows.append(("axis", match.group(1), "GetGameKeyAxis", file, number, text))
                    for match in GET_GAME_KEY.finditer(line):
                        rows.append(("hint-gamekey", match.group(1) + ":" + match.group(2), "GetGameKey", file, number, text))
                    for match in GET_HOT_KEY.finditer(line):
                        rows.append(("hint-hotkey", match.group(1) + ":" + match.group(2), "GetHotKey", file, number, text))
    rows.sort(key=lambda row: (row[0], row[1].zfill(4) if row[1].isdigit() else row[1], row[3], row[4]))
    return rows


def main(arguments):
    if len(arguments) != 2:
        print(__doc__)
        return 2
    root, list_file = arguments
    if not os.path.isdir(root):
        print("Usage: the decompiled folder is not a folder: " + root)
        return 2
    rows = reads_in(root)
    with open(list_file, "w", encoding="utf-8", newline="\n") as out:
        for kind, key, method, file, number, text in rows:
            out.write(f"{kind}\t{key}\t{method}\t{file}:{number}\t{text[:220]}\n")
    print(f"{len(rows)} reads written to {list_file}.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
