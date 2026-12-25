# The plan of round 170: checks on GitHub, and the move to a new repository

Written 2026-12-25. Nothing of it is built into the project, and every step waits for the owner's word. One trial ran on GitHub's machines on that day, by that word. What GitHub does was read on GitHub's own pages on that day. It changes often, so a step reads its page again before it is taken.

A critical reviewer on Fable 5.2 at its highest effort read the draft and found sixteen things. They are worked in. The owner then said what they have in mind: the development machine stays the main checker, and GitHub works alongside it on long stacks. That is this plan's main shape now, and the reviewer read it a second time: nine more things, worked in as well. After the trial it read the measured parts, and found six more, worked in too.

## Where it stands

- 2026-12-25, the owner's answers. What a public repository is for: not decided yet. The scan's class "worth a look" is to refuse a push too.
- The owner's thought on the shape: the development machine mainly, and GitHub alongside when a check would take long. The section on shared checks is written from it.
- The trial. The owner first let it wait for the move. With the plan in this shape they let it run at once, as long as the work goes on beside it. It ran on 2026-12-25, and its section has what it showed. Every time and sum for the private repository below is calculated from it.
- The next round builds what needs no decision about GitHub: the hook's mend with the two scripts beside it, and that refusal.
- The newer .NET waits. The trial ran with the line in use here, 9.0, which GitHub's machines still carry.

## The point first

- The shape, by the owner's word: the development machine stays the main checker. On a long stack GitHub works alongside it, so that the wait is shorter. Nothing moves to GitHub alone.
- It is no shortcut. No check goes away. One commit alone takes about four minutes on GitHub's machine, measured in the trial, where the development machine gets through one in a little over a minute. But GitHub runs twenty at once. So sharing starts to pay at five commits, and pays well on long stacks.
- What sharing would have brought last month, calculated from its pushes and the measured time: of 28 hours of checking, about 16 less, in the private repository. That takes the free minutes and 25 to 33 dollars more. Within the free minutes alone it is about 5 hours less, and fewer where something else draws on them. That month was by far the busiest.
- So sharing does not wait for a public repository: the private one carries it. What a public repository is for stays open, and is the owner's to decide on other grounds. In a public one the sharing costs nothing.
- A second net, one run for each push, fits the private repository within the free minutes: about 580 a month by last month's pushes. It draws on the same minutes as the sharing.
- The move to a public repository cannot be taken back. It has preconditions that are the owner's to judge, and traps that this plan names.
- One thing needs no decision about GitHub and comes first: the hook learns where a push goes. The build moves to a .NET version that is still supported before GitHub's machines drop the present one.

## Words used here

- A workflow: a file in the repository that tells GitHub what to run, and when.
- A run: one execution of a workflow. A job: one part of a run, on one machine of GitHub's. Every job starts on a fresh machine.
- A matrix: one job written once and run many times side by side, here once for each commit.
- The token: a key that GitHub hands to a run, for this one repository, until the job ends.
- The hook: the privacy scan that git starts on the owner's computer before every push.
- A remote: a repository on GitHub as the working folder knows it, by a name and an address.
- A stack: the commits that wait to be checked and pushed together.
- A side branch: a branch beside `main`, where commits wait until they are checked.
- A fork: a stranger's own copy of a public repository, on GitHub. A pull request: a change that a stranger offers from such a copy.

## What the owner is asked

Each has a proposal. The first two were asked on 2026-12-25, and "Where it stands" has the answers. The others are asked when their step is due.

1. What the public repository is for. As a shop window it moves only on the owner's word, for a release or once a week, after the whole scan and a reading. The private one stays the place of work, with today's checks. As the workshop it takes every stack within seconds, 134 times in the last month, and only there do shared checks cost nothing. The proposal: the shop window, because what is pushed to a public one cannot be taken back: copies and forks keep it. The trial put a price on the workshop's one advantage: 25 to 33 dollars in the busiest month.
2. A trial, in a private repository made for it and deleted whole afterwards. Answered: it ran on 2026-12-25.
3. A second net in the private repository: one run for each push. By the trial's numbers it takes about 580 of the 1,200 free minutes, the same minutes that shared checks draw on. The proposal: after the sharing has earned its count, and then by what the minutes allow.
4. The name of the public repository. With the present name, the private one is renamed first, and every copy's address is changed before the new one is made. With a new name, no old address can ever lead to the public one, and an address changes in three files. The proposal: a new name. No release carries the old one yet.
5. The history's times, which is Q2 of `docs/OPEN-QUESTIONS.md`. What they show is said below, with the ways out.
6. Q1 and Q3, and what the living documents say beyond the old record.
7. One library in the history whose terms are not known. The proposal: it goes if the history is rewritten for another reason, and stays otherwise.
8. Issues and pull requests in the public repository. The proposal: issues open, so that players can report. Pull requests closed at first.
9. Two downloads: a second tool for the look at the history, and the newer .NET for the development machine.
10. What shared checks may cost in the private repository: the free minutes alone, or a sum a month that GitHub's own stop holds. The proposal: the free minutes alone at first. By the trial's numbers they carry 240 to 300 jobs a month. The first phase, beside today's check, takes about 430 of the free minutes for 100 commits.
11. From how long a check on GitHub joins in. At five commits it saves a minute at the most. From ten commits on, about twelve minutes of checking here, it would have taken about 15 of last month's 28 hours off, in 51 pushes. From twenty on, about 10 hours, in 22 pushes. The proposal: from ten commits on, and within the free minutes the longest stacks first.

## The choices

1. Stay as today. Every check runs on the owner's computer.
2. A second net. GitHub builds and tests the newest commit of every push, in the private repository or in a public one. Nothing of today's checks changes.
3. Shared checks, the owner's thought. The development machine stays the main checker, and on a long stack GitHub takes a share at the same time. The next section says how.
4. The check of each commit wholly on GitHub. Not proposed: the development machine would stand idle, and GitHub alone is slower on every short stack.
5. A machine of the owner's own that takes GitHub's jobs. It is the same machine as today, so nothing gets faster, and its log names the computer. Not proposed.

The proposal: choice 3, in its turn, and choice 2 where the owner wants a second net as well. By the trial's numbers the sharing can run in the private repository, so it does not wait for the first question.

## Shared checks: the development machine first, GitHub alongside

How it would go:

- A short stack is checked here alone, as today. Below five commits the development machine is done before GitHub's first results come. From how many commits on GitHub joins in is the owner's to set.
- For a long stack, first the privacy scan and the comparison of the commits. Then the stack goes to a side branch on GitHub.
- Both work from their own end. The development machine checks upward from the oldest commit, as today, and does not stop at a share. GitHub takes the newest commits, one job for each, up to twenty at once. In a public repository it can take all of them. In the private one the script names a number: as many as shorten the wait, by the measured time of a job.
- The stack is done when every commit has a pass from one of the two. What GitHub still runs then is stopped, as a whole run: a single job cannot be stopped. `main` follows, and the side branch is deleted.
- So no stack takes longer than today, whatever GitHub does. A wrong number costs minutes of GitHub's, or leaves time unsaved. Where GitHub starts nothing, as when the free minutes are used up, the development machine simply checks it all.
- The development machine judges every failure. A commit that fails on GitHub is checked again here before it counts as failed. So a failure by chance, or by a slower machine, costs one check here and blocks nothing. A pass on GitHub counts by itself, once it has earned that. That is where the time comes from.
- A stack that changes the workflow file is checked here alone, since it changes what a pass means.

Before a pass on GitHub counts:

- The trial showed that GitHub's job goes red for a build that breaks, for a warning and for a test that fails. The script that reads the results does not exist yet. It has to notice each of the three, with the same planted commits.
- Then it runs beside today's check and decides nothing. Every commit of GitHub's share is checked here as well, and the two results are compared, over a number of commits that is fixed beforehand. Every job's time is written down meanwhile: six jobs of one day are a first measure. This phase saves nothing. In the private repository 100 commits cost about 430 minutes, and 1,200 are free in a month.
- Afterwards, in every shared stack one commit of GitHub's share, drawn by chance, is checked here too. GitHub renews its machines every week, so trust has to be kept. A disagreement ends the counting of passes until it is understood.

Calculated from last month's 133 pushes, with a job's time as the trial measured it on the machine for private repositories:

- Checked here alone, at today's speed: 27.7 hours.
- Shared in the private repository, from five commits on: about 11 hours, so 16 to 17 less. The calculation gives 10 hours with the mean of the six jobs and 11.6 with the slowest. A wave of jobs ends with its slowest, so the slow end counts for more: the reviewer's draw from the six measured times gave 11.0 to 11.2. GitHub would have run about 900 jobs, 3,700 to 4,500 minutes as it counts them. The free 1,200 taken off, that is 25 to 33 dollars, or 1.50 to 2 dollars for each hour less.
- Shared only from ten commits on: 51 pushes, about 15 hours less, and about 800 jobs, which is 20 to 28 dollars beyond the free minutes. Only from twenty on: 22 pushes, about 10 hours less, and about 510 jobs, which is 9 to 13 dollars beyond the free minutes.
- Within the free minutes alone: 240 to 300 jobs a month, which spare about 5 hours here. A second net would take about 580 of those minutes, and then 2.4 to 3 hours are left.
- In a public repository the same sharing costs nothing. Its machine has twice the processors and memory. How fast it is was not measured.
- It starts to pay at five commits, where it saves a minute at the most. 91 of the 133 pushes had that many, and 40 of them had five to nine.
- The month's largest push, 51 commits: 60 minutes here alone, and 12 to 13 shared. A stack of 20: 23 minutes alone, and 5 to 6 shared.
- That month is the high case: December has 1,360 of the history's 1,610 commits. In a month like September, with 46 commits, sharing brings next to nothing and costs nothing.
- A minute of GitHub's buys 15 to 19 seconds of the development machine.
- The calculation gives GitHub only the jobs that shorten the wait, and lets every job start at once. In the trial eight jobs started at once, each within three seconds. Twenty at once were not tried. The minute for the job that lists the commits is a guess: the trial had no such job. A job that is stopped when the two meet is billed for the time it ran.

What it does to privacy:

- In the private repository, nothing. The side branch is scanned by the hook like every push, and it stays private.
- In a public repository the push of the side branch is the publication. The stack is public before it is checked, only the scan has looked at it, and what a later mend replaces stays readable there.

## Will it be faster

Measured on the development machine:

- A whole run of the tests: 51 to 64 seconds.
- The check of each commit by itself, two at once: about 70 seconds a commit. In round 169, 24 commits took 28 minutes.

Counted in git:

- 134 pushes since 2026-11-27. All but the first can be sized: they hold 1,424 commits. The middle push had 7. 51 pushes had ten or more, and they hold 1,046 of the commits. 42 had four or fewer, and 40 had five to nine.
- A round has 20 commits on average, over rounds 150 to 168. Round 169 had 127.
- In December a round ended more than twice a day.

Measured in the trial, on GitHub's machine for private repositories, with 2 processors and 8 GB:

- When: on 2026-12-25. Nine jobs began within nine minutes, on four kinds of processor. Another day can differ.
- One commit, from the job's start to its end: 2 minutes 46 seconds to 4 minutes 45 seconds over six jobs, and 3 minutes 45 in the mean. GitHub counts that as 3 to 5 minutes.
- Of a job of the mean length: about 25 seconds for the machine's own steps and the checkout of the whole history, about a minute for the restore and the build, and the rest for the tests. The tests alone took 1 minute 39 seconds to 3 minutes 3 seconds.
- Of the six, the slowest took about 70 percent longer than the fastest. The spread that there is can be wider.
- Each job had a machine within three seconds, also when eight started at once.
- The estimates made before the trial were 9 to 16 minutes. They were too high by a factor of two to four.

Not measured:

- The machine for public repositories, with twice the processors and memory.
- Twenty jobs at once, which the free plan allows. The long waits that others measured, up to eight minutes, were all in one project that queued many jobs at once. A check of each commit does just that.

What follows:

- GitHub helps a stack from five commits on. Before that the development machine is done first. So the 42 pushes of four commits or fewer stay here in any case.
- The gain is time on the clock, and a development machine that is busy for fewer hours. It is not idle meanwhile: it checks its own share.
- A red job by chance gets likelier with every job. If one job in 50 fails by chance, one stack of 20 in three has a red job. The suite has a few tests that fail now and then. With the development machine as the judge, such a job costs one check here. In the trial none of six jobs failed by chance, which is too few to say how often one does.
- So before a pass on GitHub counts, two numbers are fixed: from how many commits on a stack is shared, which the owner sets and a job's time bounds from below, and how many commits the two machines have to agree on.

## What it costs

- A public repository: nothing, on the standard machines. GitHub's terms keep a right to restrict excessive use, and name no number.
- A private repository on the free plan: 12 dollars are included each month, and a minute on Windows costs one cent. That is 1,200 minutes. The paid plan for one person includes 18 dollars. The same sum also pays for two other products of GitHub's.
- A second net there: 134 pushes at the measured time are about 580 minutes as GitHub counts them. So it fits the free minutes, and takes half of them.
- Shared checks there: 25 to 33 dollars a month by last month's pushes, or nothing within the free minutes, for a third of the gain. The section on shared checks has the numbers.
- A second net and shared checks draw on the one included sum, and so did the trial. Together they would be 30 to 39 dollars a month by last month's pushes. Within the free minutes, a second net leaves about half for the sharing.
- Every commit checked there, which nobody proposes: 1,424 commits at the measured time are about 6,200 minutes, so about 50 dollars a month beyond the included 12.
- Beyond the included sum nothing runs unless a way to pay is on file. With one on file the use goes on, unless a budget has its stop switched on.

## What stays on the owner's computer

- The privacy scan and the hook. The scan reads the names that it looks for from the computer it runs on, and from a list that only that computer has. On GitHub's machine it would know none of them. Its report would be open to everybody who is signed in to GitHub.
- The comparison of the commits. It prints, and somebody has to read it.
- The deploy, the check start, and every script that needs the game. No test needs it.
- The whole suite while something is built. It answers in a minute here.
- Every file that a player gets. GitHub's machines build nothing that is handed on, and that is why a token that may only read is enough.
- GitHub's own nets come on top of the scan, and never in its place: its search for secrets, and its refusal of a push that holds one. They know the patterns of keys. They do not look for names, folders or addresses.

## What can turn a healthy commit red there

The main ones, read from the code at commit 75c17f74. The trial ran the whole suite six times on the machine for private repositories, and none of them showed. They stay on the list: six runs are few, and the machine changes every week.

1. Time. One test is timed by the clock and fails on a processor more than two and a half times slower: `tests/BannerlordAccess.Tests/Audio/OpenAlCostTests.cs`. Some tests wait 5 or 10 seconds for another thread. Some script tests let runs wait 40 seconds for each other. One test reads 68 logs in one process within 120 seconds.
2. The shell. GitHub's step runs in the newer PowerShell unless told otherwise. The tests start Windows PowerShell themselves, and started from the newer one it may fail to load one of its own commands. Eleven tests of `tests/BannerlordAccess.Tests/Repository/GameFilesScriptTests.cs` would then fail. Suspected, not tried.
3. The sound library, if it writes a warning on a machine without a sound device. Not settled by reading. In the trial's six runs, on a machine with no sound device, it wrote none.
4. By chance: tests that count bytes exactly, where the runtime cleans up memory at the wrong moment, and a damaged line in the sound library's log.
5. The machine changes under the checks. GitHub renews the software of its machines every week, and retires their names in time. So a red run is held against the machine's version first.
6. A security notice against one of the 30 packages. It turns every build red, here as there, since a warning is an error at the restore too.
7. Smaller: the keyboard's layout in a session without a desktop, and the temp folder, which GitHub's machines named in a short form in 2020. Not checked for today.
8. The key that the checkout step leaves behind. Since its version 6 the step keeps that key outside the git settings, and the git settings are all that the guard reads. So this is probably no cause any more. The workflow keeps no key anyway.

What has to come first, whichever choice is taken:

- The .NET version. The one in use here ran out of support in November 2026, and GitHub's machines drop such a version, as a rule within half a year. The trial found the line in use here still on GitHub's machine, in its image of 2026-12-13. So the move to the next long-term version is due before GitHub drops the present one, and no longer before a first run. A workflow asks for its version by name: without that, the newest on the machine would build.
- The checkout keeps no key.
- The test step runs in Windows PowerShell or in the plain command shell.
- The machine is asked for by a fixed name, never by the word for the newest. A fixed name's image changes too: a red run is held against the image's version, which the log names.
- Every step writes outside the checkout, since the guards read the whole working folder.
- The job has a time limit of its own. Without one, a job that hangs runs six hours.
- Where one job of many fails, the others go on. By default GitHub stops them all.
- For a second net: three green runs in a row before a run is trusted. `docs/BUILDING-RELEASE.md` asks for that already, and for a suite that is fast first. A minute here is fast, and four there. For shared checks, the section on them says how a pass earns its count.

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

1. A rehearsal. The push goes into a private repository made for it first. That shows what arrives: which branches, which tags, how large. It also tries to switch Actions off while the repository is empty. It is deleted whole afterwards, and never switched to public.
2. The whole scan, over every version of every file and every commit, with the private list. First it has to find something that was planted on purpose. Then every class of its result is read, also the one that never refuses a push.
3. A second look by a tool that is not the project's own, with a planted hit too. Which tool is the owner's choice, since it is a download.
4. The name. The proposal is a new one. If the present name is wanted, the present repository is renamed first. Then the address in every other clone is changed or removed. Only then is the new one made.
5. The new repository is made empty and public, never as a fork.
6. Its settings, before anything is pushed: Actions off, the search for secrets on, the refusal of a push with a secret on, and the rule on `main`. Each is looked at afterwards, since some are on by themselves and some are not.
7. The push, from a fresh clone that holds `main` alone, with the branch named on both sides. Such a clone has no hook, so step 2 is its scan. If GitHub refuses the push for a secret, nobody goes past that without the owner.
8. A look from outside, signed out: the branches and tags that arrived, the commits, one commit's plain text, the list of pushes, and that no run exists.
9. Only then are Actions switched on. Where shared checks came first, the history carries a workflow file by then, and a push would start it.

Two traps:

- The name. After a rename GitHub leads the old address to the renamed repository, until a new repository takes the old name. From then on the old address is the new repository. The working folder has that address today. A push from an older copy of the folder could then put the old history into the public repository.
- The hook. It scans the commits that no remote has. At the first push into a second remote that is no commit at all, since the first remote has them. The mend: the hook asks what the branch that is pushed to lacks, by the remote's own answer, which git hands to it, and never by what the working folder remembers. For a branch that the remote does not have yet, git hands it nothing to go by. Then the hook asks the remote what it holds. A scan of the whole history would also do, but it takes almost two minutes today, and with shared checks a new side branch is the usual case.
- Two more places ask the old question and are mended with it: `tools/dev/checks-before-push.py` and `tools/compare-commits.ps1`. After a side branch is pushed, a remote holds every commit of the stack, and the first of the two would say that nothing is left to check.
- The hook is a setting of this one folder: a push from another clone runs no scan.

After the move, by the answer to the first question:

- As a shop window. The private repository takes every checkpoint, as today, and the shared checks run there, within the free minutes or a sum that the owner sets. The public one moves on the owner's word, after the whole scan with every class refusing, and a reading. GitHub's run there confirms.
- As the workshop. One repository, the public one. Every stack is public within seconds, and the shared checks cost nothing.
- The draft proposed a middle way, the public one at every round's end. It does not hold: a round ends more than twice a day, so that buffer is a few hours, and nothing new looks at the commits in it.

## The trial

It ran on 2026-12-25, by the owner's word.

- Where: a private repository made for it. The present repository keeps its state, in which no run was ever made.
- The machine: GitHub's standard Windows machine for private repositories, with 2 processors and 8 GB, Windows Server 2025. The workflow asked for `windows-2025`, and the log names the image `windows-2025-vs2026`, version 20261213.340.1.
- What ran: the commit that passes here, once and then five more times at once, and three commits that fail on purpose.
- The six runs of the healthy commit all passed, 9,164 tests each. The section "Will it be faster" has the times.
- The three planted failures each went red, and each log names the fault: the build that breaks and the warning within a minute, the failing test after the whole suite.
- Of the causes that this plan lists for a red run, none of those that could show did. The machine has no sound device, its time zone is UTC, and the test that is timed by the clock passed all six times. The shell's cause could not show: the step ran in Windows PowerShell, as this plan asks.
- The workflow set three things that the check here does not set by itself: no build servers that stay alive, no logo, and no report of use to the maker. The session's runs of that check set the first as well. A real workflow says which of them it keeps.
- The history lay on side branches alone, and the default branch held one note.
- Free memory never fell below 2.8 of the 8 GB.
- The .NET version: the machine carries 9.0.321, beside the lines 8, 10 and 11. The trial asked for the line in use here, by a file outside the checkout. What the newest would do was not tried.
- It ran under the settings that this plan proposes. The token could read the code and nothing else. The one borrowed step was GitHub's own, fixed to an exact version, and the repository let no other step run.
- Its cost: 31 of the 1,200 included minutes, counted from the jobs' own times with each job rounded up. What GitHub counted is to be read by the owner. On the clock the trial took nine minutes.
- What it does not tell: the machine for public repositories, twenty jobs at once, and how often a job fails by chance.
- What is left: the trial repository. Deleting it is the owner's click. The rehearsal of the move was not part of it, and gets a repository of its own when it is due.

## The order proposed

1. What needs no decision about GitHub: the hook's mend with the two scripts beside it, and the scan's refusal on every class. By the owner's word this is the next round.
2. The trial: done in round 170. It found nothing to mend in the build and the tests. The sharing's own parts were not in it: a job that lists the commits, the checkout of an older commit, twenty jobs at once, stopping a run, and the script that reads the results.
3. Shared checks in the private repository, on the owner's word. They need the hook's mend, a workflow file in the project, and a script that shares a stack out and reads the results. They run beside today's check first and decide nothing.
4. A second net, where the owner wants one as well.
5. The newer .NET on the development machine, before GitHub's machines drop the present one.
6. The owner's judgements on the history. They can begin today, and they are the longest part.
7. The move, if the owner wants it, with its rehearsal first.

## What each step changes in the project's rules

- `docs/DECISIONS.md` holds round 113's ruling: no checks on GitHub for now. Shared checks change it, on the owner's word, and so does a second net.
- The owner's standing word for pushes was given for a private repository. A push to a public one needs their word, each time or as a new standing word.
- Shared checks keep the rule that each commit is built and tested by itself before `main` moves. What changes is who may do it, and the order: the scan and the comparison come before the side branch is pushed, and the check of each commit after it. A pass on GitHub is not "verified on the development machine", so `CLAUDE.md` would need a word for it.
- The move changes where a checkpoint is pushed, and the build guide's part for a release.

## What is not known

- How long a job takes on the machine for public repositories, how twenty jobs at once fare, and how often a job fails by chance.
- Whether GitHub rounds each job up to a whole minute. The sums here assume it. The trial can tell: its nine jobs are 31 minutes if so, and about 27 if not. The owner's look at the account settles it.
- How the script tells GitHub its share. A push carries only the branch's name and its newest commit.
- Whether deleting the side branch starts a run. The first job has to end at once where nothing is to check.
- How often a commit really fails in the check of each commit.
- Whether the project builds with the newer .NET without a new warning.
- Whether Actions can be switched off while a repository is still empty. No page of GitHub's says so. The trial wrote into its empty repository which steps may run, and that was taken. Switching off was not tried: the rehearsal tries it. It matters once the history carries a workflow file.
- What GitHub counts as excessive use in a public repository.
- What a signed-in stranger can open. The session did not look, and relies on GitHub's documents.

## Where it was read

- The machines: https://docs.github.com/en/actions/reference/runners/github-hosted-runners
- The sum and the prices: https://docs.github.com/en/billing/concepts/product-billing/github-actions
- A budget and its stop: https://docs.github.com/en/billing/how-tos/set-up-budgets
- The limits: https://docs.github.com/en/actions/reference/limits
- Who may read a log: https://docs.github.com/en/actions/how-tos/monitor-workflows/use-workflow-run-logs
- What starts a run: https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows
- A job for each commit, and what one failed job does to the others: https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax
- Stopping a run: https://docs.github.com/en/actions/how-tos/manage-workflow-runs/cancel-a-workflow-run
- The jobs of a run: https://docs.github.com/en/rest/actions/workflow-jobs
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
