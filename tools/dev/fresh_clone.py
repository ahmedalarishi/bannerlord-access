"""A fresh clone of a repository at one commit, for a tool that builds or breaks there.

Usage: this file is not started by itself. check-each-commit.py and break-on-purpose.py,
which lie beside it, use it.
"""
import os
import subprocess


def run(args, cwd=None):
    return subprocess.run(args, cwd=cwd, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, universal_newlines=True, encoding="utf-8", errors="replace")


def refuse_what_is_there(folders):
    """Ends the script before it makes the first clone where something has one of their names: a run removes only what it made itself."""
    there = [folder for folder in folders if os.path.lexists(folder)]
    if there:
        raise SystemExit(
            "Refused: the names of the clones that this run would make and remove again are taken: %s. "
            "An earlier run can have left them. Remove what nobody needs." % ", ".join(there))


def make_clone(repository, commit, folder):
    """Checks the commit out in a clone of its own. What git said where that failed, and otherwise nothing.

    A clone has a list of checkouts and an index of its own, so no run takes anything away that
    another one uses. The commit gets a branch, and that is a file: a clone of a repository whose
    branches are packed has empty folders alone under its refs. Something that clears empty
    folders out of the temp folder then takes refs away, and git sees no repository any more.
    """
    for step, cwd in (
        (["git", "clone", "-q", "--shared", "--no-checkout", repository, folder], None),
        (["git", "checkout", "-q", "-B", "being-checked", commit], folder),
    ):
        done = run(step, cwd=cwd)
        if done.returncode != 0:
            return done.stdout.strip()[-200:]
    return ""


if __name__ == "__main__":
    raise SystemExit(__doc__)
