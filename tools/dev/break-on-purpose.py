"""Breaks each new rule once and requires its tests to fail.

A test that still passes when the rule it is said to protect is broken does not
protect that rule. After a round's tests pass, each new rule is changed to something
wrong, once, and its tests are run: they have to fail.

Usage:
  python tools/dev/break-on-purpose.py [--at-once <number>] <clone> <breaks file> [<word> ...]

<clone> is a scratch clone of the repository. This script
changes source files in it and puts each back afterwards. It refuses to run on the
repository it lives in: a round that is cut off in the middle of a run must not leave
a broken rule in the real source. In a clone such a run does leave one, and after it a
break that no test reads looks caught. So the clone's files have to be as its last commit
has them, and no break is planted in a file that git does not know: nobody would see what
was left in it. Any other file that git does not know does not count. Two runs at the same
time in one clone would see each other's breaks: start one after the other.

The breaks file is Python and sets MUTATIONS: a list of
  (name, path, old text, new text, test class or name filter)
with paths relative to the clone. With words given, only the breaks whose name holds
one of them are run. Where a file does not really lie in the clone, no break is run at all.

A break has to compile, and it has to change what the code does. Build the clone
once before the first run. At the start the tests of all breaks are run with nothing
broken, in the clone and in each copy of it. Where they do not pass, no break is run: each
would look caught. A break is caught where the tests' result says "Failed!" and dotnet
ends with an error. Where the two do not say the same, as after a run that broke off, the
line tells both, and the break does not count as caught.

Ctrl+C ends the run: no further break is begun, and those that run put their files back
and get no line. Wait for that. A window that is closed before leaves a break in the clone.

With --at-once 2 or more, so many breaks run side by side: one in the clone, and each
other in a fresh copy of it. The script makes the copies beside the clone, as
<clone>.copy2 and so on, builds each once, and removes them when the run is over. One that
it cannot remove whole is named. Where something has such a name already, it stays, and no
break is run. A copy is made from the clone's last commit, so here a file that git does not
know yet counts as well. The lines come in the order of the breaks file, however the runs end.
"""
import argparse
import concurrent.futures
import io
import os
import queue
import runpy
import sys
import time

# The folder of a script is not searched where Python runs isolated, as the tests run it.
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from fresh_clone import make_clone, refuse_what_is_there, remove_clones, run  # noqa: E402

PROJECT = "tests/BannerlordAccess.Tests"


def read_arguments():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--at-once", type=int, default=1, metavar="NUMBER", help="how many breaks run side by side")
    parser.add_argument("clone", help="a scratch clone of the repository, built once")
    parser.add_argument("breaks", help="the breaks file")
    parser.add_argument("words", nargs="*", help="only the breaks whose name holds one of them")
    arguments = parser.parse_args()
    if arguments.at_once < 1:
        parser.error("argument --at-once: a number from 1 on")
    return arguments


def real(path):
    """Where a path leads in the end, through two dots and through links, in one case of the letters."""
    return os.path.normcase(os.path.realpath(path))


def refuse_what_lies_elsewhere(mutations, folders):
    """Ends the script before anything is written where a break's file does not lie in each folder that it may be planted in."""
    elsewhere = [
        "  %s: %s" % (name, path) for name, path, *_ in mutations
        if not all(real(os.path.join(folder, path)).startswith(os.path.join(real(folder), "")) for folder in folders)]
    if elsewhere:
        raise SystemExit("Refused: a break is planted in the clone alone. Name its file by the way there from the clone's folder.\n" + "\n".join(elsewhere))


def refuse_what_no_commit_has(clone, copies, mutations):
    """Ends the script where git says that the clone's files are not as its last commit has them, or that it does not know the file of a break.

    Of a break that was left in a file that it does not know, git would say nothing.
    """
    said = [line for line in run(["git", "status", "--porcelain", "-z", "--untracked-files=normal", "--ignored"], clone).stdout.split("\0") if line]
    changed = [line for line in said if line[:2] != "!!" and (copies or line[:2] != "??")]
    if changed:
        raise SystemExit(
            "Refused: the clone's files have to be as its last commit has them. A run that was cut off can have left its break in one, "
            "and a copy is made from that commit. Commit them in the clone, or put them back. Git says:\n" + "\n".join(changed[:5]))
    # What is left are files that git does not know or passes over, and whole folders of them. Its own folder it does not name.
    not_known = tuple(os.path.join(real(clone), os.path.normcase(name), "") for name in [".git"] + [line[3:] for line in said])
    unknown = ["  %s: %s" % (name, path) for name, path, *_ in mutations if os.path.join(real(os.path.join(clone, path)), "").startswith(not_known)]
    if unknown:
        raise SystemExit(
            "Refused: git does not know the file of a break, so nobody would see a break that was left in it. Commit it in the clone.\n" + "\n".join(unknown))


def why_no_build(output):
    """The first two errors of a build. The build says each twice, and puts the project's path behind it: neither is repeated here."""
    errors = []
    for line in output.splitlines():
        error = (line.rsplit(" [", 1)[0] if line.rstrip().endswith("]") else line).strip()
        if " error " in error and error not in errors:
            errors.append(error)
    return " | ".join(error[-150:] for error in errors[:2])


def tried(folder, tests):
    """Builds a folder and runs these tests there. What they say of it as a break, in one line."""
    started = time.time()
    build = run(["dotnet", "build", PROJECT, "-c", "Debug", "--no-restore", "-v", "q"], folder)
    built = time.time()
    if "Build succeeded" not in build.stdout:
        return "DID NOT BUILD: " + why_no_build(build.stdout)
    test = run(["dotnet", "test", PROJECT, "-c", "Debug", "--no-build", "--filter", "FullyQualifiedName~" + tests], folder)
    lines = [line.strip() for line in test.stdout.splitlines()]
    summary = [line for line in lines if "Failed!" in line or "Passed!" in line]
    one_failed = any("Failed!" in line for line in summary)
    if summary and one_failed != (test.returncode != 0):
        verdict = "NOT CLEAR: dotnet ended with %d, and the tests' result is: %s" % (test.returncode, summary[-1][:70])
    elif one_failed:
        failed = [line for line in lines if line.startswith("Failed ")]
        verdict = ("caught by %d: " % len(failed)) + ", ".join(f.split(".")[-1].split(" [")[0] for f in failed[:2])
    elif summary:
        verdict = "NOT CAUGHT: " + summary[-1][:70]
    else:
        # A filter that names no test ends without a result. That is no break that the tests let through.
        none = [line.split(" in ")[0] for line in lines if "No test matches" in line]
        verdict = "NO TEST RAN: " + (none[0][:110] if none else "the run gave no result line")
    return "(build %.1f s, tests %.1f s) %s" % (built - started, time.time() - built, verdict)


def refuse_what_fails_unbroken(mutations, folders):
    """Ends the script where the tests of the breaks do not pass in each folder as it is: there every break would look caught."""
    tests = "|FullyQualifiedName~".join(sorted({mutation[4] for mutation in mutations}))
    with concurrent.futures.ThreadPoolExecutor(len(folders)) as side_by_side:
        for folder, said in zip(folders, side_by_side.map(tried, folders, [tests] * len(folders))):
            if " NOT CAUGHT: " not in said:
                raise SystemExit(
                    "Nothing was run. The tests of the breaks have to pass with nothing broken, and in %s they do not: %s" % (os.path.basename(folder), said))


def broken(folder, mutation):
    """Changes one rule in a folder, runs its tests there, and puts the file back. What came of it."""
    _, path, old, new, tests = mutation
    full = os.path.join(folder, path)
    if not os.path.isfile(full):
        return "NOT APPLIED: there is no such file"
    with io.open(full, encoding="utf-8", newline="") as source:
        raw = source.read()
    crlf = "\r\n" in raw
    text = raw.replace("\r\n", "\n")
    if text.count(old) != 1:
        return "NOT APPLIED: the text to change is there %d times" % text.count(old)
    try:
        mutated = text.replace(old, new)
        with io.open(full, "w", encoding="utf-8", newline="") as source:
            source.write(mutated.replace("\n", "\r\n") if crlf else mutated)
        return tried(folder, tests)
    finally:
        with io.open(full, "w", encoding="utf-8", newline="") as source:
            source.write(raw)
        os.utime(full, None)


def make_copies(clone, folders, made):
    """Makes each folder a fresh copy of the clone's last commit and builds it once, all side by side. Each that was made comes into the list."""

    def make(folder):
        # A fresh clone begins at the commit that its original stands at, so nobody has to ask for its name.
        trouble = make_clone(clone, "HEAD", folder, made)
        if trouble:
            return "it could not be made: " + trouble
        build = run(["dotnet", "build", PROJECT, "-c", "Debug", "-v", "q"], folder)
        return "" if "Build succeeded" in build.stdout else "it did not build: " + why_no_build(build.stdout)

    with concurrent.futures.ThreadPoolExecutor(len(folders)) as side_by_side:
        troubles = list(side_by_side.map(make, folders))
    for folder, trouble in zip(folders, troubles):
        if trouble:
            raise SystemExit("Nothing was run. The copy %s: %s" % (os.path.basename(folder), trouble))


def in_order(side_by_side, most, work, items):
    """What came of each item, in the items' order. So many are worked on at once.

    An interrupt reaches the thread that this runs in, and this thread alone begins the work on an item: so none is
    begun after it. On Windows nobody hears an interrupt in a wait without an end, and so each wait here is a short one.
    """
    begun = []
    for number in range(len(items)):
        while len(begun) <= number or not begun[number].done():
            running = [one for one in begun if not one.done()]
            if len(running) < most and len(begun) < len(items):
                begun.append(side_by_side.submit(work, items[len(begun)]))
            else:
                concurrent.futures.wait(running, timeout=0.2, return_when=concurrent.futures.FIRST_COMPLETED)
        yield begun[number].result()


def main():
    arguments = read_arguments()
    clone = os.path.abspath(arguments.clone)
    own = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    if real(clone) == real(own):
        raise SystemExit("Refused: this is the repository the script lives in. Point it at a scratch clone.")
    if not os.path.isdir(os.path.join(clone, ".git")) and not os.path.isfile(os.path.join(clone, ".git")):
        raise SystemExit("Refused: %s is not a git checkout." % clone)

    # A test's name can hold a character that the console's code page does not have: a
    # theory over infinity is shown with its sign. It is written as its number, and the
    # run goes on. Without this a run of many breaks ended on writing one name.
    sys.stdout.reconfigure(errors="backslashreplace")

    mutations = [
        mutation for mutation in runpy.run_path(arguments.breaks)["MUTATIONS"]
        if not arguments.words or any(word in mutation[0] for word in arguments.words)]
    copies = ["%s.copy%d" % (clone, number) for number in range(2, min(arguments.at_once, len(mutations)) + 1)]
    refuse_what_lies_elsewhere(mutations, [clone] + copies)
    refuse_what_is_there(copies)
    refuse_what_no_commit_has(clone, copies, mutations)
    free = queue.Queue()

    def one(mutation):
        folder = free.get()
        try:
            return broken(folder, mutation)
        finally:
            free.put(folder)

    made = []
    told = caught = 0
    try:
        if copies:
            make_copies(clone, copies, made)
        if mutations:
            refuse_what_fails_unbroken(mutations, [clone] + copies)
        for folder in [clone] + copies:
            free.put(folder)
        with concurrent.futures.ThreadPoolExecutor(1 + len(copies)) as side_by_side:
            try:
                for mutation, said in zip(mutations, in_order(side_by_side, 1 + len(copies), one, mutations)):
                    told += 1
                    caught += " caught by " in said
                    print("%-62s %s" % (mutation[0], said), flush=True)
            except KeyboardInterrupt:
                print("--- interrupted: %d of %d mutations have a line, %d caught. No other is begun. Wait until each file is put back." % (
                    told, len(mutations), caught), flush=True)
                raise SystemExit(1)
    finally:
        for stays in remove_clones(made):
            print(stays, flush=True)

    print("--- %d mutations, %d caught" % (len(mutations), caught))


if __name__ == "__main__":
    main()
