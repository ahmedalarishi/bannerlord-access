# Looking for private things before a push or a release

A part of the build guide, `docs/BUILDING.md`: the scan for private things, the scan that git runs by itself before every push, how a round goes public, and how something is taken out of the history.

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scan.ps1
```

The scan reads and reports; it changes nothing. It builds a small program
(`tools\PrivacyScan`) and runs it over the whole repository, in about 20 seconds: 13 to 21
seconds in round 178, over 8,720 file versions. A line too short to hold anything
that a rule looks for is passed over, and each other one is examined once, wherever it stands:
of the 2.9 million in the history, 157 thousand are different.

The last line of a scan begins "Result:". Where the script stops with an error instead,
nothing was examined: start it again. Two scans at the same time do no harm: the second one
waits until the first has built the program.

## The scan before every push, by itself

Git starts `tools/hooks/pre-push` before a push sends anything, from a terminal and from
a graphical program alike. The hook tells the scan where the push goes and what is pushed, and the
scan reads only what the push sends: the commits and tags that the remote does not have, with
their file versions, file names, messages and signatures. That takes seconds. A finding
refuses the push, and the scan says what it found and where.

The hook has `dotnet run` build the scan's program where its sources changed, and start it. A
push goes on only where the scan's result is that nothing is open. So a build that fails
refuses the push as well, and so does a scan that something ended in the middle. The hook
waits for no other build: a push at the very moment of one can be refused, and is then made
again.

What the remote has is the remote's own answer, never what this folder remembers of it. For a
branch that is there, git hands the answer over with the push. For a new branch or tag the
scan asks the remote itself. Where the remote does not answer, all that stands behind the push
is read, and the report says so. So the first push into a new repository reads the whole
history, whatever another remote has of it, and takes about as long as the whole scan.

`git push --dry-run` runs the hook too and sends nothing: it shows beforehand what a push
would meet. `git push --no-verify` and git's own `git send-pack` run no hook.

A clone brings no hook along, so each new clone is set up once, in its main folder:

```powershell
cp tools/hooks/starter .git/hooks/pre-push
```

- All working folders of a clone share this file. It starts the hook of the main folder, so a
  push from a second folder on an older commit is read by today's scan too, and judged by the
  main folder's list of accepted findings.
- Where the file differs from `tools/hooks/starter` of the main folder, every push is refused
  until it is copied again. The main folder has to stand on a commit that has that file.
- The git setting `core.hooksPath` stays unset, at every level. Where it is set, git looks for
  its hooks there, and says nothing where it finds none. `tools/dev/checks-before-push.py`
  looks whether the scan would start, before its own checks.

The whole scan above stays the check before a push that a person runs: it also reads the
working folder, and the whole history again whenever the rules or the private terms change.
After the scanner is built anew, an antivirus may hold its program for a few seconds the
first time it runs.

What it looks for:

- **Credentials**, by the shapes their issuers publish: GitHub, Anthropic, OpenAI, AWS,
  Google, Slack, Stripe and NuGet keys, private key blocks, signed web tokens, a password
  inside a web address, a value assigned to a name that says password, secret, token or
  key, and files that normally hold keys.
- **This machine's own names**: the Windows account name, its folder in every spelling
  (doubled backslashes, forward slashes, the shell's form), and the computer's name. They
  are read when the scan runs and are written nowhere, so the scanner gives nothing away.
  More names go, one per line, into `.git\info\privacy-terms.txt`: a full name, an e-mail
  address, a Steam name. That file sits inside `.git`, where git cannot commit it.
- **Personal data of anyone**: account names in folder paths, e-mail addresses, Steam
  account ids, Windows account identifiers, files of local settings.
- **One machine's layout**: folders on its drives, cloud-synced folders, network shares
  and addresses.

Where it looks:

- every file in the working folder that git tracks or would add;
- every version of every file that any branch, tag or remote branch can reach, so a line
  that was removed later, or a file that was deleted, is still found;
- every commit and tag message, and the names and addresses commits are signed with;
- the repository's local git settings;
- built files, when asked: `-Built` with a file or a folder reads a program, the mod's
  libraries and debug files, and a zip package from the inside. A build writes
  the folder it ran in into what it produces, as single bytes and as the two-byte
  characters of .NET strings; the scan reads both.

The report groups what it finds, one entry per private thing, and says where each one
stands: in a file now, only in the history, in a commit message, in a built file. A secret
is never printed in full, and this machine's names are masked unless `-ShowValues` is
given. `-Details` adds line numbers; `-Report <file>` writes the full list to a file, which
belongs outside the repository.

Exit code 0 means nothing is open, 1 that there are findings to decide on, and 2 that
something could not be examined, which is never to be read as clean. A finding of any of the
four kinds above counts, also one that is only worth a look, wherever the scan runs: before a
push, by hand, and over the two files of a release. No option lets a kind pass.

**Accepting a finding.** A finding that was looked at and is fine goes into
`tools\privacy-allow.txt` with its reason: the rule and the short id the report prints in
square brackets (`value:ID`, which covers that value wherever it stands), or the rule and a
file pattern (`path:GLOB`). Without a reason an entry is refused. Two kinds of entry belong
there without the owner's word: a false alarm, and other people's published files (the
speech libraries carry their makers' build folders). Whether one of the owner's own names
or folders may stay is the owner's decision.

**The standing guard.** `dotnet test` runs the credential rules over the working folder's
files on every run (`RepositoryPrivacyTests`), so a pasted token fails a test before it can
be committed. The history, this machine's names and built files are the full scan's job.

**When something is found.** A line in a current file is edited away. A line that is only
in the history stays there until the history is rewritten, which changes every commit's
id and needs a forced push: that is the owner's call, never a routine step. A credential
that was ever pushed is treated as known to others: it is revoked at its issuer first, and
cleaned up second.

## Making a round public

The project lies in two repositories on GitHub. The private one, by the name `origin`, takes
every checkpoint at once and is the backup. The public one, by the name `public`, takes `main`
at a round's end. What was public once cannot be taken back: others keep copies. So the order
is:

1. **The round is finished**: its record is closed, every commit has passed by itself, and
   the private repository has them all.
2. **Read every new line**, of the messages too:
   `git log -p --reverse public/main..main`. Every commit goes out, so a line that a later
   commit took out again counts as well. Each line is held against "What must not be lost, and
   what must not be written" in `.claude/rules/docs.md` and against "Private things" in
   `CLAUDE.md`. The scan knows names, folders and keys. That a sentence tells of a person is
   for a reader to see: ask of each one what a stranger could conclude from it, also together
   with what stands elsewhere. Times and dates are fine.
3. **Where a line has no place there**, nothing goes out, and the owner is told first. A
   commit that only the private repository has can still be made anew, on their word.
4. **`git push public main:main`**, with the branch named on both sides. The hook reads what
   the push sends.
5. **`git ls-remote public`** then names `main` alone, at the commit that was read.
6. **Look for what others wrote there** since the last round:
   `gh issue list --repo ahmedalarishi/bannerlord-access`, and `gh pr list` with the same
   ending. GitHub tells of a new one only those who watch the repository. The owner is told of
   each in the round's reply, and nothing is answered there without their word.

In a clone that does not know the public one yet, `git remote add public <address>` names it.

The rules that GitHub holds there, with nobody excepted: `main` takes no forced push and
cannot be deleted, no other branch can be made, and a new tag has to begin with "v". So a
branch from an older clone cannot get in by mistake. No rule there holds a ref that is neither
a branch nor a tag (tried in round 173), so a push names `main` as above and never says
`--mirror`. GitHub's own search for keys is on and refuses a push that holds one. Actions are
off. Lifting any of it is the owner's decision.

### A change that somebody offers

Everybody can open an issue or a pull request in the public repository. Nothing goes in without
the owner.

1. **Read it as a difference**: `gh pr diff <number> --repo ahmedalarishi/bannerlord-access`.
   A change can bring code that runs by itself: a project file, a script, a test, a hook, a
   file under `.claude`. So nobody checks it out, builds it or tests it before the owner has
   read it.
2. **On the owner's word it goes into the private repository**, as a commit of a round. The
   message names its author in a line "Co-authored-by:", with the no-reply address that GitHub
   gives them. There it passes the same checks as every other commit.
3. **It becomes public with that round.** The pull request is then closed with a line that
   names the commit. GitHub's merge button is never used: it makes a commit that the private
   repository lacks, and the next round could not be pushed.

### When something is found that is public already

1. **Tell the owner at once.** The first step to propose is to switch the public repository to
   private, in its settings on GitHub. Copies that others made stay with them.
2. **Never mend it by a forced push.** A commit that was removed can still be fetched by its
   id, and the rules there refuse it anyway.
3. **The way back** is a rewrite in a scratch copy, then a new repository in place of the old.

## Taking something out of the history: a scrubbed copy

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scrub.ps1 -Into ..\bannerlord-access-scrubbed
```

The scrub never touches this repository. It makes a copy in a new folder, rewrites the
copy's history, and then proves the copy against the original.

What goes is named in a plan: `.git\info\privacy-scrub.txt`, inside `.git` like the
private terms, because it names the private things. It holds `find:` and `with:` line
pairs (plain text, applied in order to every version of every file, to every commit
message, and to the names and addresses that commits are signed with), `remove:` lines
(files that leave every commit) and `sums:` lines (files of checksums).

Two things become wrong by the rewrite itself, and the tool carries them over:

- **The names of commits.** Every commit gets a new id. A text that names a commit by its
  id, or by the first seven letters of it or more, names the same commit by its new id
  afterwards, with as many letters. A text can name only a commit that was there before it.
  Where one names a later commit, the scrub stops and says which.
- **Checksums.** A file named by `sums:` gets the sums of the rewritten files beside it, in
  every commit. The frozen record has such a file, `docs/history/0001-0112/SHA256SUMS.txt`.

The proof is the point. After the rewrite the tool reads the original and the copy side by
side and requires, of every commit: the same times and other header lines to the byte; the
same files at the same places, less the removed ones; and every signature, every message
and every file version exactly the original through the plan, with those two things carried
over. Then it searches the whole copy for each text the plan looks for, and for the name of
a commit that would fit two of the copy's commits, and runs the privacy scan over it.
"Proven" means the copy is the original with the plan applied, and nothing else was lost or
changed.

What is public already is not reached by any of this: copies of it are out of reach.

The copy has one branch, `main`, no remote, and new ids for every commit. Making it the
real history (a forced push here, or a push to a fresh repository, which leaves no old
commits behind on the server) is the owner's decision and no step of the tool.

## Putting a scrubbed copy in place

Only on the owner's word. The order matters:

1. **A second check that shares no code with the tool.**
   `python -I tools\privacy-scrub-check.py <original> <copy>` reads the plan itself and
   compares the two histories commit by commit in its own way. It must report 0 problems.
   One test writes a small history twice by hand, before and after, and holds both checks
   to it (`ScrubCarriesOverTests`).
2. **Read every line the scrub changes at the head, as it stands afterwards.** A
   replacement can be correct and still leave a false sentence: an invented folder in
   place of a real one reads as a fact in a document. Where that happens, add a more
   specific line to the plan above the general one, and make the copy again.
3. **Two backups of the unchanged repository**, beside it: the whole folder copied, and
   `git bundle create <file> --all` with `git bundle verify`.
4. **One branch only.** Every other branch goes, here and on GitHub, and every linked
   working folder with it (`git worktree list`): each would keep the old commits. What a
   branch holds of its own is laid on the new history in a scratch clone, checked by itself,
   and pushed again at the end.
5. **In the repository**: `git fetch <copy> main`, check that `git diff --stat HEAD
   FETCH_HEAD` names only what the plan should touch, `git reset --hard FETCH_HEAD`, run
   the tests, then `git push --force-with-lease=main:<old head id> origin main`.
6. **Remove the old objects here**: delete `.git\ORIG_HEAD` and `.git\FETCH_HEAD`,
   `git reflog expire --expire=now --expire-unreachable=now --all`, `git gc --prune=now`.
   `git fsck --unreachable --no-reflogs` must list nothing.
7. **`git ls-remote origin`**: any other branch or tag there would keep the old history.
8. **The privacy scan**, which now must find nothing at all. An entry of
   `tools\privacy-allow.txt` whose finding went with the old words goes too.

The steps from the fourth on are tried with stand-ins first: a bare folder for GitHub, and a
clone of it for this folder. In round 172 that showed a fault before it met the real one.

What the server keeps, and for how long: GitHub's documentation says that after a forced
push the old commits can still be reached by their ids in its cached views until it
collects them, and it names no time. Weeks can pass, and the first four characters of an id
are enough to ask for a commit, which brings all the commits behind it.
GitHub's list of a repository's pushes names the head that a forced push removed, and a switch to public
opens the list to anyone, back to the first day. Commits that were only ever private are
not safe from a switch. That is why the public repository was made new, in round 173: the old
commits never existed there. Round 123's record has the sources.
