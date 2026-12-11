"""Show every difference between two C# texts, token by token (round 137).

Usage, from the repository's folder:
  python token-diff.py <old file> <new file> [--short-names]

With --short-names, the old text first gets the rewrite of short-names.py, so that only
what that rewrite does not explain is left. Because it uses the same rule, a fault of the
rule hides here: expand-short-names.py checks the other way round. Whitespace is no token,
so a call that moved onto one line is no difference; a text in quotes is one token. A text
with another text inside its holes is cut at the inner quotes, alike on both sides. Prints
each differing stretch with the tokens before it. A word changed on purpose in a copy was
printed.
"""
import difflib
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


def tokens(text):
    return re.findall(r'"(?:[^"\\]|\\.)*"|\w+|[^\s\w]', text)


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    with open(sys.argv[1], encoding="utf-8") as f:
        old = f.read()
    with open(sys.argv[2], encoding="utf-8") as f:
        new = f.read()
    if "--short-names" in sys.argv:
        for call, short in NAMES:
            old = re.sub(call + r"\(\s*(.*?),\s*_log\)", short + r"(\1)", old, flags=re.S)
    a, b = tokens(old), tokens(new)
    matcher = difflib.SequenceMatcher(None, a, b, autojunk=False)
    stretches = 0
    for op, i1, i2, j1, j2 in matcher.get_opcodes():
        if op == "equal":
            continue
        stretches += 1
        print("%s after [...%s]" % (op, " ".join(a[max(0, i1 - 4):i1])))
        if i2 > i1:
            print("   old: " + " ".join(a[i1:i2]))
        if j2 > j1:
            print("   new: " + " ".join(b[j1:j2]))
    print("tokens old %d, new %d; differing stretches: %d" % (len(a), len(b), stretches))
    return 0


if __name__ == "__main__":
    sys.exit(main())
