# Round 127: the log names no account and no sound device

Started and finished 2026-12-09. State: finished.

## The owner's word

Given in the assistant's words, as always. Both are answers to the two questions that closed round 126, given after its record was finished.

1. The log of the last session, which still lies in the old place, is deleted after the next session's log has been read under Documents. Nothing is to be done about it now.
2. The mod's log writes paths without the account's name, and it logs the sound device without its name. That answers question Q60.

## What the reading found

Read before anything was built, in the mod's code, in the sound library's own file and in the logs set aside in round 126.

- The account's name can reach the log only in text that is made while the game runs: a path inside the user's profile. The build itself writes nobody's folder into the library: since round 98 every source path is mapped, so a stack trace names none.
- Three ways such a path gets in. The line on the sound library's settings repeats the places the library looked in, and one of them is inside the profile: it is written each time the sound output opens. The reason behind a warning is an exception's message, which holds the file's full path. And the game's own folder, where a player has installed the game inside their profile.
- Every line reaches the log's file through one place, the file's sink. A path can be shortened there for every line at once, also for lines that later rounds add. The log service is the wrong place: the tests make one in 133 places, and each would have to be handed the folders.
- The sound device's name stood in one line, the one that describes the opened output. Nothing speaks it: the sound check's spoken line names the rendering only.
- The library's own warnings are passed into the mod's log word for word, and several of them name a device. Read from the texts in the library's file, v1.25.2: the library names a device in twelve forms of line, when it lists, opens, creates, reopens or removes one.
- The sound library's own log is the library's file, in the game's folder. It names every sound device and holds full paths. The mod sets how much the library writes there, and reads its settings back from it. It is not the mod's log, and it is left as it is. That is a finding for the owner.
- The setup program keeps a small log beside itself: a line at each start through Steam's Play button, which names the game's program by its path, and a line for what went wrong on the way.
- The log's rotation: where the log of the session before cannot be kept, the catch says nothing. Round 126 put that on the backlog, to wait for this answer.

## What was decided, and by whom

The owner's two rules stand above. No question had to be asked before the building. What the assistant settled within the owner's word, each told in the reply:

- Three short names, not one. The owner's choice spoke of the profile's folder. Documents and the roaming app data folder get names of their own: a Documents folder that a cloud service keeps can carry an employer's or a school's name, and one on a network carries the network's. `%USERPROFILE%` and `%APPDATA%` are Windows' own names; `<Documents>` is the log's own, since Windows has none.
- No short code for a device in place of its name. A code made from the name is the same in every log of that player, and a name can be guessed back from it. Where the library's words named a device, `<sound device>` stands.
- The shortening sits where a line goes into the file, and not in each line's maker. A later round's line is covered without anyone thinking of it.
- The check from outside is stricter than the mod's rule: it also reports a folder whose name only begins like one of the user's.
- The manual's sentences on what a log holds: plain wording, and no larger than the fact.

One addition was not asked for, and is put to the owner at the round's end as question Q62: the setup program's own log follows the same rule. It was the choice that is easiest to undo, one call in one place.

## What was built

Nine commits of code and tests, tests first.

- One class knows the folders that Windows keeps for the person at the computer, and writes each by its short name. It asks Windows once when the log opens, and takes the answer without a look at the drive, so a folder on a network that cannot be reached keeps nothing waiting. A folder is found in either case of its letters, with slashes of either kind, and with one slash or several between two names. Where one folder lies inside another, the inner one gives its name. A folder whose name only begins alike is another folder.
- Every line passes that class on its way into the log's file. Where Windows does not name one of the folders, the log says so in a warning at its start, and that a path into that folder stands in the log in full.
- The log's first line now says when the session before could not be kept, with the reason, and whether the file under the older name is from an older session.
- The line on the sound output names no device, and the adapter no longer asks the library for the name.
- What the mod keeps of the library's words names no device: the warnings, what a settings file sets, and the rendering. The names are gathered from the whole of the library's log first, since a warning can stand before the line that lists the device it names, and the longest goes first, since the library also writes a device's name behind its own. A device that an earlier opening listed is known at a later one.
- The cut of the library's log into what was read before and what is new moved out of the device's adapter into the class that reads it, where tests hold it. It is made in bytes, as the file counts.
- The setup program's log is written by a class of its own now, through the same folder class.
- A script looks through a log from outside the mod: `tools/log-privacy.ps1`. It asks Windows for the user's folders, takes the sound devices from the library's own log, and prints line numbers and kinds only. The check start runs it over the log of the session it started, fails on a finding, and then prints no line of that log.

The documents: the manual's Troubleshooting; the decisions, the questions and the backlog; the field tests; the rule files for game-facing code, for sound and for scripts; the skill for a field report; the build guide, the code map and the sound library's page; the status.

## What was measured

On the development machine, what the shortening costs one line of the log.

- On the Release build: 0.05 microseconds for a line of 23 characters that names no folder, 0.07 for one of 49, 0.4 for one of 330, 0.7 for a line of 97 that is written short, and 3.7 for an exception's text of 2,076.
- On the Debug build: 0.3, 0.3, 1.4, 3.4 and 11.
- The first way that was written looked for every folder at every character. On the Debug build it took 5.9 microseconds for the shortest line and 831 for the longest. It was replaced before the first commit: the search now goes for one mark of each folder, the colon behind a drive's letter or a network folder's first slash.

## What was verified, and how

- The tests came first. 3566 pass; 3465 did before the round.
- Each new rule was broken on purpose in a scratch clone. The first pass had 82 breaks: 76 were caught, five were not, and one did not compile. Each of the five broke code that is needed, so each got a test:
    - a folder on a network, written with forward slashes;
    - a folder that would begin inside one already written short, where the line would have been lost;
    - a folder named by letters alone, which would have stopped the log from opening;
    - a sound device whose name is only blanks;
    - the adapter's memory of how far the library's log was read. The library draws no warning in a test, so the test plants one in what was read already.
- A sixth rule without a test was found by reading: the check start printing no line beside a finding. The second pass ran those five, the break that had not compiled in a form that does, and one for the sixth rule: seven breaks, seven caught.
- One new test failed once in a whole run and passed in the next. Read from the code: it opened a real file by the real clock, and a write slower than 8 ms adds a line of its own, so the lines stood one further down. The tests that open a real file now use a clock that stands still. The class then passed three times in a row.
- Verified on the development machine, by four check starts:
    - The real build with the sound check: the main menu, the sound check played, no warning. The line on the output names no device. The settings file in the roaming app data folder is written with `%APPDATA%`. The script found nothing, and said that it had looked for four folders and for the devices that the library had listed.
    - With a fault planted in a scratch clone's build, every line going into the file as it came: the script named the one line that held a path into a folder of the user's own, the check start printed no line of the log though it was asked for three kinds, and it failed. That is the planted hit a checker has to find.
    - The real build again, once plain and once with the sound check: the main menu, the sound check played, no warning, nothing private. It is made from the round's last commit of code; the commits after it change documents, rule files, one test file and the list of accepted findings.
- The owner's own logs after the four check starts: the log in the old place has the bytes it had when the round began, and the folder under Documents holds no file yet. Each check start wrote into its own folder.
- The script against the machine's real list of devices: each device that the library had listed in the game was planted in a small log of its own, inside a warning in the library's wording. The script named the line each time, failed, and printed no name. With nothing planted it passed.
- The library lists the sound devices at its start without being asked: its log held the listing in the tests' own process and in the game, though the mod no longer asks for a device's name. All of those lines were in a form the script reads.
- The three checks before the push: each commit built and tested by itself, the commits compared, and the privacy scan. The comparison found one run of six lines written twice: two tests of the log's file each built the folder that two sessions left. They share one helper now, and the twelve breaks of that file ran again afterwards: twelve caught. What the scan named stands under "Found on the way".

## What was not verified

- A player's session. The owner's next one writes the first log under Documents; the script is run over it then.
- The two new warnings in the game: for a session that could not be kept, and for a folder Windows did not name. Tests hold them, the first with real files.
- A short name other than `%APPDATA%` in the game. No line of a check start's log held a path into the profile or into Documents.
- The library naming a device in a warning, in the game. None came up. The forms of its lines are held by tests, as they were read from the library's file.
- Ten of the twelve forms were never seen written here: the listings of the two older ways of sound on Windows, the lines for opening, reopening and removing a device and for one that records, and the three of JACK, a way of sound that needs a server of its own. What the last three mean was taken from their form. Seen written: the listing of Windows' present way of sound, and the line for a created device.
- The setup program's log in a start through Steam's Play button. Tests hold it, with real files.

## Found on the way

- A privacy matter, told to the owner before anything is done about it. The sound library's own log names every sound device of the machine, and it holds the full path of a settings file in the roaming app data folder, and so the Windows account. Nothing sends that file anywhere, the manual does not name it, and each start of the game writes it anew. Nothing was changed. It is question Q61.
- The time before each line of the log is written by the culture of the thread that logs. Tried outside the game: under another culture the same call writes it another way. The line that names the build writes its time one way everywhere. Whether the game sets a culture of its own was not read. The backlog has it.
- The round's check starts each loaded the sound library for the first time after a deploy: 1416 and 1572 ms, of the 1844 and 1939 ms the output took to open. Both lie above the range that round 125 measured. The backlog has them, with its item on the deploy writing an unchanged library file anew.
- The privacy scan before the push named eight values in this round's tests: three account names, four folders and a network share. Each was made up for a test of the rule that writes such paths short. They are false alarms, and the list of accepted findings takes a false alarm without the owner's word: each is entered there with its reason, and the owner is told in the reply. Five of the eight need not have come up: the scan knows names that are nobody's, and the tests could have used them. The rule file for tests says so now.
- Found after the round's push, while the question on the library's log was put together for the owner. Asked of the bundled library itself, on the development machine: its lookup for its own functions gives one that, by its name, hands the library's log lines to the program that asks. The library's file does not export that name. A known function and a planted name were asked beside it: the first was given, the second was not. What the function does was not read. It gives question Q61 a way that the question did not have, a library that writes no file, and it stands in the backlog.
- This record's opening said at first that the setup program writes a line only when it cannot start the game. Its code says otherwise: a line at every start. It was corrected before the building, and that log now follows the rule.

## Left open

- The log of the owner's last session still lies in the old place. By the owner's word it is deleted once their next session's log has been read under Documents.
- Question Q61, the sound library's own log.
- Question Q62, the owner's word on the setup program's log.
- What the rule does not reach: a folder that only the player chose and that lies outside the three, such as the game's own; the short form of a path that Windows makes with a tilde; a device that the library's words name and that it never listed.
- Two documents stand close to their limits: the field tests' first file at 19,951 of its 20,000 characters, and the build guide at 38,984 of its 40,000. The next addition to either wants room made first, by a split by purpose.

## What awaits the owner

- A session with this build. Its log is the first under Documents, and the first of a player's that is looked through for a folder of theirs and for a sound device.
- Field test A10: the manual's way to the log.
- As before: A8 and A9 at the main menu, S3, S23 and S24 in a scene, and the smithy's items.

## Where the lasting facts stand

- The ruling, what was chosen within it and what it does not reach: `docs/DECISIONS.md`.
- What a line of the log may hold: `.claude/rules/game-facing.md`, under Logging. That no line names a sound device: `.claude/rules/sound.md`.
- The check start's check of the log, and the script by itself: `docs/BUILDING.md` and `.claude/rules/tools.md`.
- What a reader of a log meets: the skill `field-report`.
- What a player is told: `PLAYING.md`, under Troubleshooting.
- The library's lines that name a device, and what an update of the library has to check: `libs/openal/README.md`.
- Which made-up names a test may use without a finding: `.claude/rules/tests.md`.
- What the sound library itself offers for its log's lines: `docs/BACKLOG.md`, under "Before a release".

## The commits

`git log --grep="^Round 127:"` lists them, newest first. In short, oldest first:

- The record opened.
- The log writes the user's own folders by short names.
- The log says when the session before could not be kept.
- The sound output's line names no device.
- The sound library's words name no device.
- The setup program's log follows the same rule.
- A check start refuses a log that names something private.
- The class that reads the library's log also cuts it.
- Six rules that no test held get one each.
- The manual says what a log holds and what it does not name.
- The owner's ruling goes into the decisions.
- What the next log has to show.
- The rules and the guides name what a log must not hold.
- The addition that was not asked for becomes question Q62.
- Two more first loads of the sound library, measured.
- Two tests of the log's file share one setup.
- The rule on a device's name stands with the sound rules.
- Eight invented values in the round's tests are false alarms.
- A made-up path in a test uses a name the privacy scan knows.
- The rule for made-up paths names a share's host too.
- The status, and this record finished.
- After the push: what the sound library offers for its own lines, in the backlog and in question Q61, with a line of this record.
