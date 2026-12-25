# Round 170: checks on GitHub, and the move to a new repository, as research and a plan

Started 2026-12-25, finished 2026-12-26. State: finished. Research, a plan and one trial: nothing was built into the project.

## The owner's notes

1. Once the sweep's work has stopped: how GitHub's own machines could run the project's checks, in the most efficient and the most private and secure way with the present setup, and whether that would be faster or a shortcut.
2. The move to a new repository is thought of as coming before that. Nothing of it is decided: the owner wants to understand a good plan first.
3. At round 169's end: when the work gets there, research comes first.
4. After the plan was put to them: it was never meant that all checks go to GitHub. The development machine stays the main checker, and where a check would take long, GitHub also runs checks at the same time.
5. Asked along the way: how the accessibility mod for a Pathfinder game uses its public repository, as a shop window or as the workshop.
6. Asked about the trial once more: it may run now. The numbers looked large, and the work is to go on beside it, with no wait of hours.

## What was done

- Two helpers on Opus read, and changed nothing. One read GitHub's own documents: its machines, prices, limits and settings, and what is visible to whom. The other read the build and the tests for what depends on the machine they run on.
- The session held the main claims of both against GitHub's pages and against the code, and read the present repository's settings on GitHub. Nothing was changed there.
- A plan was drafted. The critical reviewer on Fable 5.2 at its highest effort read it against both reports, the repository and GitHub's pages, and found sixteen things. The session checked the main ones and rewrote the plan.
- After the owner's fourth note the plan was reshaped around shared checks, and the reviewer read it again: nine more things.
- The trial ran, in a private repository made for it. Its commits were checked on the development machine first, and the privacy scan read the trial's own commits before the push. The history under them had passed the scan at its own pushes.
- The plan then took the measured times, and the reviewer read it a third time. It found the arithmetic right, and six places where the text concluded more than six runs of one day carry.
- The mod in question 5 uses its repository as the workshop, with releases on top. Read on its public pages, and answered in the session.
- The plan is `docs/PLAN-ROUND-170.md`. The round's commits: `git log --grep="^Round 170:"`.

## What the trial showed

- Six runs of a healthy commit on GitHub's machine for private repositories, with 2 processors and 8 GB: all passed, 9,164 tests each.
- A job took 2 minutes 46 seconds to 4 minutes 45 seconds, and 3 minutes 45 in the mean. The session's estimate had been 9 to 16 minutes.
- Three commits that fail on purpose, a build that breaks, a warning and a failing test: each job went red, and each log names the fault.
- Every job had a machine within three seconds, also when eight started at once.
- Of the causes that the plan lists for a red run, none of those that could show did.
- It took nine minutes on the clock, and 31 of the 1,200 included minutes by the jobs' own times.
- What follows, calculated from the last month's 133 pushes: shared checks pay in the private repository. They start to pay at five commits. Of 28 hours of checking, about 16 would have gone, for the free minutes and 25 to 33 dollars. Within the free minutes alone it is about 5 hours.

## What the plan says, in short

- The development machine stays the main checker. On a long stack GitHub takes the newest commits at the same time, after the privacy scan, and the two work toward each other. The development machine judges every failure.
- It is no shortcut: no check goes away, and one commit takes about four minutes there, where the development machine gets through one in a little over a minute. GitHub runs twenty at once, and that is the gain.
- The privacy scan, the comparison of the commits and everything that needs the game stay on the owner's computer.
- The move to a public repository cannot be taken back. The plan lists what it shows for good, what the owner judges before it, its steps, and two traps: the name and the hook.

## What the critical readings changed

- The draft made the public push at every round's end, as a buffer. That buffer would be a few hours. The plan now asks what a public repository is for: a shop window that moves on the owner's word, or the workshop.
- The draft held "about a hundred runs a month" against 1,460 commits. A second net runs once for each push, and the last month had 134.
- The hook's mend has to go by what the remote itself answers at the push, for the branch that is pushed to. Two scripts ask the same blind question: `tools/dev/checks-before-push.py` and `tools/compare-commits.ps1`.
- The .NET version in use ran out of support in November 2026, and GitHub's machines drop such a version after about half a year.
- The move shows more than the draft said: what the living documents say beside the old record.
- From the second reading: a stack is not shared out beforehand by an estimate. Both machines work from their own end, so no stack takes longer than today. GitHub stops all jobs when one fails, unless told otherwise. And trust in a pass is earned with failures planted on purpose, and kept by checking one commit of GitHub's share here in every stack.
- From the third reading: within the free minutes the proposals promised more than fits, since a second net draws on the same minutes. Five commits is only where sharing starts to pay, so from how long a check on GitHub joins in is put to the owner. And a wave of jobs ends with its slowest, so the gain is about 16 hours, not up to 18.

## What was decided

- The shape, by the owner's word: the development machine mainly, GitHub alongside where a check would take long. Nothing moves to GitHub alone.
- What a public repository is for: not decided yet. The plan keeps both ways open.
- The trial: first it was to wait for the move, then the owner let it run at once.
- The scan's class "worth a look" refuses a push too. That answers Q136. It is built with the hook's mend.
- The next round builds what needs no decision about GitHub: the hook's mend with the two scripts beside it, and that refusal.
- The newer .NET waits. Asked for its download, the owner asked what it is needed for. Nothing needed it, so the session left it, as the choice that is easiest to undo. The trial then ran with the line in use here, 9.0, which GitHub's machines still carry.

## What was verified, and how

- Verified on the development machine: each of the round's commits was built and tested by itself, 9,164 tests each time. The comparison of the commits and the privacy scan ran before each push. The trial's healthy commit passed here, and its three planted ones failed here, each in its own way, before they went to GitHub.
- Measured on GitHub's machine for private repositories: what the section on the trial says, read from the runs' own records and logs.
- Read on the pages on 2026-12-25: GitHub's machines, prices, limits and settings; what a rename does to an address; the checkout step; the software of GitHub's machines and what they drop; how long a .NET version is supported; what git hands to a hook before a push. The plan's last section has the addresses.
- Counted in git: 134 pushes since 2026-11-27, of which all but the first can be sized, with 1,424 commits and 7 in the middle push; and the rounds that ended in December.
- Looked at on the development machine: a copy of the folder still has the present address in its git settings. That is the trap of the name.
- Not verified: the machine for public repositories, twenty jobs at once, how often a job fails by chance, and what GitHub counted for the trial, which was not read.
- Changed on GitHub: one private repository was made for the trial, with six branches and five runs. Its settings let only GitHub's own steps run, each fixed to an exact version, and were read back before the first push. It waits for the owner to delete it. The present repository's settings were read and not changed. Nothing was downloaded.

## Faults of the session's own

- The estimate of a job's time was two to four times too high, and the plan's first shape leaned on it: that the check of each commit needs a public repository was wrong. An estimate that a short trial can replace is replaced before a plan is built on it.
- The plan said that a scan of the whole history takes three and a half minutes, and no measurement stood behind it. Timed for this record, it took 110 seconds.
- The plan weighed all or nothing: every commit's check on GitHub, or none. The owner's note had asked for the most efficient way with the present setup, and sharing the work was the nearer reading.
- The dialog on the .NET download recommended "yes", though nothing needed it. A download is proposed only for a step that is due.
- The dialog on the trial gave its cost as minutes and did not say that they are GitHub's machine time. They read as hours of waiting.
- The owner's fifth note was answered one reply late: a helper's report had come in between.
- For a lookup of versions the session passed the flag of Windows' package tool that accepts a source's terms without asking. Accepting terms is the owner's. It was told to them at once.

## Measurements

- The last whole run of the tests: 9,164 passed in 53 seconds.
- The whole privacy scan: 110 seconds, over 8,077 file versions and 1,610 commits.
- The trial's times are in the plan, under "Will it be faster".

## Where lasting facts now stand

- The plan, what the trial showed and where it stands: `docs/PLAN-ROUND-170.md`.
- The rulings: `docs/DECISIONS.md`. What is still asked: Q137 in `docs/OPEN-QUESTIONS.md`.
- The helpers' two reports and the reviewer's three were working papers of the session. What held is in the plan.
