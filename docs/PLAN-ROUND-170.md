# The plan of round 170: checks on GitHub, and the move to a new repository

Written 2026-12-25. Nothing in it is built, and nothing is decided: every step waits for the owner's word. What GitHub does was read on GitHub's own pages on that day. It changes often, so a step reads its page again before it is taken. A critical reviewer on Fable 5.2 at its highest effort read the draft and found sixteen things. They are worked in.

## The point first

- It is no shortcut. No check goes away. One commit alone takes longer on GitHub's machines than here: an estimate of 5 to 10 minutes against about one.
- What GitHub can give is something else: a second machine that owes nothing to this computer, and a development machine that stays free while a long stack of commits is checked. Today the check of each commit keeps it busy for about 28 hours a month.
- Two aims pull apart, and the owner chooses between them. Checks on GitHub save that time only where every checkpoint is public within seconds. A public repository that moves only on the owner's word keeps a buffer, and then GitHub confirms and saves nothing.
- A second net does not need the move. One run for each push fits into the private repository, for nothing or about ten dollars a month.
- The check of each commit does need a public repository. In the private one it would cost well over a hundred dollars a month.
- The move to a public repository cannot be taken back. It has preconditions that are the owner's to judge, and traps that this plan names.
- Two things need no decision about GitHub and come first either way: the hook learns where a push goes, and the build moves to a .NET version that is still supported.

## Words used here

- A workflow: a file in the repository that tells GitHub what to run, and when.
- A run: one execution of a workflow. A job: one part of a run, on one machine of GitHub's. Every job starts on a fresh machine.
- A matrix: one job written once and run many times side by side, here once for each commit.
- The token: a key that GitHub hands to a run, for this one repository, until the job ends.
- The hook: the privacy scan that git starts on the owner's computer before every push.
- A remote: a repository on GitHub as the working folder knows it, by a name and an address.
- A side branch: a branch beside `main`, where commits wait until they are checked.
- A fork: a stranger's own copy of a public repository, on GitHub. A pull request: a change that a stranger offers from such a copy.

## What the owner is asked

Each has a proposal. Only the first is asked now. The others are asked when their step is due.

1. What the public repository is for. As a shop window it moves only on the owner's word, for a release or once a week, after the whole scan and a reading. The private one stays the place of work, with today's checks. As the workshop it takes every checkpoint within seconds, 134 times in the last month, and only then can GitHub check each commit. The proposal: the shop window. What is pushed there cannot be taken back: copies and forks keep it.
2. A trial, in a private repository made for it and deleted whole afterwards. The proposal: yes, after the two first mends.
3. A second net in the private repository after the trial: one run for each push. The proposal: decide with the trial's numbers.
4. The name of the public repository. With the present name, the private one is renamed first, and every copy's address is changed before the new one is made. With a new name, no old address can ever lead to the public one, and an address changes in three files. The proposal: a new name. No release carries the old one yet.
5. The history's times, which is Q2 of `docs/OPEN-QUESTIONS.md`. What they show is said below, with the ways out.
6. Q1 and Q3, and what the living documents say beyond the old record.
7. One library in the history whose terms are not known. The proposal: it goes if the history is rewritten for another reason, and stays otherwise.
8. Issues and pull requests in the public repository. The proposal: issues open, so that players can report. Pull requests closed at first.
9. Two downloads: a second tool for the look at the history, and the newer .NET for the development machine.

## The choices

1. Stay as today. Every check runs on the owner's computer.
2. A second net in the private repository. GitHub builds and tests the newest commit of every push. Nothing of today's checks changes.
3. The same second net in the public repository, after the move. There it costs nothing, on a machine twice as large.
4. The check of each commit on GitHub. A stack of commits waits on a side branch. GitHub checks each commit by itself, side by side, and `main` follows when all have passed. This fits only a public repository that is the workshop.
5. A machine of the owner's own that takes GitHub's jobs. It is the same machine as today, so nothing gets faster, and its log names the computer. Not proposed.

The proposal: a second net, by choice 2 or choice 3, whichever the answer to the first question allows first. Choice 4 only if the public repository is to be the workshop, and then by a measure that is fixed beforehand.

## Will it be faster

Measured on the development machine:

- A whole run of the tests: 51 to 64 seconds.
- The check of each commit by itself, two at once: about 70 seconds a commit. In round 169, 24 commits took 28 minutes.

Counted in git:

- 134 pushes since 2026-11-27. All but the first can be sized: they hold 1,424 commits. The middle push had 7. 51 pushes had ten or more, and they hold 1,046 of the commits. 42 had four or fewer, and 40 had five to nine.
- A round has 20 commits on average, over rounds 150 to 168. Round 169 had 127.
- In December a round ended more than twice a day.

Estimated, since nothing was measured on GitHub's machines. All numbers are the free plan's:

- One commit in a public repository: 5 to 10 minutes with restore and build. For the tests alone, two ways of reckoning give 3 to 15.
- One commit in a private repository, on half the machine: 9 to 16 minutes. For the tests alone the wider reckoning gives 6 to 29.
- Twenty jobs may run at once, and more wait. A job mostly starts within seconds. The long waits that were measured, up to eight minutes, were all in one project that queued many jobs at once. A check of each commit does just that.

What follows:

- The break-even lies between 5 and 14 commits, by the estimate that is taken. So the 42 small pushes would be slower there, the 51 large ones mostly faster, and the 40 between depend on the estimate.
- The gain is the free machine more than the clock: 1,424 commits at 70 seconds are 28 hours in which little else can run here.
- A red run by chance gets likelier with every job. If one job in 50 fails by chance, one stack of 20 in three is red. The suite has a few tests that fail now and then, and three green runs in a row cannot see such a rate.
- So before the check of each commit moves, two numbers are fixed that decide it: the middle time of a job, and how many jobs in a row have to be green.

## What it costs

- A public repository: nothing, on the standard machines. GitHub's terms keep a right to restrict excessive use, and name no number.
- A private repository on the free plan: 12 dollars are included each month, and a minute on Windows costs one cent. That is 1,200 minutes. The paid plan for one person includes 18 dollars. The same sum also pays for two other products of GitHub's.
- A second net there: 134 pushes at 9 to 16 minutes are about 1,200 to 2,150 minutes. So it costs nothing to about 10 dollars a month, and up to 27 by the wider estimate.
- The check of each commit there: 1,424 commits at 9 to 16 minutes are about 130 to 230 dollars a month, less the included 12.
- Beyond the included sum nothing runs unless a way to pay is on file. With one on file the use goes on, unless a budget has its stop switched on.

## What stays on the owner's computer

- The privacy scan and the hook. The scan reads the names that it looks for from the computer it runs on, and from a list that only that computer has. On GitHub's machine it would know none of them. Its report would be open to everybody who is signed in to GitHub.
- The comparison of the commits. It prints, and somebody has to read it.
- The deploy, the check start, and every script that needs the game. No test needs it.
- The whole suite while something is built. It answers in a minute here.
- Every file that a player gets. GitHub's machines build nothing that is handed on, and that is why a token that may only read is enough.
- GitHub's own nets come on top of the scan, and never in its place: its search for secrets, and its refusal of a push that holds one. They know the patterns of keys. They do not look for names, folders or addresses.

## What can turn a healthy commit red there

The main ones, read from the code at commit 75c17f74. None was tried.

1. Time. One test is timed by the clock and fails on a processor more than two and a half times slower: `tests/BannerlordAccess.Tests/Audio/OpenAlCostTests.cs`. Some tests wait 5 or 10 seconds for another thread. Some script tests let runs wait 40 seconds for each other. One test reads 68 logs in one process within 120 seconds.
2. The shell. GitHub's step runs in the newer PowerShell unless told otherwise. The tests start Windows PowerShell themselves, and started from the newer one it may fail to load one of its own commands. Eleven tests of `tests/BannerlordAccess.Tests/Repository/GameFilesScriptTests.cs` would then fail. Suspected, not tried.
3. The sound library, if it writes a warning on a machine without a sound device. Not settled by reading.
4. By chance: tests that count bytes exactly, where the runtime cleans up memory at the wrong moment, and a damaged line in the sound library's log.
5. The machine changes under the checks. GitHub renews the software of its machines every week, and retires their names in time. So a red run is held against the machine's version first.
6. A security notice against one of the 30 packages. It turns every build red, here as there, since a warning is an error at the restore too.
7. Smaller: the keyboard's layout in a session without a desktop, and the temp folder, which GitHub's machines named in a short form in 2020. Not checked for today.
8. The key that the checkout step leaves behind. Since its version 6 the step keeps that key outside the git settings, and the git settings are all that the guard reads. So this is probably no cause any more. The workflow keeps no key anyway.

What has to come first, whichever choice is taken:

- The .NET version. The one in use here ran out of support in November 2026, and GitHub's machines drop such a version, as a rule within half a year. So the build and the tests move to the next long-term version on the development machine first. The workflow then asks for that version.
- The checkout keeps no key.
- The test step runs in Windows PowerShell or in the plain command shell.
- The machine is asked for by a fixed name, never by the word for the newest.
- Every step writes outside the checkout, since the guards read the whole working folder.
- The job has a time limit of its own. Without one, a job that hangs runs six hours.
- Three green runs in a row before a run is trusted. `docs/BUILDING-RELEASE.md` asks for that already, and for a suite that is fast first. A minute here is fast. What it is there, the trial shows.

## How it is kept safe and private

In the workflow:

- No secret is stored at GitHub, and none is used.
- The token gets no right at all, or the right to read the code and nothing else.
- At most one action of GitHub's own, fixed to an exact version. An action is a ready-made step that a workflow borrows.
- It starts only on a push to branches that it names. It never starts for a pull request, so a stranger's offer starts nothing.
- Nothing is kept from one run for the next, and no file of a build is stored. So one run can leave nothing behind for another, and nothing lies open.
- It never prints all that GitHub tells it about the push. A list of commits holds their ids alone, never their messages.
- A failed test's whole output goes into the log, since no file is stored. A failure that comes by chance cannot be made again.

In the repository's settings:

- Only GitHub's own actions may run, and each must be fixed to an exact version.
- Logs are kept for 30 days, or for the default of 90. They hold GitHub's paths and public code, and a failure that comes by chance is found from them. The same number of days decides how long a commit keeps the mark of a passed run.
- A rule on `main` refuses a forced push and a deletion. It also stands in the way of a later rewrite, until the owner lifts it.
- Issues, pull requests, the wiki and discussions are each on or off, by the owner's choice. Closing pull requests protects no check. It decides whether a player or a translator can offer a mend.
- GitHub's helper that proposes newer package versions stays off. The versions of the game and of Harmony are pinned on purpose.

The account:

- The account's settings are looked at before the public repository exists.
- A key for GitHub usually reaches every repository of an account.



What stays visible whatever is set:

- The list of runs, with the time and the account that pushed, to everybody.
- The logs, to everybody who is signed in to GitHub. So a test's output is public there. On GitHub's machine the paths in it are GitHub's, and the scan knows no name of the owner's.
- GitHub can mail the account about a failed run. Whether it does is a setting of the account.

## The move to a new repository

`docs/BUILDING-RELEASE.md` rules how: the history is pushed whole into a newly made, empty repository, every commit keeps its own dates, and the present repository stays private for good. This plan adds the order and what to look at. It changes one thing: the search for secrets is switched on before the push, where that list says after.

What the move shows, for good:

- Every commit, with its message and its time.
- Every later push.
- Every version of every file. A later rewrite does not take it back: copies and forks keep it.
- In a public repository GitHub looks through every version for keys, and tells a key's maker when it finds one. The project's own scan finds no key.

Before it, the owner's to judge:

- Q1 to Q3 of `docs/OPEN-QUESTIONS.md`: the wording of the old record, and the time of day that every commit carries.
- What the living documents say beyond that. Q1 to Q3 ask about the old record alone. For all of these the session names the places to the owner, outside the repository.
- This machine: what the documents say of it.
- Other people's work: what the records say of other projects.
- One library that left the repository in round 104, because its terms are not known. Its versions are in the history.
- The findings that `tools/privacy-allow.txt` accepts, 19 by the scan's count. Each was accepted for a private repository, and is read again for a public one.
- The times. The ways out: keep them, or publish one commit and keep the history private. All but the first change every commit's id. By the reviewer's count the documents cite 562 ids, and the frozen record's checksums would be renewed.
- Whether another clone of the repository is in use.

If the owner wants something taken out of the history, that is a rewrite: in a scratch copy with a backup, checked twice, as in round 99, when the history was far shorter. The present repository then takes the same history by a forced push, so that the working folder and both repositories share one history. Each of these needs the owner's word.

The steps, each on the owner's word:

1. A rehearsal. The push goes into a private repository made for it first. That shows what arrives: which branches, which tags, how large. The same repository serves the trial. It is deleted whole afterwards, and never switched to public.
2. The whole scan, over every version of every file and every commit, with the private list. First it has to find something that was planted on purpose. Then every class of its result is read, also the one that never refuses a push.
3. A second look by a tool that is not the project's own, with a planted hit too. Which tool is the owner's choice, since it is a download.
4. The name. The proposal is a new one. If the present name is wanted, the present repository is renamed first. Then the address in every other clone is changed or removed. Only then is the new one made.
5. The new repository is made empty and public, never as a fork.
6. Its settings, before anything is pushed: Actions off, the search for secrets on, the refusal of a push with a secret on, and the rule on `main`. Each is looked at afterwards, since some are on by themselves and some are not.
7. The push, from a fresh clone that holds `main` alone, with the branch named on both sides. Such a clone has no hook, so step 2 is its scan. If GitHub refuses the push for a secret, nobody goes past that without the owner.
8. A look from outside, signed out: the branches and tags that arrived, the commits, one commit's plain text, the list of pushes, and that no run exists.
9. Only then the first workflow.

Two traps:

- The name. After a rename GitHub leads the old address to the renamed repository, until a new repository takes the old name. From then on the old address is the new repository. The working folder has that address today. A push from an older copy of the folder could then put the old history into the public repository.
- The hook. It scans the commits that no remote has. At the first push into a second remote that is no commit at all, since the first remote has them. The mend: the hook goes by what the remote itself answers at the push, which git hands to it, and never by what the working folder remembers. Two more places ask the old question and are mended with it: `tools/dev/checks-before-push.py` and `tools/compare-commits.ps1`. And the hook is a setting of this one folder: a push from another clone runs no scan.

After the move, by the answer to the first question:

- As a shop window. The private repository takes every checkpoint, as today. The public one moves on the owner's word, after the whole scan with every class refusing, and a reading. GitHub's run there confirms.
- As the workshop. One repository, the public one. Every checkpoint is public within seconds, and the check of each commit can move to GitHub.
- The draft proposed a middle way, the public one at every round's end. It does not hold: a round ends more than twice a day, so that buffer is a few hours, and nothing new looks at the commits in it.

## The trial

- Where: a private repository made for it, which is deleted whole afterwards. Deleting it is the owner's click, or done on their word. The present repository keeps its state, in which no run was ever made.
- What it answers: whether the project builds there, which failures come from the kind of machine, such as the shell, the sound library and paths, and an upper bound for the time.
- What it does not answer: how fast the public machine is. It runs on the machine for private repositories, with half the processors. A test that hangs on time may fail there and pass on the larger one.
- How: one run, then five repeats of the same commit, fixed beforehand. Each job has a time limit. The machine's version, the seconds of each step and the tests' result are kept.
- What is mended afterwards: what the kind of machine causes. What speed causes is noted, and judged after the move.
- Its cost: about 10 to 30 minutes a run by the estimate, so 60 to 180 of the 1,200 included minutes. The session stops at 300. What stops the use for certain is on GitHub's side: without a way to pay on file it ends at the included sum.
- What stays afterwards: the used minutes.

## The order proposed

1. What needs no decision about GitHub: the hook's mend with the two scripts beside it, and the newer .NET on the development machine.
2. The trial and the rehearsal, in one private repository made for them.
3. The mends for what the trial shows.
4. The owner's judgements on the history. They can begin today, and they are the longest part.
5. The move.
6. The second net, until three runs in a row are green.
7. The check of each commit on GitHub, only if the public repository is the workshop, and by the two numbers fixed beforehand.

## What each step changes in the project's rules

- `docs/DECISIONS.md` holds round 113's ruling: no checks on GitHub for now. A second net changes it, on the owner's word.
- The owner's standing word for pushes was given for a private repository. A push to a public one needs their word, each time or as a new standing word.
- A check of each commit on GitHub changes the order of the three checks before a push. The scan and the comparison stay before the push. The check of each commit comes between the push to a side branch and `main`. `CLAUDE.md` would say so.
- The move changes where a checkpoint is pushed, and the build guide's part for a release.

## What is not known

- How long this project's build and tests take on GitHub's machines. Every number for it here is an estimate.
- Whether the project builds with the newer .NET without a new warning.
- Whether the sound library stays quiet without a sound device, whether the shell behaves as suspected, and whether the timed test and the short waits hold there.
- Whether Actions can be switched off while a repository is still empty. No page of GitHub's says so. With no workflow file in the newest commit nothing runs anyway.
- What GitHub counts as excessive use in a public repository.
- What a signed-in stranger can open. The session did not look, and relies on GitHub's documents.

## Where it was read

- The machines: https://docs.github.com/en/actions/reference/runners/github-hosted-runners
- The sum and the prices: https://docs.github.com/en/billing/concepts/product-billing/github-actions
- A budget and its stop: https://docs.github.com/en/billing/how-tos/set-up-budgets
- The limits: https://docs.github.com/en/actions/reference/limits
- Who may read a log: https://docs.github.com/en/actions/how-tos/monitor-workflows/use-workflow-run-logs
- What starts a run: https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows
- Keeping a workflow safe: https://docs.github.com/en/actions/reference/security/secure-use
- The checkout step and its key: https://github.com/actions/checkout
- GitHub's machines, their renewal and what they drop: https://github.com/actions/runner-images
- The settings for Actions: https://docs.github.com/en/repositories/managing-your-repositorys-settings-and-features/enabling-features-for-your-repository/managing-github-actions-settings-for-a-repository
- Pull requests switched off: https://blog.github.com/changelog/2026-02-13-new-repository-settings-for-configuring-pull-request-access/
- The search for secrets: https://docs.github.com/en/code-security/concepts/secret-security/secret-scanning
- What a push's check skips: https://docs.github.com/en/code-security/reference/secret-security/secret-scanning-scope
- The address in a commit: https://docs.github.com/en/account-and-profile/how-tos/email-preferences/blocking-command-line-pushes-that-expose-your-personal-email-address
- Renaming a repository: https://docs.github.com/en/repositories/creating-and-managing-repositories/renaming-a-repository
- What cannot be taken back: https://docs.github.com/en/authentication/keeping-your-account-and-data-secure/removing-sensitive-data-from-a-repository
- Commits by hour and weekday: https://docs.github.com/en/rest/metrics/statistics

- What git hands to the hook: https://git-scm.com/docs/githooks
- How long a .NET version is supported: https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core
