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
commits of that round, also those that the remote has already. It looks for them in the
history of what is checked out here, and for a push of another branch those can be other
commits than the push sends. A commit of another round is then left out of it, and the
closing list says how many of the push's are. Where all of them are of another round, no
check runs.

The push is the one that "git push" makes from here, or the one of "git push origin main"
with "--to origin main". Git itself says where it goes and what the remote's branch has,
at a push that only pretends. The commits that the branch lacks are the ones to check. A
branch that is new there lacks what no branch and no tag of the remote has. What this
folder remembers of a remote does not count: a side branch can hold the commits already,
and another remote none of them. Where the push sends no commit, no check runs, and the
script says so and ends with 0.

The scan that git runs by itself at the push is no check of these. Git says nothing where it
finds no hook, so the script looks for it first, and refuses to go on where a push from here
would be scanned by an older hook or by none.

Every check runs, also after one that did not pass. What each printed stands under its
heading, and a closing list says of each how it ended. The script ends with 0 only when
every commit passed by itself, the comparison had something to compare, and the scan left
nothing open. It pushes nothing and judges no finding: a finding of the scan is told to the
owner before anything is done about it.
"""
import argparse
import os
import re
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
    parser.add_argument("--to", nargs=2, default=[], metavar=("REMOTE", "BRANCH"), help="the push to look at, as in: --to origin main")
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


def refused(why, answer=None, then=""):
    """Ends the script before any check, with git's own words behind the reason where git gave one."""
    words = answer.stderr.splitlines() if answer else []
    # This line only names the remote's address again.
    words = [line for line in words if not line.startswith("error: failed to push some refs")]
    raise SystemExit("Refused: " + " ".join(" ".join([why] + words + [then]).split()))


def contents(path):
    try:
        with open(path, "rb") as file:
            return file.read()
    except OSError:
        return None


def scanned_at_the_push():
    """Ends the script where git would not start the main folder's scan at a push from here."""
    hook, folder = git("rev-parse", "--path-format=absolute", "--git-path", "hooks/pre-push", "--git-common-dir").stdout.splitlines()
    starter = contents(os.path.join(os.path.dirname(folder), "tools", "hooks", "starter"))
    if starter is not None and contents(hook) == starter:
        return
    level = git("config", "--show-scope", "--get", "core.hooksPath").stdout.split()[:1]
    refused(
        "git would not start today's scan at the push. "
        + ("It looks for the hook elsewhere. In this folder: git config --%s --unset core.hooksPath" % level[0] if level
           else "In the main folder, on a commit that has the file: cp tools/hooks/starter .git/hooks/pre-push"))


def where_to(to):
    """What to call the remote of the push, and its addresses, in the order in which git goes through them."""
    if to:
        remote = to[0]
    else:
        here = git("rev-parse", "--symbolic-full-name", "HEAD").stdout.strip()
        remote = git("for-each-ref", "--format=%(push:remotename)", here).stdout.strip()
    addresses = git("remote", "get-url", "--push", "--all", remote)
    return (remote, addresses.stdout.splitlines()) if addresses.returncode == 0 else ("that address", [remote])


def pretended(to):
    """A push that sends nothing, and git's line for every branch and tag of it, by the address.

    Where a push goes hangs on a dozen settings, and only git knows them all. The hook is left
    out: it holds back what a push sends, and the third check looks through all of it.
    """
    push = git("push", "--dry-run", "--no-verify", "--porcelain", *to)
    address, lines = -1, []
    for line in push.stdout.splitlines():
        words = line.split("\t")
        if line.startswith("To "):
            address += 1
        elif len(words) == 3:
            source, target = words[1].split(":", 1)
            lines.append((address, words[0], source, re.sub("^refs/(heads|tags)/", "", target), words[2]))
    return push, lines


def lacking(to):
    """The commits here that the push would send, the oldest first, and what to call the one who lacks them."""
    remote, addresses = where_to(to)
    push, lines = pretended(to)
    if push.returncode != 0:
        rejected = "; ".join("%s at %s: %s" % (target, remote, said) for _, sign, _, target, said in lines if sign == "!")
        refused("git would not make this push. " + rejected, None if rejected else push, "" if to else "Where it goes can be named, as in --to origin main.")
    commits, lack = [], set()
    for address, sign, source, target, said in lines:
        who = remote if sign == "*" else "%s at %s" % (target, remote)
        lack.add(who)
        if sign in "=-":
            continue  # the remote has it already, or it is deleted there
        if sign == "*":
            answer = git("ls-remote", addresses[address], "refs/heads/*", "refs/tags/*")
            ids = [line.split("\t")[0] for line in answer.stdout.splitlines()]
            there = git("rev-list", "--no-walk", "--ignore-missing", *ids).stdout.split() if ids else []
            if not there:
                refused("nothing is known here of what %s has, so every commit of the history would count as one to check." % who, answer)
        else:
            there = [said.split("..")[0]]
        listed = git("rev-list", "--abbrev-commit", source, "--not", *there)
        if listed.returncode != 0:
            refused("git did not name the commits that %s does not have." % who, listed)
        commits += [commit for commit in listed.stdout.split() if commit not in commits]
    return commits[::-1], " and ".join(sorted(lack))


def of_round(commits, number):
    """How many of the commits the comparison of this round takes: it goes by how a commit's first line begins."""
    firsts = git("log", "--no-walk", "--format=%s", *commits).stdout.splitlines()
    return sum(first.startswith("Round %d:" % number) for first in firsts)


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

    scanned_at_the_push()
    commits, who = lacking(arguments.to)
    if not commits:
        print("Nothing to check before a push: it sends no commit that %s does not have." % who)
        return 0
    left_out = len(commits) - of_round(commits, arguments.round) if arguments.round else 0
    if left_out == len(commits):
        refused("the comparison would leave out all that the push sends: no commit of it is of round %d." % arguments.round)

    each = [sys.executable, "-X", "utf8", os.path.join(HERE, "check-each-commit.py")]
    if arguments.at_once:
        each += ["--at-once", str(arguments.at_once)]
    sent = "%d commit%s that %s does not have" % (len(commits), "" if len(commits) == 1 else "s", who)
    each_ended, each_lines = shown("1 of 3. Every commit built and tested by itself: " + sent, each + [scratch] + commits)

    if arguments.round:
        compared, which = ["-Round", str(arguments.round)], "all commits of round %d" % arguments.round
    else:
        compared, which = ["-Commits", " ".join(commits)], "the same commits"
    compare_ended, compare_lines = shown("2 of 3. The comparison of %s with each other" % which, POWERSHELL + [os.path.join(REPOSITORY, "tools", "compare-commits.ps1")] + compared)

    scan_ended, scan_lines = shown("3 of 3. The search for private things", POWERSHELL + [os.path.join(REPOSITORY, "tools", "privacy-scan.ps1")])
    scan_result = last_of(scan_lines, "Result:")

    print("\n=== The three checks before a push, for " + sent)
    against = []
    if each_ended == 0:
        print("1. Each commit by itself: passed. " + (last_of(each_lines) or ""))
    else:
        print("1. Each commit by itself: NOT PASSED. " + (last_of(each_lines) or "It wrote nothing."))
        against.append("a commit did not pass by itself")
    nothing_compared = last_of(compare_lines, "No commits to compare")
    if compare_ended != 0:
        print("2. The comparison: IT DID NOT RUN to its end. It ended with %d." % compare_ended)
        against.append("the comparison did not run")
    elif nothing_compared:
        print("2. The comparison: IT COMPARED NOTHING. " + nothing_compared)
        against.append("the comparison compared nothing")
    else:
        print("2. The comparison: it ran. It has no pass or fail: read what stands under its heading.")
    if left_out:
        print("   Left out of it, as commits of another round: %d of %d." % (left_out, len(commits)))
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
