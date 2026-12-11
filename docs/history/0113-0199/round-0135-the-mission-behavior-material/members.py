"""The members of a C# class, as the scene's behavior writes them: shared by cut.py and compare.py.

A member stands at the members' indentation, 8 spaces. It is taken with the comments and
attributes right above it. It ends at its closing brace at the same indentation, or at the
line that ends it with ";", or on its own first line when that is a whole member such as
"{ get; }". Round 135 made this for the cut of Hooks/AccessMissionBehavior.cs.
"""
import re

INDENT = "        "


def read_lines(path):
    """The lines of a file that is UTF-8 without a byte-order mark, and its line end."""
    with open(path, "rb") as handle:
        data = handle.read()
    if data.startswith(b"\xef\xbb\xbf"):
        raise SystemExit(f"{path} has a byte-order mark; these scripts keep files without one")
    text = data.decode("utf-8")
    newline = "\r\n" if "\r\n" in text else "\n"
    return text.split(newline), newline


def write_lines(path, lines, newline):
    with open(path, "wb") as handle:
        handle.write(newline.join(lines).encode("utf-8"))


def is_member_start(line):
    if not line.startswith(INDENT) or line.startswith(INDENT + " "):
        return False
    stripped = line.strip()
    return stripped not in ("{", "}") and not stripped.startswith("//") and not stripped.startswith("[")


def extent(lines, first):
    """Where the member whose first code line is <first> begins and ends, both counted."""
    start = first
    while start > 0:
        above = lines[start - 1].strip()
        if above.startswith("//") or above.startswith("["):
            start -= 1
        else:
            break
    stripped = lines[first].strip()
    if stripped.endswith(";") or (stripped.endswith("}") and "{" in stripped):
        return start, first
    line = first + 1
    while line < len(lines):
        if lines[line] == INDENT + "{":
            end = line + 1
            while end < len(lines) and lines[end] != INDENT + "}":
                end += 1
            if end == len(lines):
                raise SystemExit(f"line {first + 1}: no closing brace at the members' indentation")
            return start, end
        if lines[line].rstrip().endswith(";"):
            return start, line
        line += 1
    raise SystemExit(f"line {first + 1}: the member does not end")


NAME = re.compile(r"([A-Za-z_][A-Za-z0-9_]*(?:\.[A-Za-z_][A-Za-z0-9_]*)?)\s*(?:\(|=>|=|;|\{)")


def name_of(line):
    """A member's name from its first code line: an explicit interface member keeps its interface."""
    code = line.strip()
    match = NAME.search(code)
    if match is None:
        raise SystemExit(f"no member name in: {code}")
    return match.group(1)


def members(lines):
    """Every member of the file's one class, as (name, first line, last line), in their order."""
    found = []
    line = 0
    while line < len(lines):
        if is_member_start(lines[line]) and not lines[line].lstrip().startswith(("public sealed class", "internal sealed class", "internal static class", "public class", "namespace")):
            start, end = extent(lines, line)
            found.append((name_of(lines[line]), start, end))
            line = end + 1
        else:
            line += 1
    return found
