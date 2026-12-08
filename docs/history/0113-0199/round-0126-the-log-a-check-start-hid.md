# Round 126: the log a check start hid

Started and finished 2026-12-08. State: finished.

## The owner's word

Given in the assistant's words, as always.

1. The check of round 125's branch is done: the owner played the sound checks, and all of it sounded as it should.
2. When their session's log could not be found, the owner suspected the app data folder.
3. Asked whether a check start should get a log folder of its own, the owner asked first why the log lies in the app data folder at all. They named one of the three other accessibility mods as keeping its log under Documents, and asked for a look at the other two.
4. The merged branch is deleted, this one only.
5. From round 125's answers: the two logs from before the move are deleted once the next session's log has been read from its new place.

## What was done at once

- The branch of round 125 was merged into `main` without a merge commit and pushed, on the owner's word and with their session's log read. Then it was deleted, here and on the server.
- The two old logs in the game's folder were looked at, copied into the scratch folder and deleted. Both were written by the build before the move. The sound library's log, its settings file and the ear data stay there.

## What hid the log

The owner's log was there all along. This session's tools could not see it.

- The desktop app this session runs in is a packaged Windows app. Every program its tools start runs inside that package: the shells, and the game that a check start opens.
- Windows gives a packaged program a private copy of the user's app data folders. A new file lands in the copy. A read asks the copy first, and the real folder only where the copy has no file of that name. Read from Microsoft's page on how packaged desktop apps run, as updated on 2026-09-30.
- Round 124 moved the mod's log into the local app data folder. From then on every check start wrote its log into the copy, and round 124's check of the new place saw only the copy.
- The owner's session wrote the real folder, as a game does that is started the usual way. The logs of the last two check starts lay over it under the same names.
- With those two moved into the scratch folder, the owner's log showed.
- Verified on the development machine: the copy holds the three app data folders and nothing else. The game's own log of a check start lies in the program data folder beside the one of the owner's session, so that folder is not copied. The session's scratch folder is not in the copy either.
- The copy also holds the speech libraries that the setup program unpacks for its own speech, from an earlier run by these tools. They hide nothing of the owner's.

## What the owner's log shows

311 lines, written by the branch's build, with no warning and no error.

- At the main menu the hearing quiz opened, read its rows, played practice once around and closed.
- In a tavern: the sound check three times, a tracked townsman with the beacon, and seven sweeps of twelve sounds each, out of 41 to 43 targets.
- The options screen opened twice in the scene. Each time the keyboard came back to the layer it was taken from.
- "Path beacon during a sweep" was switched off, a sweep played, and it was switched on again. With it on, beacon lines stand inside a sweep. With it off none does, and one follows right after. That is field test S22, shown by the log.
- The sound output opened in 969 ms at the main menu. 732 ms of that was the loading of the library file.
- The log's last line: 309 lines, none over 1 ms on the game's thread, the slowest 0.1 ms. One line waited 55.4 ms for the log, on another thread, while a saved game loaded.
- Five slow key presses. Three on the map, of 11 to 36 ms. One of 293 ms as a scene began to load, with six garbage collections counted in that stretch, two of them full. And the first bracket press in the scene, 167 ms.
- The sound device was paused six times, each time while the game loaded or closed.
- Of the watch list nothing else showed: no sweep without sounds and none dropped, no missing member, no stuck popup, and no kind of unregistered screen that an earlier session did not have.
- Not shown: who stood under "Friendly".

## Why the log lay in the app data folder

Round 124's reasons, and what that round did not weigh.

- The log lay in the game's folder. On a slow drive, the probe had one line held for 177 ms in a quiet run, and lines held for up to 3.7 seconds while a write-out was forced. In the game one line had taken 214 ms. On a fast drive, the longest was 2.8 ms. So the log had to leave the game's folder.
- For the folder, three other accessibility mods were read. The round's record said that two of them keep the log in the user's profile. That was true and too short.
- Read again in this round, from their public code and their own documents:
    - One has a log file of its own. It lies in the local app data folder, in a folder named after the mod, and is written anew at each start.
    - One writes into its game's own log. That game keeps it in the app data folder for programs with low rights.
    - One writes into its game's own log too, and that game keeps its logs under Documents. Its documents tell a player to send that folder with a report. This is the one that the owner named. Its library also writes a small file beside itself, in the game's folder.
- So none of the three chose Documents. Two lie where their game keeps its log. The one with a file of its own chose the local app data folder.
- This game keeps its own logs in the program data folder, and the player's settings and saves under Documents.
- Not weighed in round 124: Documents and the program data folder. Not known then: the private copy.

## The places, weighed

Measured first, with the game closed: round 124's probe as it was, in a folder that a cloud service keeps.

- A line every 350 ms for 180 seconds: 504 lines, the longest 3.7 ms, four of 1 ms or more, none of 8.
- The control in the scratch folder, 60 seconds: 168 lines, the longest 2.8 ms.
- With a write-out forced every 200 ms, for 20 seconds: a write-out took 2.0 ms at the median and 58.6 ms at the longest, and the longest line took 4.7 ms. On a slow drive the same run had held a line for 3.7 seconds.
- So a folder that a cloud service keeps does not hold a log line. Speed does not rule Documents out.
- Not measured: whether the cloud service sent the file while it grew, and what a guard program on Documents itself would cost.
- This session's tools read a few small files during the first two runs.

The three places:

- The local app data folder, where the log lay when this was weighed. It is inside the user's own profile, and in no cloud service's folder. One of the three mods keeps its file there. Its cost: a program started from a packaged app gets the private copy. That is this session's tools, and not a game started the usual way.
- Documents, in the game's folder there. A player can walk to it, and every program sees the same file. Its cost: where a cloud service keeps Documents, each session's log is sent there, with every line the mod spoke.
- The program data folder, beside the game's own logs. It is not copied and lies in no cloud service's folder. Its cost, by the folder's rights as read on the development machine: every account of the computer can read what lies there, and a second account cannot replace the first one's files.

A check start's own log folder is a second matter, and is wanted with each place: it keeps a check start from pushing one of the owner's two sessions out.

## The owner's answers

Asked with the question dialog, with the facts above.

1. The log moves under Documents, into the game's folder there, beside the saves.
2. A check start writes its log into a folder of its own.
3. The sweeps in the tavern: the kinds could be told apart, and twelve sounds in a row were not too much. That is field test S20, confirmed by the owner.

## What was read from the game's code, v1.5.7

- The engine's start gives the game a file helper, in the class Common of the game's library. On a computer it names a file of the player's under the user's Documents folder and then the game's own name, which the engine supplies. The game's saves and settings lie there.
- So the mod asks that helper for the folder of its log and names no folder itself.
- Whether the helper is there when the game loads its modules could not be read from the managed code alone: the order is the native engine's. The first check start showed that it is.
- Where Windows names no Documents folder, the helper builds the player's folder from the game's name alone, and its place then depends on the folder the game was started in. The game's own saves go the same way. That was read and not tried.

## What was built

Two commits of code, tests first.

- A check start names a folder of its own to the mod, through a variable of the mod's own, and reads the log there. A folder that was named is the mod's only choice, and the variable is gone again when the start is over. A second way of starting leaves the folder to the mod, as in a player's session, and reads the log in a folder that is named to the script.
- The log's first choice is the game's folder under Documents, asked of the game through a new adapter. The game's install folder stays the second choice, and the only one where the game names no place.
- The rule for the place now carries what kind each choice is. The old rule told the game's folder by the number of choices, which a named folder as the only choice would have broken.
- What the log says about its place: nothing where a player's log lies; one line for a folder that was named; a warning with its reason in the game's folder, and where the game named no place for a player's log. So a check start still finds a broken adapter, though its own log lies elsewhere.
- Those lines name the folder in words and not as a path: under Documents the path would carry the account's name into every log a player sends. The reason behind a warning is another matter: "Found on the way" has it.

The documents: the manual's way to the log; the decisions, with the places that were weighed; the instructions, the rule files and the skills, which no longer send a session to the app data folder; the build guide, the code map, the sound plan; the field tests, the backlog, the plan and the status.

## What was verified, and how

- The tests came first. 3465 pass; 3453 did before the round.
- Each new rule was broken on purpose in a scratch clone: 37 breaks, all caught. Before that run one test was tightened: it looked for a line that the script holds twice, and so could not have caught the break it was written for. The run was repeated after the tests' last change: 37 again.
- Verified on the development machine, by five check starts:
    - In the check start's own folder: the main menu, no warning, the line that says the folder was named. The owner's log in the old place kept its bytes, and nothing appeared under Documents.
    - As a player's session: the log lay under Documents, with no line about its place. The game wrote 31 lines there, none over 1 ms on the game's thread, the slowest 0.1 ms. That test log was moved into the scratch folder.
    - With a fault planted in a scratch clone's build, the adapter getting no helper: the check start reported the warning with its reason, and failed. That is the planted hit a checker has to find.
    - The same build as a player's session: the log fell back into the game's folder and warned of it with the reason. That test log was moved out of the game's folder.
    - The real build again, made from the round's last commit of code: no warning.
- For the manual: Windows names the Documents folder "Personal", read from its registry. Its shell resolves that name to the folder the game asks for, and the name with the three folders behind it to the log's folder. A name that does not exist resolves to nothing. No window was opened for this.
- The three checks before the push: each commit built and tested by itself, the commits compared, and the privacy scan. The comparison found one run of lines written twice: three tests each listed the same three values for the game naming no place. They share one definition now.

## What was not verified

- A player's session that writes under Documents. The owner's next session is the first.
- That the Run dialog opens Documents by that name, and whether it takes the name with the three folders in one line. Only a person at the keyboard can check it: field test A10.
- What a guard program on Documents would cost a line of the log.
- Whether a cloud service sends the log while it grows.

## Found on the way

- A privacy matter, told to the owner before anything is done about it. One line of the mod's log, written each time the sound output opens, repeats where the sound library looked for its settings. One of those places is a path inside the user's profile, so the line names the player's Windows account. In the owner's log it is 1 of 311 lines. The sound device's name stands in the log too, and a headset's name can hold a person's. Nothing was changed. It is question Q60.
- The same matter in this round's own warning. Where a folder refuses the log, the reason is the exception's message. On the runtime the game runs the mod on, that message holds the file's full path. Verified on the development machine, in a shell on the same runtime: for a file that another program holds, and for a folder that is not there. It belongs to question Q60 too.
- The log's rotation fails without a word: where the log of the session before cannot be kept, the catch says nothing, and that session's log is written over. It is as old as the rotation. Under Documents a cloud service's program may hold the file, so it matters more now. The backlog has it.
- The app's private copy still holds what these tools left there: the setup program's speech libraries, and the check start's own folder. Neither is read by the owner.

## Left open

- The log of the owner's last session still lies in the old place. It is deleted on the owner's word, once their next session's log has been read under Documents.
- Question Q60, and with it the warning for a rotation that fails.
- The deploy could leave an unchanged sound library file alone. The owner's session was a fifth first load after a deploy, of 732 ms, so the measured range stands: 462 to 1265 ms. The backlog has it.
- Whether the sound output's openings of several seconds were such first loads is still not known. None has come back since the log names the steps.

## What awaits the owner

- A session with this build. Its log is the first under Documents.
- Field test A10: the manual's way to the log.
- As before: A8 and A9 at the main menu, S3, S23 and S24 in a scene, and the smithy's items.

## Where the lasting facts stand

- Where the log lies, and the places decided against, with the measurement: `docs/DECISIONS.md`.
- The private copy of the app data folders, and the rule that follows: `.claude/rules/tools.md`.
- The check start's own folder and the start that writes as a player's session does: `docs/BUILDING.md`.
- The lines that say where a log lies: the skill `field-report`.
- A player's way to the log: `PLAYING.md`, under Troubleshooting.

## The commits

`git log --grep="^Round 126:"` lists them, newest first. In short, oldest first:

- The record opened, and took the owner's answers.
- A check start writes its log into a folder of its own.
- The log lies in the game's folder under Documents.
- The manual says where the log lies now.
- What a session is told about the logs and a check start.
- The decisions, with the log's place and what was weighed.
- The build guide, the code map and the sound plan.
- What the owner's session settled, and what it left open.
- The status and this record.
- What a warning's reason can carry, in the open question, the backlog and this record.
- The tests' shared values, which the comparison of the commits asked for.
- This record's last lines.
- At the end, after the push: one sentence of the status, on what the commits after the deployed build change.
