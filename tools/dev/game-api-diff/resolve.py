"""Resolve dotted member paths against an API dump (members on the type, its bases,
or any subtype count, like the contract test). Usage:
  python -I resolve.py <dumpDir> <checksFile>
checks file lines: <full type name> <dotted.path> [<dotted.path> ...]
or, for what a list holds: @<full type name>::<list property> <dotted.path> [<dotted.path> ...]
A line that begins with # is a note. What is missing has !! in front of it, and the script
then ends with 1.
"""
import collections
import os
import re
import sys

if len(sys.argv) < 3:
    raise SystemExit(__doc__)
dump_dir, checks_file = sys.argv[1:3]
bases = {}
members = collections.defaultdict(dict)  # type -> name -> member type (or "" for methods)
for file in os.listdir(dump_dir):
    with open(os.path.join(dump_dir, file), encoding="utf-8") as handle:
        for line in handle:
            line = line.rstrip("\n")
            if line.startswith("T "):
                rest = line[2:]
                name = rest.split(" [", 1)[0]
                base = rest.split("] : ", 1)[1] if "] : " in rest else ""
                bases[name] = base.strip()
            elif line[:2] in ("P ", "F ", "M "):
                kind = line[0]
                rest = line[2:]
                type_name, member = rest.split("::", 1)
                if kind == "M":
                    mname = member.split("(", 1)[0]
                    members[type_name].setdefault(mname, "()")
                else:
                    mname, mtype = member.split(" : ", 1)
                    mtype = re.sub(r" (static|public|private|protected|internal).*$", "", mtype)
                    mtype = mtype.split(" {", 1)[0].split(" = ", 1)[0].strip()
                    members[type_name][mname] = mtype

children = collections.defaultdict(list)
for t, b in bases.items():
    children[b].append(t)


def family(type_name):
    seen = []
    t = type_name
    while t and t in bases and t not in seen:
        seen.append(t)
        t = bases[t]
    stack = [type_name]
    while stack:
        current = stack.pop()
        for child in children.get(current, []):
            if child not in seen:
                seen.append(child)
                stack.append(child)
    return seen


def element_type(type_name):
    m = re.search(r"`1\[\[([^,\]]+)", type_name)
    return m.group(1) if m else None


def resolve(type_name, path):
    current = [type_name]
    for segment in path.split("."):
        found = []
        for t in current:
            for f in family(t):
                if segment in members.get(f, {}):
                    found.append((f, members[f][segment]))
        if not found:
            return f"MISSING '{segment}' on {current}"
        next_types = []
        for owner, mtype in found:
            if mtype and mtype != "()":
                next_types.append(mtype)
        current = next_types or current
    return "ok -> " + ", ".join(sorted(set(current)))[:140]


missing = False
with open(checks_file, encoding="utf-8") as handle:
    for raw in handle:
        raw = raw.strip()
        if not raw or raw.startswith("#"):
            continue
        parts = raw.split()
        type_name, paths = parts[0], parts[1:]
        if type_name.startswith("@"):
            # @list Type.ListProperty -> check paths on the list's element type
            owner, prop = type_name[1:].rsplit("::", 1)
            t = None
            for f in family(owner):
                if prop in members.get(f, {}):
                    t = element_type(members[f][prop])
                    break
            if t is None:
                print(f"!! {type_name}: list element type unknown")
                missing = True
                continue
            type_name = t
        if type_name not in bases:
            print(f"!! {type_name}: TYPE MISSING")
            missing = True
            continue
        for path in paths:
            result = resolve(type_name, path)
            ok = result.startswith("ok")
            missing = missing or not ok
            print(f"{'  ' if ok else '!!'} {type_name.split('.')[-1]}.{path}: {result}")
raise SystemExit(1 if missing else 0)
