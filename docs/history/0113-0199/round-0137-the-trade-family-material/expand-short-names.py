"""Hold a list class that reads through ScreenRows to its text before (round 137).

Usage, from the repository's folder:
  python expand-short-names.py <old commit> <file>

Each short name of ScreenRows in the file (Is, Number, Read, List, Run, Write) is expanded
back into the call of ReflectionAccess it stands for, with the log as its last argument.
The call's end is found by counting brackets, not by the rule short-names.py rewrote with,
so a fault of that rule shows here. The result is held token by token against the file as
the old commit has it. Every word and sign is a token, also inside a text, and whitespace
is none. Each stretch that differs is printed, to be read by eye: the edits made by hand
belong there, and nothing else. Two changes made on purpose in a copy were both printed.
"""
import difflib
import re
import subprocess
import sys

CALLS = {
    "Is": ["ReflectionAccess", ".", "ReadProperty", "<", "bool", ">"],
    "Number": ["ReflectionAccess", ".", "ReadProperty", "<", "int", ">"],
    "Read": ["ReflectionAccess", ".", "ReadProperty", "<", "object", ">"],
    "List": ["ReflectionAccess", ".", "ReadList"],
    "Run": ["ReflectionAccess", ".", "InvokeParameterlessMethod"],
    "Write": ["ReflectionAccess", ".", "WriteProperty"],
}


def tokens(text):
    return re.findall(r"\w+|[^\s\w]", text)


def expand(toks):
    out = []
    i = 0
    while i < len(toks):
        name = toks[i]
        called = i + 1 < len(toks) and toks[i + 1] == "("
        member = i > 0 and toks[i - 1] in (".", "new")
        if name in CALLS and called and not member:
            depth = 0
            j = i + 1
            while j < len(toks):
                if toks[j] == "(":
                    depth += 1
                elif toks[j] == ")":
                    depth -= 1
                    if depth == 0:
                        break
                j += 1
            if j == len(toks):
                raise SystemExit("A call of %s is not closed." % name)
            out += CALLS[name] + ["("] + expand(toks[i + 2:j]) + [",", "_log", ")"]
            i = j + 1
        else:
            out.append(name)
            i += 1
    return out


def main():
    if len(sys.argv) != 3:
        raise SystemExit(__doc__)
    commit, path = sys.argv[1], sys.argv[2]
    old = subprocess.run(["git", "show", "%s:%s" % (commit, path)], stdout=subprocess.PIPE, check=True).stdout.decode("utf-8")
    with open(path, encoding="utf-8") as f:
        new = f.read()
    a, b = tokens(old), expand(tokens(new))
    matcher = difflib.SequenceMatcher(None, a, b, autojunk=False)
    stretches = 0
    for op, i1, i2, j1, j2 in matcher.get_opcodes():
        if op == "equal":
            continue
        stretches += 1
        print("%s after [...%s]" % (op, " ".join(a[max(0, i1 - 5):i1])))
        if i2 > i1:
            print("   old: " + " ".join(a[i1:i2]))
        if j2 > j1:
            print("   new: " + " ".join(b[j1:j2]))
    print("tokens old %d, new expanded %d; differing stretches: %d" % (len(a), len(b), stretches))
    return 0


if __name__ == "__main__":
    sys.exit(main())
