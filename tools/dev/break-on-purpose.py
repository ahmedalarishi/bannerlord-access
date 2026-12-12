"""Breaks each new rule once and requires its tests to fail.

A test that still passes when the rule it is said to protect is broken does not
protect that rule. After a round's tests pass, each new rule is changed to something
wrong, once, and its tests are run: they have to fail.

Usage:
  python tools/dev/break-on-purpose.py <clone> <breaks file> [<word> ...]

<clone> is a scratch clone of the repository. This script
changes source files in it and puts each back afterwards. It refuses to run on the
repository it lives in: a round that is cut off in the middle of a run must not leave
a broken rule in the real source.

The breaks file is Python and sets MUTATIONS: a list of
  (name, path, old text, new text, test class or name filter)
with paths relative to the clone. With words given, only the breaks whose name holds
one of them are run.

A break has to compile, and it has to change what the code does. Build the clone
once before the first run.
"""
import io
import os
import runpy
import subprocess
import sys
import time


def run(args, cwd):
    return subprocess.run(args, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")


def main():
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    clone = os.path.abspath(sys.argv[1])
    own = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    if os.path.normcase(clone) == os.path.normcase(own):
        raise SystemExit("Refused: this is the repository the script lives in. Point it at a scratch clone.")
    if not os.path.isdir(os.path.join(clone, ".git")) and not os.path.isfile(os.path.join(clone, ".git")):
        raise SystemExit("Refused: %s is not a git checkout." % clone)

    # A test's name can hold a character that the console's code page does not have: a
    # theory over infinity is shown with its sign. It is written as its number, and the
    # run goes on. Without this a run of many breaks ended on writing one name.
    sys.stdout.reconfigure(errors="backslashreplace")

    mutations = runpy.run_path(sys.argv[2])["MUTATIONS"]
    only = sys.argv[3:] or None
    results = []
    for name, path, old, new, tests in mutations:
        if only and not any(word in name for word in only):
            continue
        full = os.path.join(clone, path)
        raw = io.open(full, encoding="utf-8", newline="").read()
        crlf = "\r\n" in raw
        text = raw.replace("\r\n", "\n")
        if text.count(old) != 1:
            results.append((name, "NOT APPLIED: the text to change is there %d times" % text.count(old)))
            print("%-62s %s" % results[-1])
            sys.stdout.flush()
            continue
        verdict = "?"
        try:
            mutated = text.replace(old, new)
            io.open(full, "w", encoding="utf-8", newline="").write(mutated.replace("\n", "\r\n") if crlf else mutated)
            started = time.time()
            build = run(["dotnet", "build", "tests/BannerlordAccess.Tests", "-c", "Debug", "--no-restore", "-v", "q"], clone)
            built = time.time()
            if "Build succeeded" not in build.stdout:
                errors = [line for line in build.stdout.splitlines() if " error " in line][:2]
                verdict = "DID NOT BUILD: " + " | ".join(error[-150:] for error in errors)
            else:
                test = run(["dotnet", "test", "tests/BannerlordAccess.Tests", "-c", "Debug", "--no-build", "--filter", "FullyQualifiedName~" + tests], clone)
                summary = [line for line in test.stdout.splitlines() if "Failed!" in line or "Passed!" in line]
                failed = [line.strip() for line in test.stdout.splitlines() if line.strip().startswith("Failed ")]
                verdict = (("caught by %d: " % len(failed)) + ", ".join(f.split(".")[-1].split(" [")[0] for f in failed[:2])) if failed \
                    else "NOT CAUGHT: " + (summary[-1].strip()[:70] if summary else "no summary")
                verdict = "(build %.1f s, tests %.1f s) %s" % (built - started, time.time() - built, verdict)
        finally:
            io.open(full, "w", encoding="utf-8", newline="").write(raw)
            os.utime(full, None)
        results.append((name, verdict))
        print("%-62s %s" % results[-1])
        sys.stdout.flush()

    print("--- %d mutations, %d caught" % (len(results), sum(1 for _, verdict in results if " caught by " in verdict)))


if __name__ == "__main__":
    main()
