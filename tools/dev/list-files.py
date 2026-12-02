"""Lists the source files of a folder, each with what it says it is.

Every source file says what it is in the comment above the type it is named after. This
prints the opening of that comment for each file, so a list of a folder never has to be
kept by hand, and cannot go wrong.

Usage, from the repository's folder:
  python tools/dev/list-files.py <folder> [--deep]

<folder> is a folder of C# files, such as src/BannerlordAccess/Audio. With --deep the
folders below it are listed too.
"""
import io
import os
import re
import sys

TYPE = re.compile(
    r"^[ \t]*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|unsafe|ref)[ \t]+)*"
    r"(?:class|interface|enum|struct|record)[ \t]+(\w+)", re.MULTILINE)


def says(path):
    """The first sentence of the comment above the type the file is named after, or above its first type."""
    text = io.open(path, encoding="utf-8", errors="replace").read().replace("\r\n", "\n")
    types = list(TYPE.finditer(text))
    if not types:
        return "(declares no type)"
    own = os.path.basename(path).split(".")[0]
    chosen = next((match for match in types if match.group(1) == own), types[0])
    above = text[:chosen.start()].rstrip("\n").split("\n")
    line = len(above) - 1
    while line >= 0 and above[line].lstrip().startswith("["):
        line -= 1
    comment = []
    while line >= 0 and above[line].lstrip().startswith("///"):
        comment.insert(0, above[line].lstrip()[3:].strip())
        line -= 1
    words = re.sub(r"<[^>]+>", " ", " ".join(comment))
    words = re.sub(r"\s+", " ", words).strip()
    if not words:
        return "(says nothing)"
    if len(words) <= 200:
        return words
    # Whole sentences, as many as fit into two hundred characters.
    cut = words.rfind(". ", 40, 200)
    return words[:cut + 1] if cut > 0 else words[:197] + "..."


def main():
    arguments = [arg for arg in sys.argv[1:] if not arg.startswith("--")]
    if len(arguments) != 1 or not os.path.isdir(arguments[0]):
        raise SystemExit(__doc__)
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", newline="\n")
    deep = "--deep" in sys.argv
    for folder, folders, names in os.walk(arguments[0]):
        folders[:] = sorted(name for name in folders if name not in ("bin", "obj")) if deep else []
        for name in sorted(names):
            if name.endswith(".cs"):
                shown = os.path.relpath(os.path.join(folder, name), arguments[0]).replace("\\", "/")
                print("%s: %s" % (shown, says(os.path.join(folder, name))))


if __name__ == "__main__":
    main()
