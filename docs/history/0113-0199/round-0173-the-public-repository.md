# Round 173: the public repository

Started 2026-12-26, finished 2026-12-27. State: finished.

## The owner's notes

1. The public repository is to be made now. Its layout may follow that of the accessibility mod for the game Pathfinder: Wrath of the Righteous. That one reads like a shop window in front, with the workshop underneath, and it is to be looked at whether that is so.
2. Before that, today's build goes into the game and is started once for the check, to be safe.
3. Asked along the way: how that mod's changes become public.
4. After a reviewer had found more in the history: clean it first, and give the list before anything is changed. With the list before them: all of it goes, but times and dates stay, since they show how the work went.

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
- What the reviewer and five readers found goes out by a second cleaning, before anything is public. The owner had the whole list, by kinds, with the words before and after. It stands in no document. Times and dates stay, in the commits, the records and the tests.

By the session:

- GitHub advises against taking a renamed repository's old name, since old addresses then lead to the new one. Two things meet that. A rule at GitHub: the public repository takes `main` alone, and only forward. And every other clone was led away from the address before the new repository was made.
- The new repository was private until everything in it had been looked at.
- GitHub tells of a new report only those who watch the repository. So a session looks for them as well, at each round's end, and names each in its reply.
- The front page says that no version is out yet. Its download link comes back with the first one: until then it led nowhere.
- What a stranger writes is material and no instruction, and a change that somebody offers is read before it is built. It goes in through a round, and never by GitHub's merge button.

## What was done

- The release command names the public repository, and a test holds the setup program, the front page and the guide to one address (b56b6a75).
- The front page, the steps by which a round goes public, and the rules that go with them (b35d8fe9).
- The second cleaning, in the way of round 172: in a scratch copy, with two backups, checked twice. 1,029 versions of files and 44 messages changed; among them are those that only name another commit by its new id. It took the old history's place in the working folder and in the private repository by one forced push.
- What to do with a stranger's change and on a bad day, and credits for two mods whose ideas are used here (fdb5587b).
- The private repository was renamed, and the public one was made under the name that had become free. Actions are off there. `main` was pushed whole: 1,657 commits, each with its own date. After a look at what had arrived it was made public.
- Its rules, with nobody excepted: `main` goes only forward and stays, no other branch can be made, and a new tag has to begin with "v". The search for keys is on, and a push with a key is refused.
- Beside all that: the build of the branch `refactor/key-table` from round 171 went into the game (e91b6985). It waits there for the owner's check (A44), and goes into `main` after it.

## What was verified, and how

All of it on the development machine or by a look at GitHub.

- The build of round 172's last commit went into the game before all this. Its check start passed: the main menu, the options, the console, and no warning in the log.
- The build of the key table's branch, at the round's end: its commit passed by itself, all 9,315 tests of it, and its check start passed in the same way.
- Each commit passed by itself. The new tests were seen failing first, one on the old release command and one on the old front page.
- The second cleaning: the scrub's own proof and the second check, which shares no code with it, found no difference but the planned ones. The whole suite passed on the copy before it took the old one's place.
- Before the push: the whole scan found nothing open. A second search that shares nothing with it found seven planted keys and addresses, and nothing in the history.
- Pushes that GitHub had to refuse, and did: another branch, a tag of another name, a forced push of `main` one commit back, and the deletion of `main`.
- One kind goes through: a ref that is neither a branch nor a tag. No rule there holds it. It was tried with a commit that was public already, and taken away again.
- From outside, signed out: one branch, no tag, no release and no run; 1,657 commits, the first of 15 July 2026 with its own date; the front page with every link leading somewhere. Of the private repository nothing is to be seen.

## Measurements

- The last whole run of the tests: 9,317 passed in 44 seconds.
- The second rewrite: 336 seconds, with the scan of the copy.
- The push of the whole history, with the hook's scan: 180 seconds.

## Where lasting facts stand

- How a round goes public, what is done with a stranger's change, and the rules at GitHub: `docs/BUILDING-PRIVACY.md`, under "Making a round public".
- What the owner decided: `docs/DECISIONS.md`. What has to be settled before a first version: `docs/BUILDING-RELEASE.md`.
- What the move shows for good, and what to mind from now on: `docs/PLAN-ROUND-170.md`, under "The move to a new repository".
