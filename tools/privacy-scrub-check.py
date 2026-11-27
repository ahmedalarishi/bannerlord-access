"""A second check of a scrubbed copy against its original, for tools/privacy-scrub.ps1.

It shares no code with the scrub tool: it reads the private plan itself
(.git/info/privacy-scrub.txt of the original), applies it to the original's bytes in its
own way, and requires the copy to hold exactly that and nothing else: the same commits in
the same order, with the same author and committer lines, corresponding parents, each
message and each file version the original with the plan applied, and the same files but
for the removed ones. Read-only on both repositories. It prints numbers and file names,
and names a plan line by its number: never the plan's texts.

Needs Python 3 and git. Exit code 0 when nothing is wrong.

Usage: python -I tools/privacy-scrub-check.py <original repository> <scrubbed copy>
"""
import collections
import hashlib
import os
import subprocess
import sys

orig, copy = sys.argv[1], sys.argv[2]


def git(repo, *args):
    return subprocess.check_output(["git", "-C", repo, "-c", "core.quotepath=off"] + list(args))


# ---- the plan -------------------------------------------------------------------------------
pairs, removes = [], []
pending = None
with open(os.path.join(orig, ".git", "info", "privacy-scrub.txt"), "rb") as handle:
    for raw in handle.read().split(b"\n"):
        raw = raw.rstrip(b"\r")
        if raw.startswith(b"find: "):
            assert pending is None, "two finds in a row"
            pending = raw[len(b"find: "):]
        elif raw.startswith(b"with:"):
            assert pending is not None, "a with without a find"
            replacement = raw[len(b"with:"):]
            if replacement.startswith(b" "):
                replacement = replacement[1:]
            pairs.append((pending, replacement))
            pending = None
        elif raw.startswith(b"remove: "):
            removes.append(raw[len(b"remove: "):].decode("utf-8").strip())
assert pending is None
print("plan: %d replacements, %d removed paths" % (len(pairs), len(removes)))


def apply_plan(data, used=None):
    for number, (find, replacement) in enumerate(pairs, 1):
        if find in data:
            if used is not None:
                used[number] += data.count(find)
            data = data.replace(find, replacement)
    return data


def blob_id(data):
    return hashlib.sha1(b"blob %d\x00" % len(data) + data).hexdigest()


# ---- commits, paired by position ---------------------------------------------------------------
def commit_list(repo):
    return git(repo, "rev-list", "--reverse", "--topo-order", "HEAD").decode().split()


def read_commit(repo, commit):
    raw = git(repo, "cat-file", "commit", commit)
    head, _, message = raw.partition(b"\n\n")
    fields = collections.defaultdict(list)
    for line in head.split(b"\n"):
        key, _, value = line.partition(b" ")
        fields[key.decode()].append(value)
    return fields, message


def read_tree(repo, commit):
    entries = {}
    for item in git(repo, "ls-tree", "-r", "-z", commit).split(b"\x00"):
        if not item:
            continue
        meta, _, path = item.partition(b"\t")
        mode, kind, object_id = meta.decode().split(" ")
        entries[path.decode("utf-8")] = (mode, kind, object_id)
    return entries


orig_commits, copy_commits = commit_list(orig), commit_list(copy)
problems = []
if len(orig_commits) != len(copy_commits):
    problems.append("commit counts differ: %d and %d" % (len(orig_commits), len(copy_commits)))
mapped = dict(zip(orig_commits, copy_commits))

messages_changed = 0
blob_pairs = {}                      # original blob id -> set of copy blob ids seen at the same path
blob_paths = collections.defaultdict(set)
removed_entries = 0
for position, (a, b) in enumerate(zip(orig_commits, copy_commits), 1):
    fa, ma = read_commit(orig, a)
    fb, mb = read_commit(copy, b)
    for key in ("author", "committer"):
        if fa[key] != fb[key]:
            problems.append("commit %d: the %s line differs" % (position, key))
    if [mapped.get(p.decode()) for p in fa["parent"]] != [p.decode() for p in fb["parent"]]:
        problems.append("commit %d: the parents do not correspond" % position)
    if set(fa) - {"tree", "parent", "author", "committer"} or set(fb) - {"tree", "parent", "author", "committer"}:
        problems.append("commit %d: a header beyond tree, parent, author and committer" % position)
    expected_message = apply_plan(ma)
    if expected_message != mb:
        problems.append("commit %d: the message is not the original with the plan applied" % position)
    if ma != mb:
        messages_changed += 1

    ta, tb = read_tree(orig, a), read_tree(copy, b)
    for path in removes:
        if path in ta:
            del ta[path]
            removed_entries += 1
    if set(ta) != set(tb):
        problems.append("commit %d: the file lists differ (%d and %d paths)" % (position, len(ta), len(tb)))
    for path in set(ta) & set(tb):
        (mode_a, kind_a, id_a), (mode_b, kind_b, id_b) = ta[path], tb[path]
        if mode_a != mode_b or kind_a != kind_b:
            problems.append("commit %d: mode or kind of %s differs" % (position, path))
        blob_pairs.setdefault(id_a, set()).add(id_b)
        blob_paths[id_a].add(path)

# ---- every distinct file version: the copy must hold the original with the plan applied ---------
used = collections.Counter()
changed_versions = collections.Counter()      # path -> changed versions
lines_per_path = collections.defaultdict(set)
unchanged = 0
for id_a, ids_b in blob_pairs.items():
    data = git(orig, "cat-file", "blob", id_a)
    local = collections.Counter()
    expected = blob_id(apply_plan(data, local))
    if ids_b != {expected}:
        problems.append("a version of %s is not the original with the plan applied" % sorted(blob_paths[id_a])[0])
    if expected == id_a:
        unchanged += 1
    else:
        used.update(local)
        for path in blob_paths[id_a]:
            changed_versions[path] += 1
            lines_per_path[path].update(local)

print("commits compared: %d; messages changed: %d; file entries removed: %d" % (len(mapped), messages_changed, removed_entries))
print("distinct file versions: %d; changed by the plan: %d; untouched and free of the plan's texts: %d"
      % (len(blob_pairs), len(blob_pairs) - unchanged, unchanged))
print("files with changed versions (versions; plan lines used):")
code = (".cs", ".csproj", ".props", ".sln", ".ps1", ".xml", ".json", ".targets", ".txt")
for path, count in sorted(changed_versions.items(), key=lambda item: (-item[1], item[0])):
    kind = "program or data file" if path.lower().endswith(code) else "document"
    print("  %-62s %3d  %-20s lines %s" % (path, count, kind, sorted(lines_per_path[path])))
print("plan lines by number of replacements made:", dict(sorted(used.items())))
print("plan lines never used:", [n for n in range(1, len(pairs) + 1) if n not in used])

# ---- the copy's refs ---------------------------------------------------------------------------
print("the copy's refs:", git(copy, "for-each-ref", "--format=%(refname)").decode().split())
print("PROBLEMS: %d" % len(problems))
for problem in problems[:40]:
    print("  " + problem)
sys.exit(1 if problems else 0)
