"""Builds and tests each given commit by itself, in a checkout of its own.

A round's commits are one per concern, and each has to build and pass the tests alone:
a commit that only works together with the next one is found here, before the push.

Usage, from the repository's folder:
  python tools/dev/check-each-commit.py <scratch folder> <commit> [<commit> ...]

The scratch folder should lie outside the repository. Each commit gets a git worktree
there, which is removed again. One line is printed for each commit, with how long its
build and tests took. Where a commit does
not pass, the tests that failed are named under its line, and the whole output of its
run is kept in the scratch folder as <commit>.log: a test that fails once and passes
the next time can only be found from what it said when it failed.

The script ends with 1 when any commit did not pass, and with 0 when all did.
"""
import io
import os
import shutil
import subprocess
import sys
import time

if len(sys.argv) < 3:
    raise SystemExit(__doc__)

where = sys.argv[1]
commits = sys.argv[2:]


def run(args, cwd=None):
    return subprocess.run(args, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")


os.makedirs(where, exist_ok=True)
not_passed = 0
for number, commit in enumerate(commits, 1):
    tree = os.path.join(where, "c%d" % number)
    if os.path.exists(tree):
        run(["git", "worktree", "remove", "--force", tree])
        shutil.rmtree(tree, ignore_errors=True)
    added = run(["git", "worktree", "add", "--detach", tree, commit])
    if added.returncode != 0:
        print(commit, "NO CHECKOUT:", added.stdout.strip()[-200:])
        not_passed += 1
        continue
    try:
        started = time.time()
        test = run(["dotnet", "test", "-c", "Debug", "--nologo"], cwd=tree)
        took = time.time() - started
        lines = test.stdout.splitlines()
        summary = [line.strip() for line in lines if "Passed!" in line or "Failed!" in line]
        errors = [line.strip()[-200:] for line in lines if " error " in line][:3]
        subject = run(["git", "log", "-1", "--format=%s", commit]).stdout.strip()
        print(commit[:7], subject[:60], "|", "%d s" % took, "|", summary[-1][:90] if summary else "NO TEST RUN: " + " | ".join(errors))
        if not summary or "Passed!" not in summary[-1]:
            not_passed += 1
            for line in lines:
                if line.strip().startswith("Failed "):
                    print("        " + line.strip()[:200])
            log = os.path.join(where, commit[:7] + ".log")
            with io.open(log, "w", encoding="utf-8", newline="\n") as handle:
                handle.write(test.stdout)
            print("        the whole output: " + log)
        sys.stdout.flush()
    finally:
        run(["git", "worktree", "remove", "--force", tree])
        shutil.rmtree(tree, ignore_errors=True)
run(["git", "worktree", "prune"])
if not_passed:
    print("%d of %d commits did not pass" % (not_passed, len(commits)))
    raise SystemExit(1)
