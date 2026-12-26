"""A second check of a scrubbed copy against its original, for tools/privacy-scrub.ps1.

It shares no code with the scrub tool. It reads the private plan itself
(.git/info/privacy-scrub.txt of the original), works out from the original's bytes, in its
own way, what the copy has to hold, and requires the copy to hold exactly that and nothing
else: the same commits in the same order, at the same times, with corresponding parents;
the same files but for the removed ones; and each name, address, message and file version
the original with the plan applied. Where a text names a commit, it has to name the commit
at the same place in the copy, and the sums in a file of checksums have to fit the copy's
own files. Read-only on both repositories. It prints numbers and file names, and names a
plan line by its number: never the plan's texts.

Needs Python 3 and git. Exit code 0 when nothing is wrong.

Usage: python -I tools/privacy-scrub-check.py <original repository> <scrubbed copy>
"""
import collections
import hashlib
import os
import re
import subprocess
import sys

if len(sys.argv) != 3:
    raise SystemExit(__doc__)


class Repository:
    """A repository's commits, oldest first, and its objects by their ids, from one git that stays open."""

    def __init__(self, folder):
        self.folder = folder
        self.commits = self.git("rev-list", "--reverse", "--date-order", "HEAD").split()
        self.objects = subprocess.Popen(["git", "-C", folder, "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)

    def git(self, *words):
        return subprocess.check_output(["git", "-C", self.folder] + list(words)).decode("utf-8")

    def read(self, name):
        self.objects.stdin.write(name.encode() + b"\n")
        self.objects.stdin.flush()
        size = int(self.objects.stdout.readline().split()[2])
        return self.objects.stdout.read(size + 1)[:size]

    def folder_entries(self, tree):
        """The names in one stored folder, each with its kind and its object."""
        data, at, found = self.read(tree), 0, {}
        while at < len(data):
            space = data.index(b" ", at)
            end = data.index(b"\0", space)
            found[data[space + 1:end].decode("utf-8", "surrogateescape")] = (data[at:space].decode(), data[end + 1:end + 21].hex())
            at = end + 21
        return found


# ---- the plan -------------------------------------------------------------------------------
pairs, removes, sums = [], set(), set()
pending = None
with open(os.path.join(sys.argv[1], ".git", "info", "privacy-scrub.txt"), "rb") as handle:
    for raw in handle.read().split(b"\n"):
        word, _, rest = raw.rstrip(b"\r").partition(b" ")
        if word == b"find:":
            assert pending is None, "two finds in a row"
            pending = rest
        elif word == b"with:":
            assert pending is not None, "a with without a find"
            pairs.append((pending, rest))
            pending = None
        elif word in (b"remove:", b"sums:"):
            (removes if word == b"remove:" else sums).add(rest.decode("utf-8").strip())
assert pending is None
print("plan: %d replacements, %d removed paths, %d files of checksums" % (len(pairs), len(removes), len(sums)))


def planned(data, used=None):
    """The bytes with every replacement of the plan, one after another, and how often each was made."""
    for number, (find, replacement) in enumerate(pairs, 1):
        if find in data:
            if used is not None:
                used[number] += data.count(find)
            data = data.replace(find, replacement)
    return data


# ---- commits, paired by position, and what a text may call them ----------------------------------
original, copy = Repository(sys.argv[1]), Repository(sys.argv[2])
if len(original.commits) != len(copy.commits):
    print("PROBLEMS: 1\n  commit counts differ: %d and %d" % (len(original.commits), len(copy.commits)))
    sys.exit(1)
new_commit = dict(zip(original.commits, copy.commits))
by_beginning = {}
for old, new in new_commit.items():
    for length in range(7, 41):
        by_beginning[old[:length]] = None if old[:length] in by_beginning else new
COMMIT_NAME = re.compile(rb"(?<![0-9A-Za-z])[0-9a-f]{7,40}(?![0-9A-Za-z])")


def carried_over(match):
    new = by_beginning.get(match.group().decode())
    return match.group() if new is None else new[:len(match.group())].encode()


# ---- what becomes of each distinct line -------------------------------------------------------------
# No line of the plan holds a line break, so a text can be worked out line by line, and a line
# that stands in a thousand versions is worked out once.
changes = {}                         # line -> the line in the copy, the plan lines used, the commits it names in the copy
carried = collections.Counter()


def work_out(lines):
    every = list(lines)
    whole = planned(b"\n".join(every))
    for line, new in zip(every, COMMIT_NAME.sub(carried_over, whole).split(b"\n")):
        if line != new:
            used = collections.Counter()
            names = [match.group().decode() for match in COMMIT_NAME.finditer(planned(line, used))]
            changes[line] = new, used, [by_beginning[name][:len(name)] for name in names if by_beginning.get(name)]


def expected(data, used=None):
    wanted = []
    for line in data.split(b"\n"):
        if line in changes:
            line, plan_lines, names = changes[line]
            carried.update(names)
            if used is not None:
                used.update(plan_lines)
        wanted.append(line)
    return b"\n".join(wanted)


# ---- what the copy has to hold, commit by commit ---------------------------------------------------
problems = []
versions = {}                        # original file version -> the copy's versions at the same places
places = collections.defaultdict(set)
sums_to_check = {}                   # a file of checksums on both sides, with the copy's files beside it -> its path
left = {}


def left_of(tree, place):
    """What the copy has to hold of a folder: neither a removed file nor a folder that is empty without one."""
    if (tree, place) not in left:
        left[tree, place] = {
            name: (kind, item) for name, (kind, item) in original.folder_entries(tree).items()
            if (left_of(item, place + name + "/") if kind == "40000" else place + name not in removes)}
    return left[tree, place]


def compare_folders(position, tree, other, place="", seen=set()):
    if (tree, other, place) in seen:
        return
    seen.add((tree, other, place))
    here, there = left_of(tree, place), copy.folder_entries(other)
    if set(here) != set(there):
        problems.append("commit %d: the file lists differ in /%s (%d and %d names)" % (position, place, len(here), len(there)))
    for name in set(here) & set(there):
        (kind, item), (other_kind, other_item) = here[name], there[name]
        path = place + name
        if kind != other_kind:
            problems.append("commit %d: the kind of %s differs" % (position, path))
        elif kind == "40000":
            compare_folders(position, item, other_item, path + "/")
        elif kind == "160000":
            if item != other_item:
                problems.append("commit %d: %s names another commit of another repository" % (position, path))
        elif path in sums:
            sums_to_check[item, other_item, tuple(sorted((beside, there[beside][1]) for beside in there if beside != name))] = path
        else:
            versions.setdefault(item, set()).add(other_item)
            places[item].add(path)


messages = []
signatures_changed = 0
for position, (old, new) in enumerate(new_commit.items(), 1):
    head, _, message = original.read(old).partition(b"\n\n")
    new_head, _, new_message = copy.read(new).partition(b"\n\n")
    lines = [line.partition(b" ")[::2] for line in head.split(b"\n")]
    new_lines = [line.partition(b" ")[::2] for line in new_head.split(b"\n")]
    if [key for key, _ in lines] != [key for key, _ in new_lines]:
        problems.append("commit %d: the head has other lines" % position)
        continue
    for (key, value), (_, new_value) in zip(lines, new_lines):
        if key == b"tree":
            compare_folders(position, value.decode(), new_value.decode())
        elif key == b"parent":
            if new_value.decode() != new_commit[value.decode()]:
                problems.append("commit %d: the parents do not correspond" % position)
        elif key in (b"author", b"committer"):
            who, _, when = value.rpartition(b">")
            if new_value != planned(who + b">") + when:
                problems.append("commit %d: the %s line is not the original with the plan applied" % (position, key.decode()))
            signatures_changed += key == b"author" and value != new_value
        else:
            problems.append("commit %d: a header beyond tree, parent, author and committer" % position)
    messages.append((position, message, new_message))

distinct = set()
for _, message, _ in messages:
    distinct.update(message.split(b"\n"))
for old in set(versions) | {old for old, _, _ in sums_to_check}:
    distinct.update(original.read(old).split(b"\n"))
work_out(distinct)
for position, message, new_message in messages:
    if new_message != expected(message):
        problems.append("commit %d: the message is not the original with the plan applied" % position)

# ---- every distinct file version ---------------------------------------------------------------------
used = collections.Counter()
changed_versions = collections.Counter()      # path -> changed versions
lines_per_path = collections.defaultdict(set)
unchanged = 0
for old, news in versions.items():
    data = original.read(old)
    local = collections.Counter()
    wanted = expected(data, local)
    if news != {hashlib.sha1(b"blob %d\0" % len(wanted) + wanted).hexdigest()}:
        problems.append("a version of %s is not the original with the plan applied" % sorted(places[old])[0])
    if wanted == data:
        unchanged += 1
        continue
    used.update(local)
    for path in places[old]:
        changed_versions[path] += 1
        lines_per_path[path].update(local)

for (old, new, beside), path in sums_to_check.items():
    beside = dict(beside)
    wanted = []
    for line in expected(original.read(old)).split(b"\n"):
        digest, _, name = line.rstrip(b"\r").partition(b"  ")
        if re.fullmatch(rb"[0-9a-f]{64}", digest) and name.decode("utf-8") in beside:
            line = hashlib.sha256(copy.read(beside[name.decode("utf-8")])).hexdigest().encode() + line[64:]
        wanted.append(line)
    if b"\n".join(wanted) != copy.read(new):
        problems.append("a version of %s is not the original with the plan applied and its sums renewed" % path)

for name in carried:
    if sum(commit.startswith(name) for commit in copy.commits) > 1:
        problems.append("the copy names a commit %s, and that fits several of its commits" % name)

messages_changed = sum(message != new_message for _, message, new_message in messages)
print("commits compared: %d; messages changed: %d; signatures changed: %d" % (len(new_commit), messages_changed, signatures_changed))
print("distinct file versions: %d; changed: %d; the same as before: %d" % (len(versions), len(versions) - unchanged, unchanged))
print("names of commits that were carried over: %d; versions of files of checksums: %d" % (sum(carried.values()), len(sums_to_check)))
print("files with changed versions (versions; plan lines used):")
code = (".cs", ".csproj", ".props", ".sln", ".ps1", ".xml", ".json", ".targets", ".txt")
for path, count in sorted(changed_versions.items(), key=lambda item: (-item[1], item[0])):
    kind = "program or data file" if path.lower().endswith(code) else "document"
    print("  %-62s %3d  %-20s lines %s" % (path, count, kind, sorted(lines_per_path[path])))
print("plan lines by number of replacements made in files:", dict(sorted(used.items())))
print("plan lines never used in a file:", [n for n in range(1, len(pairs) + 1) if n not in used])

# ---- the copy's refs ---------------------------------------------------------------------------
print("the copy's refs:", copy.git("for-each-ref", "--format=%(refname)").split())
print("PROBLEMS: %d" % len(problems))
for problem in problems[:40]:
    print("  " + problem)
sys.exit(1 if problems else 0)
