"""List every screen that the game's decompiled code loads, the ones the mod does not know first (round 159).

Usage: python -I tools/dev/unknown-screens.py <decompiled folder> <the mod's source folder> <list file>

The decompiled folder is the game's libraries as ilspycmd writes them, in the session's
scratch folder (the skill game-research). The mod's source folder is src/BannerlordAccess.

The game shows a screen, a panel or a mark on the screen by loading a movie with a view
model. One line for each: what the mod knows of it, the movie, the view model, and the
file and line. Where the game declares a view model that others derive from, each of those
has a line. What the mod knows is one of three:

- unknown: neither the view model nor one it derives from is named in the mod's source.
  Or this script could not tell which one it is: a question mark stands in its place then.
  These are the ones to go through.
- named: a hook or an adapter names it in code. Whether it is spoken is not said by that.
- screen: it stands in the mod's source as a text with its namespace, as a registered
  screen does.

An unknown one is not yet a fault: some show nothing a player needs, such as the crosshair,
and some are read by another way, such as a tooltip. Read its view model and its prefab.
"""
import os
import re
import sys

LOAD = re.compile(r"\bLoadMovie\(([^;{]+?)\);", re.S)
MOVIE = re.compile(r'\s*"(\w+)"\s*,')
CAST = re.compile(r"\(\w+\)")
CLASS = re.compile(r"\b(abstract\s+)?(?:partial\s+)?class\s+(\w+)(?:<[^>{]*>)?\s*:\s*([\w.]+)")
ORDER = ("unknown", "named", "screen")

# The two classes behind every load: they hand on what they are given.
LEFT_OUT = ("GauntletLayer.cs", "GauntletMovie.cs")


def sources(folder):
    """Every C# file under the folder, as (path from the folder, text)."""
    for where, _, names in os.walk(folder):
        for name in sorted(names):
            if name.endswith(".cs"):
                path = os.path.join(where, name)
                with open(path, encoding="utf-8", errors="replace") as source:
                    yield os.path.relpath(path, folder), source.read()


def view_model_of(argument, text):
    """The type of what is handed to the movie: as its field or its variable is declared in the same file."""
    name = re.match(r"(?:this\.)?(\w+)\s*$", CAST.sub("", argument).strip())
    declared = name and re.search(r"\b(?!return\b)([\w.]+)\s+%s\s*(?:;|=(?!=)|\{)" % re.escape(name.group(1)), text)
    return declared.group(1).split(".")[-1] if declared else "?"


class Game:
    """The loads of the decompiled code, and what derives from what in it."""

    def __init__(self, folder):
        self.loads = []
        self.bases = {}
        self.abstract = set()
        for file, text in sources(folder):
            for kind, name, base in CLASS.findall(text):
                self.bases[name] = base.split(".")[-1]
                if kind:
                    self.abstract.add(name)
            if os.path.basename(file) in LEFT_OUT:
                continue
            for load in LOAD.finditer(text):
                arguments = load.group(1)
                name = MOVIE.match(arguments)
                first, _, rest = arguments.partition(",")
                movie = name.group(1) if name else " ".join(first.split())
                line = text.count("\n", 0, load.start()) + 1
                self.loads.append((movie, view_model_of(rest, text), f"{file}:{line}"))

    def line_of(self, name):
        """The type and every one it derives from."""
        line = [name]
        while self.bases.get(line[-1]) not in (None, "ViewModel", *line):
            line.append(self.bases[line[-1]])
        return line

    def kinds_of(self, name):
        """What an object declared as this type can be: itself, unless it is abstract, and each one that derives from it."""
        kinds = [other for other in self.bases if other != name and name in self.line_of(other)]
        return sorted(kind for kind in kinds + [name] if kind not in self.abstract) or [name]


def what_the_mod_knows(folder):
    """The names in its code, and the last names of the types that its texts name in full."""
    named, screens = set(), set()
    for _, text in sources(folder):
        code = re.sub(r"//[^\n]*", "", text)
        screens.update(re.findall(r'"(?:\w+\.)+(\w+)"', code))
        named.update(re.findall(r"\w+", re.sub(r'"[^"\n]*"', "", code)))
    return named, screens


def main(arguments):
    if len(arguments) != 3:
        print(__doc__)
        return 2
    game, mod, list_file = arguments
    for folder in (game, mod):
        if not os.path.isdir(folder):
            print("Usage: this is not a folder: " + folder)
            return 2
    named, screens = what_the_mod_knows(mod)
    code = Game(game)
    rows = []
    for movie, declared, where in code.loads:
        for view_model in code.kinds_of(declared):
            line = set(code.line_of(view_model))
            known = "screen" if line & screens else "named" if line & named else "unknown"
            rows.append((known, movie, view_model, where))
    rows.sort(key=lambda row: (ORDER.index(row[0]), row[1:]))
    with open(list_file, "w", encoding="utf-8", newline="\n") as out:
        for row in rows:
            out.write("\t".join(row) + "\n")
    print(f"{len(rows)} screens and marks, {sum(row[0] == 'unknown' for row in rows)} of them unknown, written to {list_file}.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
