"""Runs the three checks before a push, one after another, and ends in one result.

  1. Each commit that the push sends is built and tested by itself, with
     check-each-commit.py beside this script.
  2. Those commits are compared with each other, with tools/compare-commits.ps1. That
     check has no pass or fail: what it prints is to be read.
  3. The repository is searched for private things, with tools/privacy-scan.ps1.

Usage:
  python tools/dev/checks-before-push.py [--at-once <number>] [--round <number>] [--to <remote> <branch>] <scratch folder>

The scratch folder lies outside the repository: the first check makes its clones there.
--at-once is handed on to the first check. With --round the second check compares all
commits of that round, also those that the remote has already.

The push goes to the branch that the one checked out here follows, or to the one named
with --to, as in "--to origin main". The remote itself is asked what it has, and the
commits here that its branch lacks are the ones to check. A branch that is new there
lacks what no branch and no tag of the remote has. What this folder remembers of a remote
does not count: a side branch can hold the commits already, and another remote none of
them. Where nothing is lacking, no check runs, and the script says so and ends with 0.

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
    parser.add_argument("--to", nargs=2, metavar=("REMOTE", "BRANCH"), help="where the push goes, as in: --to origin main")
    parser.add_argument("scratch", help="a folder outside the repository")
    arguments = parser.parse_args()
    for name in ("at_once", "round"):
        if getattr(arguments, name) is not None and getattr(arguments, name) < 1:
            parser.error("argument --%s: a number from 1 on" % name.replace("_", "-"))
    return arguments


def git(*words):
    # A remote can ask for a name and a password. Where a program started this script, nobody
    # sees that question, and git would wait for good.
    return subprocess.run(
        ("git", "-C", REPOSITORY) + words, stdout=subprocess.PIPE, stderr=subprocess.PIPE, universal_newlines=True, encoding="utf-8", errors="replace",
        env=dict(os.environ, GIT_TERMINAL_PROMPT="0"))


def refused(why, answer=None):
    """Ends the script before any check, with git's own words behind it where git gave the reason."""
    raise SystemExit("Refused: " + " ".join([why] + (answer.stderr.split() if answer else [])))


def followed():
    """The remote and the branch that the branch checked out here follows."""
    branch = git("symbolic-ref", "-q", "--short", "HEAD").stdout.strip()
    upstream = git("for-each-ref", "--format=%(upstream:remotename) %(upstream:remoteref)", "refs/heads/" + branch).stdout.split() if branch else []
    if len(upstream) != 2 or upstream[0] == ".":  # git's name for this folder itself
        refused("no branch of a remote is followed here, so where the push goes is not known. Name it, as in --to origin main.")
    return upstream[0], upstream[1].replace("refs/heads/", "", 1)


def lacking(remote, branch):
    """The commits here that the branch lacks to which the push goes, the oldest first, and what to call the one who lacks them."""
    address = git("remote", "get-url", "--push", remote)
    named = address.returncode == 0
    who = remote if named else "that address"
    answer = git("ls-remote", address.stdout.splitlines()[0] if named else remote, "refs/heads/*", "refs/tags/*")
    if answer.returncode != 0:
        refused(who + " did not say what it has.", answer)
    there = {name: commit for commit, name in (line.split("\t") for line in answer.stdout.splitlines())}
    stands = there.get("refs/heads/" + branch)
    if stands:
        who = "%s at %s" % (branch, who)
        there = {branch: stands}
    known = git("rev-list", "--no-walk", "--ignore-missing", *there.values()).stdout.split() if there else []
    if stands and not known:
        refused(who + " has a commit that is not here, so git would refuse the push. Fetch it first.")
    if not known:
        refused(who + " has nothing that is known here, so every commit of the history would count as one to check.")
    listed = git("rev-list", "--reverse", "--abbrev-commit", "HEAD", "--not", *known)
    if listed.returncode != 0:
        refused("git did not name the commits that %s does not have." % who, listed)
    return listed.stdout.split(), who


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

    commits, who = lacking(*(arguments.to or followed()))
    if not commits:
        print("Nothing to check before a push: %s has every commit here already." % who)
        return 0

    each = [sys.executable, "-X", "utf8", os.path.join(HERE, "check-each-commit.py")]
    if arguments.at_once:
        each += ["--at-once", str(arguments.at_once)]
    each_ended, each_lines = shown(
        "1 of 3. Each of the %d commits that %s does not have, built and tested by itself" % (len(commits), who), each + [scratch] + commits)

    if arguments.round:
        compared, which = ["-Round", str(arguments.round)], "all commits of round %d" % arguments.round
    else:
        compared, which = ["-Range", commits[0] + "^..HEAD"], "the same commits"
    compare_ended, _ = shown("2 of 3. The comparison of %s with each other" % which, POWERSHELL + [os.path.join(REPOSITORY, "tools", "compare-commits.ps1")] + compared)

    scan_ended, scan_lines = shown("3 of 3. The search for private things", POWERSHELL + [os.path.join(REPOSITORY, "tools", "privacy-scan.ps1")])
    scan_result = last_of(scan_lines, "Result:")

    print("\n=== The three checks before a push, for %d commits that %s does not have" % (len(commits), who))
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
