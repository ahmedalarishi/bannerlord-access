"""Builds and tests each given commit by itself, in a checkout of its own.

A round's commits are one per concern, and each has to build and pass the tests alone:
a commit that only works together with the next one is found here, before the push.

Usage, from the repository's folder:
  python tools/dev/check-each-commit.py <scratch folder> <commit> [<commit> ...]

The scratch folder should lie outside the repository. Each commit gets a git worktree
there, which is removed again. One line is printed for each commit.
"""
import os
import shutil
import subprocess
import sys

if len(sys.argv) < 3:
    raise SystemExit(__doc__)

where = sys.argv[1]
commits = sys.argv[2:]


def run(args, cwd=None):
    return subprocess.run(args, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")


os.makedirs(where, exist_ok=True)
for number, commit in enumerate(commits, 1):
    tree = os.path.join(where, "c%d" % number)
    if os.path.exists(tree):
        run(["git", "worktree", "remove", "--force", tree])
        shutil.rmtree(tree, ignore_errors=True)
    added = run(["git", "worktree", "add", "--detach", tree, commit])
    if added.returncode != 0:
        print(commit, "NO CHECKOUT:", added.stdout.strip()[-200:])
        continue
    try:
        test = run(["dotnet", "test", "-c", "Debug", "--nologo"], cwd=tree)
        summary = [line.strip() for line in test.stdout.splitlines() if "Passed!" in line or "Failed!" in line]
        errors = [line.strip()[-200:] for line in test.stdout.splitlines() if " error " in line][:3]
        subject = run(["git", "log", "-1", "--format=%s", commit]).stdout.strip()
        print(commit[:7], subject[:60], "|", summary[-1][:90] if summary else "NO TEST RUN: " + " | ".join(errors))
        sys.stdout.flush()
    finally:
        run(["git", "worktree", "remove", "--force", tree])
        shutil.rmtree(tree, ignore_errors=True)
run(["git", "worktree", "prune"])
