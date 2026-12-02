"""Which lines the tests ran, by folder and by file, from a Cobertura coverage file.

The coverage collector ships with the test SDK, so nothing has to be installed:
  dotnet test --collect:"Code Coverage;Format=Cobertura" --results-directory <folder>
writes a file ending in .cobertura.xml below <folder>.

Usage:
  python tools/dev/coverage-summary.py <file.cobertura.xml>

Coverage is a map of where tests have never been, not a target: a percentage to reach
invites tests that run lines and assert nothing.

A source file that two programs share (it is linked into both) is listed once for each
program in the coverage file. The mod's own figures count only the mod's library.
"""
import collections
import sys
import xml.etree.ElementTree as ET

MOD = "src/BannerlordAccess/"
GAME_FACING = ("Hooks/", "Abstractions/Adapters/")
GAME_FACING_FILES = ("SubModule.cs", "Input/GameInputSource.cs")


def short(path):
    """The path from the repository's root, whatever folder the build ran in."""
    path = path.replace("\\", "/")
    for marker in ("/src/", "/tests/", "/tools/"):
        at = path.rfind(marker)
        if at >= 0:
            return path[at + 1:]
    return path


def is_pure(path):
    rest = path[len(MOD):]
    return not rest.startswith(GAME_FACING) and rest not in GAME_FACING_FILES


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    root = ET.parse(sys.argv[1]).getroot()
    files = collections.defaultdict(dict)  # (assembly, file) -> {line number: hits}
    for package in root.iter("package"):
        name = package.get("name")
        for cls in package.iter("class"):
            path = cls.get("filename") or ""
            for line in cls.iter("line"):
                number = int(line.get("number"))
                hits = int(line.get("hits"))
                key = (name, path)
                files[key][number] = max(files[key].get(number, 0), hits)

    by_package = collections.defaultdict(lambda: [0, 0])
    rows = []
    for (package, path), lines in files.items():
        covered = sum(1 for h in lines.values() if h > 0)
        by_package[package][0] += covered
        by_package[package][1] += len(lines)
        rows.append((package, short(path), covered, len(lines)))

    print("=== by assembly (lines the tests ran / lines with code)")
    for package, (covered, total) in sorted(by_package.items()):
        print("%-40s %6d / %6d  %5.1f%%" % (package, covered, total, 100.0 * covered / max(total, 1)))

    mod = [r for r in rows if r[0] == "BannerlordAccess" and r[1].startswith(MOD)]
    by_folder = collections.defaultdict(lambda: [0, 0, 0])
    for _, path, covered, total in mod:
        parts = path[len(MOD):].split("/")
        folder = parts[0] if len(parts) > 1 else "(root)"
        if folder in ("Abstractions", "Hooks") and len(parts) > 2:
            folder = folder + "/" + parts[1]
        by_folder[folder][0] += covered
        by_folder[folder][1] += total
        by_folder[folder][2] += 1

    print()
    print("=== the mod's library by folder")
    for folder, (covered, total, count) in sorted(by_folder.items()):
        print("%-28s %3d files %6d / %6d  %5.1f%%" % (folder, count, covered, total, 100.0 * covered / max(total, 1)))

    pure = [r for r in mod if is_pure(r[1])]
    covered = sum(r[2] for r in pure)
    total = sum(r[3] for r in pure)
    print()
    print("=== outside the game-facing code: %d files, %d / %d lines, %.1f%%" % (
        len(pure), covered, total, 100.0 * covered / max(total, 1)))
    print("the files there with the most lines the tests never ran:")
    for _, path, c, t in sorted(pure, key=lambda r: -(r[3] - r[2]))[:25]:
        print("%5d not run of %5d  %5.1f%% run  %s" % (t - c, t, 100.0 * c / max(t, 1), path[len(MOD):]))

    print()
    print("=== files outside the game-facing code that the tests never touch at all")
    for _, path, c, t in sorted(pure, key=lambda r: r[1]):
        if c == 0 and t > 0:
            print("%5d lines  %s" % (t, path[len(MOD):]))

    print()
    print("=== the game-facing files (expected low): lines run / lines")
    for _, path, c, t in sorted((r for r in mod if not is_pure(r[1])), key=lambda r: -r[3])[:14]:
        print("%5d / %5d  %5.1f%%  %s" % (c, t, 100.0 * c / max(t, 1), path[len(MOD):]))


if __name__ == "__main__":
    main()
