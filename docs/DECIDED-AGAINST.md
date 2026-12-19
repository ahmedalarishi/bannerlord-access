# Measured or tried, and decided against

What was measured or tried and decided against, one line each, with the round that holds the reasons, so that nobody builds it without new evidence. The owner's rulings are in `docs/DECISIONS.md`.

A date in brackets is from before rounds were numbered. The round's record is under `docs/history`.

- The options screen's sound preview is not moved onto the sound systems' shared wait. The owner asked for the cleaner of the two ways, so the other way was built once in a scratch clone. It took one statement out of the screen, its own guard against playing twice, and passed every test. It also made the screen engine name a sound class, which no file of it does; the sound code names the screen engine, for the hearing quiz, so the two would name each other. And the wait holds what a system keeps of the answer, of which the preview keeps nothing. [125]
- No thread of its own for the log, for now. One line of the log held the game's thread for 214 ms. A probe on a slow drive took 177 ms for one line with nothing else going on, and 3.7 s for a line that met a write-out the probe had forced; on a fast drive, no line took 3 ms. So the log left the game's folder, and a session's last line counts the lines that kept the game's thread. The first session with a scene counted 309 lines, none over 1 ms. A thread waits for a count that speaks for it. [124, 126]
- The log lies neither in the local app data folder nor in the program data folder. In the first it lay in rounds 124 and 125. Windows gives a program that runs as a packaged app a private copy of the app data folders, shared by every program it starts: a check start's log landed there, and hid the owner's log from the session's tools under the same name. In the second, where the game keeps its own logs, every account of the computer can read what lies there. `.claude/rules/tools.md` has the rule that follows from the first. [126]
- What Documents costs, as far as it was measured. Where a cloud service keeps Documents, each session's log is sent there, with every line the mod spoke. It does not hold a line of the log: a probe in such a folder wrote 504 lines in 180 seconds, the longest 3.7 ms, and 4.7 ms with a write-out forced every 200 ms. Not measured: whether the file is sent while it grows, and what a guard program on Documents costs. [126]
- What three other accessibility mods do with their log, read from their code: two write into their game's own log, wherever that game keeps it, and one keeps a file of its own in the local app data folder. None has a thread for it, and none chose Documents. The owner did: there a player can walk to the log, and every program sees the same file. [124, 126]
- No reflection cache. A read costs about half a microsecond and an idle frame makes less than one. The cost of a key press on a long list is the row list being rebuilt, not the lookup. [113]
- No test groups that skip tests. The suite is made fast instead. [113]
- No file inventory kept by hand. Each source file says what it is in the comment above the type it is named after, and `tools/dev/list-files.py` lists a folder from those comments. [113]
- No coverage target. Coverage is a map of where tests have never been. [113]
- No copy of the game's talk rule in the mod. The game's own prompt and verdict are asked. [92]
- No guessing of a "dismiss" method on an unknown popup. A guessed call could accept something. [2026-07-18]
- No gamepad emulation. The game's screens are reachable through their view models. [2026-07-15]
- No sound banks for the game's own sound engine: code cannot set a sound's pitch or filter there, and the engine drops sounds in battles. [98]
- No instant turn of a ridden horse. The path key holds the rider's own turn key. [107]
- No hand-mirrored "threat" measure as the gate for warning sounds. The attacker's own target, asked of the game, sorts the blows. [105]
- No dip of cue volume while the screen reader speaks: the mod cannot know when it speaks. [100]
- Giving each thing a slightly different pitch, and pressing a crowd's volume together: both were tried and dropped by the two mods studied. [99]
- Plain stereo's loudness by direction is not evened out for now: a cue is 1.5 decibels louder at the sides and 3.4 quieter straight behind than straight ahead. It is the rendering for speakers, and behind is said there by the darker sound too. The owner's word is to note it for later. [143]
- The sound output does not open before the first scene yet. Opening it at the main menu is built since round 145 and switched off, by the owner's word: why the opening is slow has to be understood first. Round 144 took the writing of two files that never change for the cause, and such a file is left alone since. The session after it opened in 16 seconds with both files left alone, so that was not the whole cause. `docs/BACKLOG.md` has the numbers of every slow opening. [144, 145]
- The campaign options do not name a row that a change disabled or enabled. The row says it, with the game's reason, when it is reached. [134]
- No short code for a sound device in place of its name, the assistant's choice. A code made from the name is the same in every log of that player, and a name can be guessed back from it. What tells two outputs apart for the mod is how each renders, and the log says that. [127]
