"""Hold the game's texts that the mod names by id against the game's own language files (round 163).

Usage: python -I tools/dev/game-texts.py <the mod's source folder> <the game's Modules folder> <language>

The mod's source folder is src/BannerlordAccess. The language is a folder's name under a
module's ModuleData/Languages, such as DE. Take one that is not English: the game's English
stands in its code, and its English files do not have every text.

The game gives a text in the player's language by its id. The mod writes some of the game's
words that way (GameText), each with its English beside the id. Where an update takes an id
away, the game gives back that English in every language and says nothing. So this script
does. One line for each text: whether it was found, its id, its English, and then what the
language has for it, or where in the mod it stands. What was not found comes first, and the
script then ends with 1.
"""
import os
import re
import sys

NAMED = re.compile(r'new GameText\(\s*"([^"]+)",\s*"((?:[^"\\]|\\.)*)"')
STRING = re.compile(r'<string\b[^>]*\bid="([^"]+)"[^>]*\btext="([^"]*)"')


def named_by_the_mod(folder):
    """The game's texts in the mod's source: id to (English, file and line)."""
    texts = {}
    for where, _, names in os.walk(folder):
        for name in sorted(names):
            if name.endswith(".cs"):
                path = os.path.join(where, name)
                with open(path, encoding="utf-8", errors="replace") as source:
                    code = source.read()
                for match in NAMED.finditer(code):
                    file = os.path.relpath(path, folder).replace(os.sep, "/")
                    line = code.count("\n", 0, match.start()) + 1
                    texts[match.group(1)] = (match.group(2), "%s:%d" % (file, line))
    return texts


def in_the_language(modules, language):
    """The language's texts over all the game's modules: id to text. None where no module has the language."""
    texts = None
    for module in sorted(os.listdir(modules)):
        folder = os.path.join(modules, module, "ModuleData", "Languages", language)
        for where, _, names in os.walk(folder):
            for name in sorted(names):
                if name.endswith(".xml"):
                    with open(os.path.join(where, name), encoding="utf-8-sig", errors="replace") as strings:
                        texts = texts or {}
                        texts.update(STRING.findall(strings.read()))
    return texts


def main():
    if len(sys.argv) != 4:
        print(__doc__)
        return 2
    sys.stdout.reconfigure(errors="backslashreplace")  # a console's code page has not every language's letters
    source, modules, language = sys.argv[1:]
    named = named_by_the_mod(source)
    known = in_the_language(modules, language)
    if not named or known is None:
        print("Nothing was compared: %s." % ("no text of the game's is named there" if not named else "no language file for " + language))
        return 1
    missing = sorted(i for i in named if i not in known)
    for i in missing:
        print("NOT FOUND\t%s\t%s\t%s" % ((i,) + named[i]))
    for i in sorted(set(named) - set(missing)):
        print("found\t%s\t%s\t%s" % (i, named[i][0], known[i]))
    print("%d texts, %d of them not found in %s." % (len(named), len(missing), language))
    return 1 if missing else 0


if __name__ == "__main__":
    sys.exit(main())
