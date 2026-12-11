"""Rewrite the reads of a list class into the short names of ScreenRows (round 137).

Usage, from the repository's folder:
  python short-names.py <file> [<file> ...]

Each call of ReflectionAccess that hands the log along as its last argument becomes the
short name that Narration/ScreenRows.cs gives it: ReadProperty<bool> Is, ReadProperty<int>
Number, ReadProperty<object> Read, ReadList List, InvokeParameterlessMethod Run,
WriteProperty Write. Nothing else is touched; what is left is done by hand. Prints how
many of each it rewrote. token-diff.py, and expand-short-names.py by another way, then
hold the result to the commit before.
"""
import re
import sys

NAMES = [
    (r"ReflectionAccess\.ReadProperty<bool>", "Is"),
    (r"ReflectionAccess\.ReadProperty<int>", "Number"),
    (r"ReflectionAccess\.ReadProperty<object>", "Read"),
    (r"ReflectionAccess\.ReadList", "List"),
    (r"ReflectionAccess\.InvokeParameterlessMethod", "Run"),
    (r"ReflectionAccess\.WriteProperty", "Write"),
]


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    for path in sys.argv[1:]:
        with open(path, encoding="utf-8") as f:
            text = f.read()
        counts = []
        for call, short in NAMES:
            text, n = re.subn(call + r"\(\s*(.*?),\s*_log\)", short + r"(\1)", text, flags=re.S)
            counts.append("%s %d" % (short, n))
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
        print(path + ": " + ", ".join(counts))
    return 0


if __name__ == "__main__":
    sys.exit(main())
