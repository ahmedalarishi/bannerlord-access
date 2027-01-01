"""A fresh clone of a repository at one commit, for a tool that builds or breaks there.

Usage: this file is not started by itself. check-each-commit.py and break-on-purpose.py,
which lie beside it, use it.
"""
import os
import shutil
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


def make_clone(repository, commit, folder, made):
    """Checks the commit out in a clone of its own. What was said where that failed, and otherwise nothing.

    The folder is made before git is asked. That fails where another run has just taken its name,
    and only after it does the folder stand in the list of those that this run made.

    A clone has a list of checkouts and an index of its own, so no run takes anything away that
    another one uses. The commit gets a branch, and that is a file: a clone of a repository whose
    branches are packed has empty folders alone under its refs. Something that clears empty
    folders out of the temp folder then takes refs away, and git sees no repository any more.
    """
    try:
        os.mkdir(folder)
    except OSError as error:
        return "%s: %s" % (error.strerror, folder)
    made.append(folder)
    for step, cwd in (
        (["git", "clone", "-q", "--shared", "--no-checkout", repository, folder], None),
        (["git", "checkout", "-q", "-B", "being-checked", commit], folder),
    ):
        done = run(step, cwd=cwd)
        if done.returncode != 0:
            return done.stdout.strip()[-200:]
    return ""


def remove_clones(made):
    """Removes the clones that a run made itself. A line for each that stays, as one does where a file in it cannot be removed."""
    for folder in made:
        shutil.rmtree(folder, ignore_errors=True)
    return ["%s could not be removed whole. Remove it by hand." % folder for folder in made if os.path.exists(folder)]


if __name__ == "__main__":
    raise SystemExit(__doc__)
