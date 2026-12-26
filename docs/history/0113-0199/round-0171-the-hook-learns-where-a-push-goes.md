# Round 171: the hook learns where a push goes, and every class of the scan refuses a push

Started 2026-12-26, finished 2026-12-26. State: finished.

## The owner's notes

1. By the owner's word in round 170, this round builds what needs no decision about GitHub: the hook before a push goes by where the push goes, and the two scripts that ask the same blind question are mended with it.
2. The scan's class "worth a look" refuses a push too, in the hook and in the script for the three checks. What is harmless is entered as accepted, with its reason, as in the other classes.
3. Nothing is downloaded: the newer .NET waits.
4. While the round ran, on a file in the git folder in place of the git setting: they do not mind it, but the critical reader is to say whether it is the best way or there is another one.
5. While the round ran, on the way the hook starts the scan: the critical reader is to be asked for a better one.
6. While the round ran, on the tests: a whole run takes much longer than at the end of the round before, and brings little for it. The aim was to make it shorter. Find out what happened, and bring it down, with helpers where that serves.

## What was done

- The scan ends well only when nothing is open, in every class. How it ends and what its last line says are one answer now, given at one place. The option that let a class pass is gone. The scan of the copy that a scrub makes ends the same way.
- The scan before a push goes by where the push goes. Git tells its hook the remote's name and address, and for every branch and tag what is sent and what the remote has there. The hook hands that to the scan, which reads what is sent and not there.
- For a branch or tag that is new at the remote, git has nothing to hand over. There the scan asks the remote for its branches and tags. Where it does not answer, all that is pushed is read, and the report says so.
- The scan looks at more of what a push sends: a file that only gets another name, by that name; the object itself where another one stands in for it here (`git replace`), since a push sends the object; what stands in a commit's head, as the text of a signed tag does after its merge; and a merge against each of its parents, whatever the settings say of merges.
- `tools/dev/checks-before-push.py` asks git itself which commits the push sends, at a push that only pretends. Where a push goes hangs on a dozen settings, and the script knew one of them. It refuses where git would not push, and where nothing is known here of what the remote has.
- `tools/compare-commits.ps1` compares the commits that it is handed, or a round, or a range. It no longer looks for them by itself: one script knows where a push goes.
- Git starts the hook through a small file in the git folder, a copy of `tools/hooks/starter`. It starts the main folder's hook wherever the push is made, and refuses the push where the copy is an older one. The git setting that named the hooks' folder is gone. The script for the three checks looks first whether today's scan would start at the push.
- The hook builds the scan's program and starts it with one command, and goes by the scan's result alone. Before, Windows PowerShell and two scripts stood between, and each had to hand on how the scan ended.
- Neither the scan nor the script for the three checks lets git ask for a name or a password: nobody would see the question, and git would wait for good.
- Every tool script stops at its first error, and a guard holds that now. A look that failed can read as a clean one otherwise.
- The tests' time. What made it grow was this round's own work: its tests of a push and of the scan started programs, git most of all, and a start is the slow part on Windows. A whole run started 1,533 programs at the end of round 170 and 2,611 after this round's first nine commits. It starts 668 now.
- What brought it down, with no test passed over. A test's small repository is written by hand, commits and remotes too, and git is asked only what a test wants to know of git. One PowerShell or one Python runs all cases of a class. The two scripts that build have a stand-in for dotnet in all cases but one. The listening scenes are rendered only where their files are written, and the codes are measured on a few short sounds. The tests run without a domain of their own. The classes that start programs begin first.
- A guard counts the programs that a run starts, those of the scripts too, and holds the number. So it cannot grow again unseen.
- The tests' memory check had failed twice without a known cause, in rounds 146 and 169. The cause is found. The runtime hands memory to a thread by the piece, and its counter leaves out what is still at hand. A full collection that runs beside the program takes that rest away when it ends, and does not tell the counter. So code that takes nothing seemed to have taken what was left of the piece. A small collection goes before each measuring now, and a test has a full one end while it measures.
- On a branch of its own, `refactor/key-table`: the mod's table of keys is made about eight times as fast. It looks up who else waits for a key, and no longer goes through every action for every key. What it holds is the same. The tests make it thousands of times in a run.
- The round's commits: `git log --grep="^Round 171:"`.

## What was decided

- By the owner: the class "worth a look" counts wherever the scan runs, before a push, by hand and over the two files of a release. `docs/DECISIONS.md` has it.
- By the owner, and then by the critical reader whom they asked: the file in the git folder is the best way. The setting is read from the folder where the push is made. So a second working folder on an older commit ran that commit's hook, and a push from outside of any folder ran none, both without a word. With a whole path the setting names this machine. For the whole computer it reaches every other project too.
- By the owner: next, the history is read for what would tell of a person or a computer once it is public. The list goes to the owner in the session and stands in no document. This round changed nothing of it.
- By the session: "what the remote has" means its branches and tags. GitHub keeps names of its own for every pull request. To leave those out reads more, never less.
- By the session, on the critical reader's word: the faster table of keys stays on its branch. It changes the mod's own code and nothing that a player meets, so by the project's rule it waits for the owner's check in the game (A44).
- By the session: the hook starts the scan with `dotnet run`. The critical reader would have built and started in two commands, since a settings file beside the scan's project can put words of its own in front. There is no such file, and one command needs less in the hook and in its tests.

## The critical reading

- One critical reader, on Fable 5.2 at its highest effort, read the round's first five commits and tried them in small repositories of its own. It brought 14 findings. Ten are mended in this round, four are left and named below.
- The weightiest three. An object that `git replace` stands in for was sent unread. The hook was read from the folder where the push is made. And the script for the three checks said "Nothing to check" where a push sent a commit: with a second address to push to, with another remote for pushing than the one that is followed, and with "--to origin main" while another branch was checked out.
- Asked again by the owner's wish, it weighed the file in the git folder against six other ways. It asked for two changes, and both are built: the file compares itself with the main folder's, and the script looks for it before its checks.
- Asked a third time, on the hook's start of the scan, it weighed three ways without PowerShell. It asked for a look at the scan's result beside its end: a scan that something ended in the middle would let a push through. That is built.
- Asked a fourth time, it read every commit of the work on the tests' time. It found one rule that had lost its test there: that a script stops at its first error. The tests' own driver sets that for every script, so a case that runs through it shows nothing. The guard over the scripts is the answer.
- In a second part of that reading it found four more places. No test held any more how a scrub ends, which is the last word before a history is replaced. The small repositories remembered no remote, so the rule that such a memory counts for nothing had lost its test. Their commits had one time and no zone, so a scrub that lost either would have read the same. And a script could have set the stop at an error aside further down.
- All four are mended: each fault was put into the code before the mend, where no test saw it, and after it, where one does.
- Asked a fifth time, it read the mends and what came after them. One more rule had lost its test: that a listening scene plays what its spoken words say, such as a sound on the left after "Left.". Seven scenes had it no more. They have it again, and without rendering anything. Its smaller points are built too: a script cannot set the stop at an error aside in another spelling either, and the guard over the programs counts what the scan itself starts.

## What was verified, and how

- Every rule was seen failing first. Of the tests of the first four pieces, 3 of 29, 24 of 26, 16 of 21 and 4 of 15 failed before the code was there. Of those of the mends, 2 of 16, 4 of 24, 19 of 27, 6 of 14 and 12 of 34. For the second piece a stand-in with the old behavior took the new class's place, so that the tests could be built.
- Every rule of the scan and its hook was broken on purpose in a scratch clone: 110 breaks. Two were caught by no test at first. One showed a word in the script that did nothing, and the word went. The other showed a test that did not look closely enough, and the test was mended and catches it.
- Tried in small repositories, and not taken from a document alone: what git hands to the hook for a new branch, a known one, a deleted one, a tag and a push to an address; that git writes the name of what is pushed as it was typed, spaces and all; how git ends for an id that is not here; that a push that only pretends runs the hook too; and what such a push says of each branch.
- The hook and its starter were also run by two other versions of git, from the main folder and from a second one on an older commit.
- For the tests that were made faster, each piece's rules were broken on purpose, before the old tests and before the new ones. What the old ones caught the new ones catch. Where a rule had lost its test on the way, the critical reading found it, and it has one again. One fault neither catches, and `docs/BACKLOG.md` names it: the script that looks through a log no longer asks Windows for the folder of the documents.
- The faster table of keys was held against the old way over the catalog as it is and over 300 drawn sets of keys, some chosen by a player and some changed by the game. Eight breaks, all caught, two of them by tests that were missing before.
- Against GitHub itself: the round's first push went through the new hook. The scan named the 33 file versions and 5 commits that it sent. A pretended push of a branch that is new there asked GitHub what it has, and found nothing to send.
- The case that all this is for, rehearsed with a folder on this machine as the new, empty repository: the whole history was pushed there from a clone whose first remote had every commit already. The new hook read 8,119 file versions and 1,617 commits before it let them go. The old hook, tried in the same way, read none, said "nothing open", and all 1,617 commits arrived.
- Not verified: a first push into another repository on GitHub itself, which is due at the move, and a push that is started from a program with a git of its own.
- On `main` no code of the mod was changed, so the build in the game's folder stays round 169's. The branch's build is not there yet: it and its check start come before the owner's check.

## Measurements

- The last whole run of the tests: 9,272 passed in 57 seconds, with two other jobs beside it.
- A whole run of the tests, each alone on the machine and in turn. At the end of round 170: 64 seconds, 1,533 programs, 485 processor seconds, 9,164 tests. After this round's first nine commits: 81 seconds, 2,611 programs, 579 processor seconds, 9,225 tests. Now, once and with the pass over the history and a scan beside it: 57 seconds, 668 programs, 313 processor seconds, 9,272 tests. A run alone on the machine was not measured any more.
- The whole scan: 113 seconds. The round's first push, with its scan: 6 seconds. The first push of the whole history into a new repository: 104 seconds.

## What was seen and left

- Six more pieces for the time of the tests are written and not tried yet. `docs/BACKLOG.md` names them. No commit has them.
- The scan does not look at the names of branches and tags.
- More than about 800 branches and tags in one push, or at the remote of a new branch, are too many for one command line. The scan then refuses, with a reason that misleads. This project's remote has two branches and no tag.
- The scan's program does not build in a repository with git's long ids or its newer store of names, so every push there is refused. The project has neither.
- Two things that this project does not have are looked at less closely: the file names behind a tag that names a folder and no commit, and the inside of an archive in a commit, which is read as bytes.
- Section 7 of `docs/CODE-REVIEW-ROUND-169.md`: its first point and one of its smaller ones are mended, and half of the sixth. The others are open.

## Where lasting facts stand

- What the scan before a push reads, how a clone is set up for it, and which pushes run no hook: `docs/BUILDING-PRIVACY.md`.
- The two scripts: `docs/BUILDING.md`.
- The order of what may come, and which traps are mended: `docs/PLAN-ROUND-170.md`.
