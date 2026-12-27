# Round 173: the public repository

Started 2026-12-26. State: open.

## The owner's notes

1. The public repository is to be made now. Its layout may follow that of the accessibility mod for the game Pathfinder: Wrath of the Righteous. That one reads like a shop window in front, with the workshop underneath, and it is to be looked at whether that is so.
2. Before that, today's build goes into the game and is started once for the check, to be safe.
3. Asked along the way: how that mod's changes become public.

## How the other mod does it

Read on 2026-12-26 from its public pages, signed out.

- It is as the owner read it. There is one public repository: a front page for players, an installer, two releases and a site made from its documents, and underneath the whole source with every commit.
- The work goes straight to the main branch. Of the last 100 pushes 86 could be timed, and each was public within a minute of its commit. 77 of 85 pushes held one commit.
- One check before a commit is to be seen: that the mod builds. The one workflow there makes the site.
- Players choose in the installer between the newest release and the newest state of the main branch.
- Problems are reported as issues. Anybody can offer a change: three were taken in, and one is open.

## What was decided

By the owner:

- The public repository takes the present name. The private one is renamed first, and stays private.
- New work goes public at each round's end, after one more reading of every new line. The private repository takes every checkpoint at once, as before.
- Everybody can report problems there and offer changes. Nothing goes in without the owner.

By the session:

- GitHub advises against taking a renamed repository's old name, since old addresses then lead to the new one. A rule at GitHub meets that: the public repository takes `main` alone, and only forward. So an old copy of the folder can bring nothing in.
- The front page says that no version is out yet. Its download link comes back with the first one: until then it led nowhere.

## Progress

- 2026-12-26: the build of 9b12d420 went into the game. Its check start passed, with no warning.
- The documents are written: the front page, the steps by which a round goes public, and the rules in `CLAUDE.md`.
- A reviewer who had no part in cleaning the history reads what would be public, before it is.
- To come: the private repository is renamed, the public one is made empty, its rules are set, and `main` is pushed.
