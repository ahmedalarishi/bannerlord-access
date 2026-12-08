# Round 126: the log a check start hid

Started 2026-12-08. State: open.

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

## Why the log lies in the app data folder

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

- The local app data folder, where the log lies now. It is inside the user's own profile, and in no cloud service's folder. One of the three mods keeps its file there. Its cost: a program started from a packaged app gets the private copy. That is this session's tools, and not a game started the usual way.
- Documents, in the game's folder there. A player can walk to it, and every program sees the same file. Its cost: where a cloud service keeps Documents, each session's log is sent there, with every line the mod spoke.
- The program data folder, beside the game's own logs. It is not copied and lies in no cloud service's folder. Its cost, by the folder's rights as read on the development machine: every account of the computer can read what lies there, and a second account cannot replace the first one's files.

A check start's own log folder is a second matter, and is wanted with each place: it keeps a check start from pushing one of the owner's two sessions out.

## The owner's answers

Asked with the question dialog, with the facts above.

1. The log moves under Documents, into the game's folder there, beside the saves.
2. A check start writes its log into a folder of its own.
3. The sweeps in the tavern: the kinds could be told apart, and twelve sounds in a row were not too much. That is field test S20, confirmed by the owner.

## Progress

- Done: the merge, the branch deleted, the owner's log read, the old logs deleted, the three mods read again, the measurement, the owner's answers.
- Read from the game's code, v1.5.7, for the new place: the engine's start gives the game a file helper, in the class Common of the game's library. On a computer it names a file of the player's under the user's Documents folder and then the game's own name, which the engine supplies. So the mod asks that helper and names no folder itself. Whether the helper is there when the game loads its modules cannot be read from the managed code alone: the first check start says it.
- The build, in two commits, tests first. First: a check start names a folder of its own to the mod, through the variable BANNERLORDACCESS_LOGS, and reads the log there. Then: the log's usual place becomes the game's folder under Documents, and the game's install folder stays the second choice.
- Then: each new rule broken once in a scratch clone; a deploy; a check start in its own folder, and one that writes where a player's session does; the documents; the three checks; the push; this record finished.
- The documents: the manual, the decisions, the status, the plan's step 3 as done, the field tests without S20 and S22, the watch list, the backlog, and where the logs are, in `CLAUDE.md`, the rule files and the skills.
- Until a check start has a folder of its own: no check start without the owner's log copied aside first and the private copy's files moved away after it.
