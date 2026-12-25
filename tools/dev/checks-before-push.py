"""Runs the three checks before a push, one after another, and ends in one result.

  1. Each commit that no remote has yet is built and tested by itself, with
     check-each-commit.py beside this script.
  2. Those commits are compared with each other, with tools/compare-commits.ps1. That
     check has no pass or fail: what it prints is to be read.
  3. The repository is searched for private things, with tools/privacy-scan.ps1.

Usage:
  python tools/dev/checks-before-push.py [--at-once <number>] [--round <number>] <scratch folder>

The scratch folder lies outside the repository: the first check makes its clones there.
--at-once is handed on to the first check. With --round the second check compares all
commits of that round, also those that a remote has already.

Every check runs, also after one that did not pass. What each printed stands under its
heading, and a closing list says of each how it ended. The script ends with 0 only when
every commit passed by itself, the comparison ran, and the scan left nothing open. It
pushes nothing and judges no finding: a finding of the scan is told to the owner before
anything is done about it.
"""
import argparse
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPOSITORY = os.path.dirname(os.path.dirname(HERE))
POWERSHELL = ["powershell.exe", "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File"]


def read_arguments():
    if len(sys.argv) == 1:
        raise SystemExit(__doc__)
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--at-once", type=int, metavar="NUMBER", help="how many commits the first check takes side by side")
    parser.add_argument("--round", type=int, metavar="NUMBER", help="the round whose commits the second check compares")
    parser.add_argument("scratch", help="a folder outside the repository")
    arguments = parser.parse_args()
    for name in ("at_once", "round"):
        if getattr(arguments, name) is not None and getattr(arguments, name) < 1:
            parser.error("argument --%s: a number from 1 on" % name.replace("_", "-"))
    return arguments


def git(*words):
    return subprocess.run(
        ("git", "-C", REPOSITORY) + words, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")


def inside(folder, of):
    """Whether a folder is another one or lies in it."""
    try:
        return os.path.commonpath([os.path.normcase(folder), os.path.normcase(of)]) == os.path.normcase(of)
    except ValueError:
        return False


def shown(heading, command):
    """Runs one check and prints what it writes as it comes. How it ended, and its lines."""
    print("\n=== " + heading, flush=True)
    lines = []
    with subprocess.Popen(
            command, cwd=REPOSITORY, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace") as check:
        for line in check.stdout:
            lines.append(line.rstrip("\r\n"))
            print(lines[-1], flush=True)
    return check.returncode, lines


def last_of(lines, beginning=""):
    return next((line.strip() for line in reversed(lines) if line.strip().startswith(beginning) and line.strip()), None)


def main():
    arguments = read_arguments()
    scratch = os.path.abspath(arguments.scratch)
    if inside(scratch, REPOSITORY):
        raise SystemExit("Refused: the scratch folder lies inside the repository. Name one outside it.")
    # A line of a check can hold a character that the console's code page does not have.
    sys.stdout.reconfigure(errors="backslashreplace")

    # Without a branch of a remote, every commit since the first would count as not pushed.
    if not git("for-each-ref", "--count=1", "refs/remotes").stdout.strip():
        raise SystemExit("Refused: no branch of a remote is known here, so every commit of the history would count as one that no remote has.")
    listed = git("rev-list", "--reverse", "--abbrev-commit", "HEAD", "--not", "--remotes")
    if listed.returncode != 0:
        raise SystemExit("git did not name the commits that no remote has: " + listed.stdout.strip())
    commits = listed.stdout.split()
    if not commits:
        print("Every commit here is on a remote already: there is nothing to check before a push.")
        return 0

    each = [sys.executable, "-X", "utf8", os.path.join(HERE, "check-each-commit.py")]
    if arguments.at_once:
        each += ["--at-once", str(arguments.at_once)]
    each_ended, each_lines = shown("1 of 3. Each of the %d commits that no remote has, built and tested by itself" % len(commits), each + [scratch] + commits)

    if arguments.round:
        compared, which = ["-Round", str(arguments.round)], "all commits of round %d" % arguments.round
    else:
        compared, which = ["-Range", commits[0] + "^..HEAD"], "the same commits"
    compare_ended, _ = shown("2 of 3. The comparison of %s with each other" % which, POWERSHELL + [os.path.join(REPOSITORY, "tools", "compare-commits.ps1")] + compared)

    scan_ended, scan_lines = shown("3 of 3. The search for private things", POWERSHELL + [os.path.join(REPOSITORY, "tools", "privacy-scan.ps1")])
    scan_result = last_of(scan_lines, "Result:")

    print("\n=== The three checks before a push, for %d commits that no remote has" % len(commits))
    against = []
    if each_ended == 0:
        print("1. Each commit by itself: passed. " + (last_of(each_lines) or ""))
    else:
        print("1. Each commit by itself: NOT PASSED. " + (last_of(each_lines) or "It wrote nothing."))
        against.append("a commit did not pass by itself")
    if compare_ended == 0:
        print("2. The comparison: it ran. It has no pass or fail: read what stands under its heading.")
    else:
        print("2. The comparison: IT DID NOT RUN to its end. It ended with %d." % compare_ended)
        against.append("the comparison did not run")
    if scan_result is None:
        print("3. The privacy scan: IT STOPPED before its result, so nothing was examined. It ended with %d." % scan_ended)
        against.append("the scan examined nothing")
    elif scan_ended == 0:
        print("3. The privacy scan: nothing open. " + scan_result)
    elif scan_ended == 1:
        print("3. The privacy scan: FINDINGS to decide on. " + scan_result)
        print("   A finding is told to the owner before anything is done about it.")
        against.append("the scan has findings")
    else:
        print("3. The privacy scan: SOMETHING COULD NOT BE EXAMINED. It ended with %d. %s" % (scan_ended, scan_result))
        against.append("the scan could not examine everything")

    if against:
        print("Result: not ready for a push: %s. Nothing was pushed." % "; ".join(against))
        return 1
    print("Result: every commit passed by itself, and the scan left nothing open. Read the comparison. Nothing was pushed.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
