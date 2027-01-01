"""Diff two API dumps and cross-reference the removed/changed names with every
identifier-like string literal in the mod's source. Usage:
  python -I analyze.py <oldDumpDir> <newDumpDir> <srcDir> <outDir>
"""
import collections
import os
import re
import sys

if len(sys.argv) < 5:
    raise SystemExit(__doc__)
old_dir, new_dir, src_dir, out_dir = sys.argv[1:5]
os.makedirs(out_dir, exist_ok=True)

LINE = re.compile(r"^(?P<kind>[TFPMCE!]) (?P<rest>.*)$")


def load(directory):
    """assembly -> {type -> {"T": line, members: {name: set(lines)}}}"""
    result = {}
    for file in os.listdir(directory):
        if not file.endswith(".txt"):
            continue
        assembly = file[:-4]
        types = collections.defaultdict(lambda: {"T": None, "members": collections.defaultdict(set)})
        with open(os.path.join(directory, file), encoding="utf-8") as handle:
            for raw in handle:
                line = raw.rstrip("\n")
                match = LINE.match(line)
                if not match:
                    continue
                kind, rest = match.group("kind"), match.group("rest")
                if kind == "T":
                    type_name = rest.split(" [", 1)[0]
                    types[type_name]["T"] = line
                elif kind == "!":
                    continue
                else:
                    type_name, member = rest.split("::", 1)
                    name = re.split(r"[(` :]", member, 1)[0]
                    types[type_name]["members"][name].add(line)
        result[assembly] = types
    return result


old = load(old_dir)
new = load(new_dir)

# Every type in the new version, by full name and by simple name (for moved types).
new_types_by_full = {}
new_types_by_simple = collections.defaultdict(list)
for assembly, types in new.items():
    for type_name in types:
        new_types_by_full[type_name] = assembly
        new_types_by_simple[re.split(r"[.+]", type_name)[-1]].append(type_name)

# Our literals: identifier segments and full strings, with file:line occurrences. A line is cut
# at its quotes, and every piece between two of them is looked at. So no text hides another,
# whatever stands before it ($ or @) or around it. The code between two texts is among the pieces.
# It is known by a sign at one of its ends with which no path of ours begins or ends. A dot, a
# question mark and an equals sign are none of those: a text that is put together can be cut there.
quote_re = re.compile(r'(?<!\\)"')
code_re = re.compile(r"[,+)\];:&|<>!]|.*[,+(\[;:&|<>!$@]$")
segments = collections.defaultdict(set)
fulls = collections.defaultdict(set)
for root, dirs, files in os.walk(src_dir):
    dirs[:] = [d for d in dirs if d not in ("obj", "bin")]
    for file in files:
        if not file.endswith(".cs"):
            continue
        path = os.path.join(root, file)
        rel = os.path.relpath(path, src_dir)
        with open(path, encoding="utf-8-sig") as handle:
            for number, text in enumerate(handle, 1):
                if text.lstrip().startswith("//"):
                    continue
                for value in quote_re.split(text)[1:-1]:
                    if not value or " " in value or code_re.match(value):
                        continue
                    fulls[value].add(f"{rel}:{number}")
                    # A path may have a condition in front of a "?" and a label in front of a "=".
                    for segment in re.split(r"[.?=]", value):
                        if re.fullmatch(r"[_A-Za-z][_A-Za-z0-9]*", segment):
                            segments[segment].add(f"{rel}:{number}")

report = []
w = report.append


def places(found, most):
    """The first places in our source that name something, and how many more there are."""
    rest = len(found) - most
    return sorted(found)[:most] + ([f"{rest} more"] if rest > 0 else [])


# 1. Assemblies.
w("== ASSEMBLIES removed: " + ", ".join(sorted(set(old) - set(new))))
w("== ASSEMBLIES added: " + ", ".join(sorted(set(new) - set(old))))

# 2. Types removed (and where a same-named type lives now).
removed_types = []
for assembly, types in old.items():
    for type_name in types:
        if type_name not in new_types_by_full:
            removed_types.append((assembly, type_name))
w(f"== TYPES removed or moved: {len(removed_types)}")
moved = []
for assembly, type_name in sorted(removed_types):
    simple = re.split(r"[.+]", type_name)[-1]
    elsewhere = [t for t in new_types_by_simple.get(simple, [])]
    if elsewhere:
        moved.append(f"   {assembly}: {type_name} -> now {', '.join(elsewhere[:3])}")
w(f"   of which a same-named type exists elsewhere: {len(moved)}")

# 3. Types we name in strings that no longer exist under that full name.
w("== OUR TYPE-NAME STRINGS that resolve to a removed/moved type")
for assembly, type_name in sorted(removed_types):
    simple = re.split(r"[.+]", type_name)[-1]
    hits = fulls.get(type_name, set()) | (segments.get(simple, set()) if len(simple) > 3 else set())
    if hits:
        now = new_types_by_simple.get(simple, [])
        w(f"   {type_name} ({assembly}) now: {now[:3] or 'GONE'}")
        for hit in places(hits, 6):
            w(f"      used at {hit}")

# 4. Members removed or changed on types present in both versions, whose name we use.
removed_hits = []
changed_hits = []
for assembly, types in old.items():
    for type_name, data in types.items():
        new_assembly = new_types_by_full.get(type_name)
        if new_assembly is None:
            continue
        new_members = new[new_assembly][type_name]["members"]
        for name, lines in data["members"].items():
            if name.startswith((".ctor", "get_", "set_", "add_", "remove_")):
                continue
            if name not in segments:
                continue
            if name not in new_members:
                removed_hits.append((type_name, name, sorted(lines)))
            elif lines != new_members[name]:
                changed_hits.append((type_name, name, sorted(lines - new_members[name]), sorted(new_members[name] - lines)))

w(f"== MEMBERS REMOVED whose name appears in our strings: {len(removed_hits)}")
for type_name, name, lines in sorted(removed_hits):
    w(f"   {type_name}::{name}")
    for line in lines[:2]:
        w(f"      was: {line}")
    for hit in places(segments[name], 4):
        w(f"      ours: {hit}")

w(f"== MEMBERS CHANGED whose name appears in our strings: {len(changed_hits)}")
for type_name, name, before, after in sorted(changed_hits):
    w(f"   {type_name}::{name}")
    for line in before[:3]:
        w(f"      - {line}")
    for line in after[:3]:
        w(f"      + {line}")
    for hit in places(segments[name], 3):
        w(f"      ours: {hit}")

with open(os.path.join(out_dir, "report.txt"), "w", encoding="utf-8") as handle:
    handle.write("\n".join(report) + "\n")
with open(os.path.join(out_dir, "moved_types.txt"), "w", encoding="utf-8") as handle:
    handle.write("\n".join(moved) + "\n")
with open(os.path.join(out_dir, "removed_types.txt"), "w", encoding="utf-8") as handle:
    handle.write("\n".join(f"{a}: {t}" for a, t in sorted(removed_types)) + "\n")
print(f"segments={len(segments)} fulls={len(fulls)} removed_types={len(removed_types)} "
      f"removed_hits={len(removed_hits)} changed_hits={len(changed_hits)}")
