"""Builds and tests each given commit by itself, in a clone of its own, two side by side.

A round's commits are one per concern, and each has to build and pass the tests alone:
a commit that only works together with the next one is found here, before the push.

Usage, from the repository's folder:
  python tools/dev/check-each-commit.py [--at-once <number>] <scratch folder> <commit> [<commit> ...]

The scratch folder should lie outside the repository. Each commit gets a clone of the
repository there, which shares its objects and is removed again. One that cannot be removed
whole is named under its commit's line. The clones are called c1, c2 and so on. Where
something there has such a name already, it stays, and nothing is checked. Two are checked
side by side where --at-once names no other number; with 1 they come one after another.

One line is printed for each commit, in the order in which they were given, with how long
its build and tests took. A commit passes where its tests have a result, no result says
"Failed!", and dotnet ends with 0. The last result alone does not say it: each test project
has one of its own, and a run that broke off can have one too. Where a commit does not pass,
the tests that failed are named under its line, and the whole output of its run is kept in
the scratch folder as <commit>.log: a test that fails once and passes the next time can only
be found from what it said when it failed.

The script ends with 1 when any commit did not pass, and with 0 when all did.
"""
import argparse
import concurrent.futures
import io
import os
import sys
import time

# The folder of a script is not searched where Python runs isolated, as the tests run it.
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fresh_clone import make_clone, refuse_what_is_there, remove_clones, run  # noqa: E402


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


def check(repository, scratch, clone, given):
    """The lines to print for one commit, and whether it passed. The clone that was made for it is removed again, however that ends."""
    made = []
    try:
        printed, passed = built_and_tested(repository, scratch, clone, given, made)
    finally:
        stay = remove_clones(made)
    return printed + ["        " + line for line in stay], passed


def built_and_tested(repository, scratch, clone, given, made):
    """The lines to print for one commit, and whether it passed, with the clone in the list of those that were made."""
    named = run(["git", "log", "-1", "--format=%H%n%h%n%s", given, "--"], cwd=repository)
    if named.returncode != 0:
        return ["%s | NO SUCH COMMIT" % given], False
    commit, short, subject = named.stdout.split("\n")[:3]
    title = "%s %s" % (short, subject[:60])

    trouble = make_clone(repository, commit, clone, made)
    if trouble:
        return ["%s | NO CHECKOUT: %s" % (title, trouble)], False
    started = time.time()
    test = run(["dotnet", "test", "-c", "Debug", "--nologo"], cwd=clone)
    took = time.time() - started

    lines = test.stdout.splitlines()
    summary = [line.strip()[:90] for line in lines if "Passed!" in line or "Failed!" in line]
    failed = [line for line in summary if "Failed!" in line]
    if summary and not failed and test.returncode == 0:
        return ["%s | %d s | %s" % (title, took, summary[-1])], True

    if failed:
        why = failed[0]
    elif summary:
        why = "NOT PASSED: no test failed, and dotnet ended with %d" % test.returncode
    else:
        why = "NO TEST RUN: " + " | ".join([line.strip()[-200:] for line in lines if " error " in line][:3])
    printed = ["%s | %d s | %s" % (title, took, why)]
    printed += ["        " + line.strip()[:200] for line in lines if line.strip().startswith("Failed ")]
    log = os.path.join(scratch, short + ".log")
    with io.open(log, "w", encoding="utf-8", newline="\n") as handle:
        handle.write(test.stdout)
    return printed + ["        the whole output: " + log], False


def main():
    arguments = read_arguments()
    scratch = os.path.abspath(arguments.scratch)
    clones = [os.path.join(scratch, "c%d" % number) for number in range(1, len(arguments.commits) + 1)]
    refuse_what_is_there(clones)
    top = run(["git", "rev-parse", "--show-toplevel"])
    if top.returncode != 0:
        raise SystemExit("Start it from the repository's folder: " + top.stdout.strip())
    repository = top.stdout.strip()
    os.makedirs(scratch, exist_ok=True)

    started = time.time()
    not_passed = 0
    with concurrent.futures.ThreadPoolExecutor(arguments.at_once) as side_by_side:
        checks = [side_by_side.submit(check, repository, scratch, clone, given) for clone, given in zip(clones, arguments.commits)]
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
