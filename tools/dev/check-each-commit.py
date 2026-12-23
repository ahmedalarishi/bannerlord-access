"""Builds and tests each given commit by itself, in a clone of its own, two side by side.

A round's commits are one per concern, and each has to build and pass the tests alone:
a commit that only works together with the next one is found here, before the push.

Usage, from the repository's folder:
  python tools/dev/check-each-commit.py [--at-once <number>] <scratch folder> <commit> [<commit> ...]

The scratch folder should lie outside the repository. Each commit gets a clone of the
repository there, which shares its objects and is removed again. Two are checked side by
side where --at-once names no other number; with 1 they come one after another.

One line is printed for each commit, in the order in which they were given, with how long
its build and tests took. Where a commit does not pass, the tests that failed are named
under its line, and the whole output of its run is kept in the scratch folder as
<commit>.log: a test that fails once and passes the next time can only be found from what
it said when it failed.

The script ends with 1 when any commit did not pass, and with 0 when all did.
"""
import argparse
import concurrent.futures
import io
import os
import shutil
import subprocess
import sys
import time


def run(args, cwd=None):
    return subprocess.run(args, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")


def read_arguments():
    if len(sys.argv) == 1:
        raise SystemExit(__doc__)
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--at-once", type=int, default=2, metavar="NUMBER", help="how many commits are checked side by side")
    parser.add_argument("scratch", help="a folder outside the repository")
    parser.add_argument("commits", nargs="+")
    arguments = parser.parse_args()
    if arguments.at_once < 1:
        parser.error("argument --at-once: a number from 1 on")
    return arguments


def make_clone(repository, commit, folder):
    """Checks the commit out in a clone of its own. What git said where that failed, and otherwise nothing.

    A clone has a list of checkouts and an index of its own, so no run takes anything away that
    another one uses. The commit gets a branch, and that is a file: a clone of a repository whose
    branches are packed has empty folders alone under its refs. Something that clears empty
    folders out of the temp folder then takes refs away, and git sees no repository any more.
    """
    shutil.rmtree(folder, ignore_errors=True)
    for step, cwd in (
        (["git", "clone", "-q", "--shared", "--no-checkout", repository, folder], None),
        (["git", "checkout", "-q", "-B", "being-checked", commit], folder),
    ):
        done = run(step, cwd=cwd)
        if done.returncode != 0:
            return done.stdout.strip()[-200:]
    return ""


def check(repository, scratch, number, given):
    """The lines to print for one commit, and whether it passed."""
    named = run(["git", "log", "-1", "--format=%H%n%h%n%s", given, "--"], cwd=repository)
    if named.returncode != 0:
        return ["%s | NO SUCH COMMIT" % given], False
    commit, short, subject = named.stdout.split("\n")[:3]
    title = "%s %s" % (short, subject[:60])

    clone = os.path.join(scratch, "c%d" % number)
    try:
        trouble = make_clone(repository, commit, clone)
        if trouble:
            return ["%s | NO CHECKOUT: %s" % (title, trouble)], False
        started = time.time()
        test = run(["dotnet", "test", "-c", "Debug", "--nologo"], cwd=clone)
        took = time.time() - started
    finally:
        shutil.rmtree(clone, ignore_errors=True)

    lines = test.stdout.splitlines()
    summary = [line.strip() for line in lines if "Passed!" in line or "Failed!" in line]
    errors = [line.strip()[-200:] for line in lines if " error " in line][:3]
    printed = ["%s | %d s | %s" % (title, took, summary[-1][:90] if summary else "NO TEST RUN: " + " | ".join(errors))]
    if summary and "Passed!" in summary[-1]:
        return printed, True

    printed += ["        " + line.strip()[:200] for line in lines if line.strip().startswith("Failed ")]
    log = os.path.join(scratch, short + ".log")
    with io.open(log, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(test.stdout)
    return printed + ["        the whole output: " + log], False


def main():
    arguments = read_arguments()
    top = run(["git", "rev-parse", "--show-toplevel"])
    if top.returncode != 0:
        raise SystemExit("Start it from the repository's folder: " + top.stdout.strip())
    repository = top.stdout.strip()
    scratch = os.path.abspath(arguments.scratch)
    os.makedirs(scratch, exist_ok=True)

    started = time.time()
    not_passed = 0
    with concurrent.futures.ThreadPoolExecutor(arguments.at_once) as side_by_side:
        checks = [side_by_side.submit(check, repository, scratch, number, given) for number, given in enumerate(arguments.commits, 1)]
        for one in checks:
            printed, passed = one.result()
            print("\n".join(printed), flush=True)
            not_passed += not passed
    count = len(arguments.commits)
    took = time.time() - started
    if not_passed:
        print("%d of %d commits did not pass, in %d s" % (not_passed, count, took))
        raise SystemExit(1)
    print("%d commits passed, in %d s" % (count, took))


main()
