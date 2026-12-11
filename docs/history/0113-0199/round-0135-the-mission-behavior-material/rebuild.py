"""Rebuild a branch's commits from one commit on (round 135, on the owner's word).

That commit gets one text in one file changed, and every later commit keeps its own tree
exactly. Messages, authors, committers and dates are copied byte for byte. Only git's
plumbing is used, with no checkout. A commit hook would not run for such commits; in
round 135 the repository had none, only the hook before a push. Round 135 used it once:
one commit of its record named two files a commit before they existed.

Usage:
  python rebuild.py <repo> <base> <branch> <commit> <path> <old text file> <new text file> <backup branch>

It refuses unless the old text occurs exactly once in that commit's file. At the end it
prints every old and new commit with whether their trees are equal, moves the branch
(only if it still points where it pointed at the start) and leaves a backup branch at the
old head. Nothing is pushed.
"""
import os
import subprocess
import sys
import tempfile


def git(repo, *args, data=None, env=None):
    result = subprocess.run(["git", "-C", repo] + list(args), input=data, capture_output=True, env=env)
    if result.returncode != 0:
        sys.exit("git " + " ".join(args) + " failed: " + result.stderr.decode("utf-8", "replace"))
    return result.stdout


def text(repo, *args):
    return git(repo, *args).decode("utf-8").strip()


def main():
    repo, base, branch, target, path, old_file, new_file, backup = sys.argv[1:9]
    old = open(old_file, "rb").read().rstrip(b"\r\n")
    new = open(new_file, "rb").read().rstrip(b"\r\n")
    head = text(repo, "rev-parse", "refs/heads/" + branch)
    commits = text(repo, "rev-list", "--reverse", base + ".." + head).split()
    target = text(repo, "rev-parse", target)
    if target not in commits:
        sys.exit("the commit is not on the branch above the base")
    start = commits.index(target)
    parent = text(repo, "rev-parse", target + "^")

    content = git(repo, "show", target + ":" + path)
    if content.count(old) != 1:
        sys.exit("the old text occurs %d times in the commit's file" % content.count(old))
    blob = git(repo, "hash-object", "-w", "--stdin", data=content.replace(old, new)).decode().strip()

    pairs = []
    for commit in commits[start:]:
        tree = text(repo, "rev-parse", commit + "^{tree}")
        if commit == target:
            index = os.path.join(tempfile.mkdtemp(), "index")
            env = dict(os.environ, GIT_INDEX_FILE=index)
            git(repo, "read-tree", tree, env=env)
            git(repo, "update-index", "--cacheinfo", "100644," + blob + "," + path, env=env)
            tree = git(repo, "write-tree", env=env).decode().strip()

        raw = git(repo, "cat-file", "commit", commit)
        headers, message = raw.split(b"\n\n", 1)
        people = {}
        for line in headers.decode("utf-8").split("\n"):
            key, _, value = line.partition(" ")
            if key in ("author", "committer"):
                name, _, rest = value.partition(" <")
                mail, _, when = rest.partition("> ")
                people[key] = (name, mail, when)
        env = dict(os.environ,
                   GIT_AUTHOR_NAME=people["author"][0], GIT_AUTHOR_EMAIL=people["author"][1], GIT_AUTHOR_DATE=people["author"][2],
                   GIT_COMMITTER_NAME=people["committer"][0], GIT_COMMITTER_EMAIL=people["committer"][1], GIT_COMMITTER_DATE=people["committer"][2])
        made = git(repo, "commit-tree", tree, "-p", parent, data=message, env=env).decode().strip()
        pairs.append((commit, made))
        parent = made

    same_trees = 0
    for commit, made in pairs:
        equal = text(repo, "rev-parse", commit + "^{tree}") == text(repo, "rev-parse", made + "^{tree}")
        equal_messages = git(repo, "cat-file", "commit", commit).split(b"\n\n", 1)[1] == git(repo, "cat-file", "commit", made).split(b"\n\n", 1)[1]
        same_trees += equal
        print(commit[:7], "->", made[:7], "tree", "same" if equal else "CHANGED", "message", "same" if equal_messages else "CHANGED")
    print("%d commits rebuilt, %d with the same tree" % (len(pairs), same_trees))

    git(repo, "branch", backup, head)
    git(repo, "update-ref", "refs/heads/" + branch, parent, head)
    print("branch", branch, "now at", parent[:7], "; backup", backup, "at", head[:7])


if __name__ == "__main__":
    main()
