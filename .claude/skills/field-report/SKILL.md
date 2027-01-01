---
name: field-report
description: Handle the owner's notes after they played with the mod. Read the session's logs first, hold every note against them, find root causes, and answer under their numbers. Use whenever the owner reports how something behaved in the game.
---

# Handling a field report

## First, before anything starts the game

Copy the two logs into the session's scratch folder, never into the repository: they carry the times of play. They are `BannerlordAccess.log` and `BannerlordAccess.prev.log`, under Documents, in the game's folder there, under `BannerlordAccess\Logs`. PowerShell names Documents with `[Environment]::GetFolderPath('MyDocuments')`; the game's folder in it is `Mount and Blade II Bannerlord`. The mod keeps two sessions, so the owner's next session pushes the older one out. A check start has a folder of its own and touches neither.

A log from rounds 124 and 125 lies in the user's local app data folder under `BannerlordAccess\Logs`. A session's tools may see a private copy of that folder first: `.claude/rules/tools.md` has it. A log from before round 124 lies in the game's folder under `Modules\BannerlordAccess\Logs`, and so does the log of a session that could not use the first place; it warns of that.

The sound library's own log, `OpenALSoft.log`, is always in the game's folder, under `Modules\BannerlordAccess\Logs`, beside the settings the mod gives the library. Give that path to `tools/log-privacy.ps1` as `-LibraryLog`. The game's folder is named in PowerShell by `. tools\Find-Bannerlord.ps1; Find-BannerlordFolder`. Started by itself, `tools/Find-Bannerlord.ps1` prints nothing.

## Then

1. Read the log's first lines: when the session started, the build, and the runtime. The line "Build:" names the version, the commit and when the library was built. A deploy made in the middle of a round carries changes that no commit has yet: its line names the commit before them, and its time tells it apart. A note written from memory may be about an older build than the newest.
2. Count the warnings and errors. A clean session has none.
3. For each note, find its moment in the log. A report from the game is usually right: when a note and the code disagree, look for the fault in the code first.
4. Find the cause before changing anything. A cause that lies in the game is read from the game's own code: the skill `game-research`.
5. Nothing is verified by silence. What the notes do not mention has not been tested and stays on `docs/FIELD-TESTS.md`. An item leaves that list when the owner confirms it or the log shows it; say in the round's record which of the two it was.
6. Go through `docs/LOG-WATCH.md`: the things that are watched for in every log.
7. A choice that needs the owner's opinion is asked in this same round, with the question dialog, one proposal first.
8. The notes go into the round's record in your own words: one or two lines an item, never pasted.

## Lines worth knowing in the log

Every one of these is written by the mod. The words in angle brackets change.

Which build:

- `Build: <version>, commit <commit>, built <date and time>.`: the build that wrote this log.

Where the log lies:

- `The log's folder was named for this start, by the variable BANNERLORDACCESS_LOGS. ...`: the log of a check start, never of a player's session. Its second sentence says whether the game named a place for a player's log; where it named none, the line is a warning and gives the reason.
- `The log lies in the game's folder, under Modules, BannerlordAccess, Logs: ...`: a warning. The log could not lie where the player's files are, and the line says why.
- Neither line: the log lies where a player's log does, under Documents.

What the log keeps to itself:

- `%USERPROFILE%`, `%APPDATA%` and `<Documents>` stand where a line held a path into a folder of the user's own. `<sound device>` stands in the sound library's words where it named a device.
- `The log of the session before this one was not kept. ...`: a warning, the log's first line. The file under the older name is then not the session before, or there is none.
- `Windows did not say where <name> lies. ...`: a warning. A path into that folder stands in this log in full.
- `tools/log-privacy.ps1 -Log <a log> -LibraryLog <the sound library's log>` looks through a log for both, from outside the mod. It prints line numbers and kinds only.

What was said and done:

- `Spoke [<priority>]: <text>`: every line the mod spoke.
- `Activated '<screen>' row: <text>`: every row that was activated.
- `The game's moves of everything: <n> of <m> are watched.`: at the start. Fewer than all means that the game no longer has one of these methods, and a warning names it. What such a key moved is then not said.
- `No descriptor for <type> (movie '<name>')`: a screen of the game that the mod does not know.
- `Message log line left unspoken`: a line of the game's message log that the mod kept quiet, because a screen says it itself or because it is the fleet key's refusal in a scene.
- `What Enter went down on is gone or covered; nothing activated.`
- `The key that opened the text field typed into it; that is taken out.`: a text dialog that was opened with Space or a letter key.
- `Control key pressed.` and `Space pressed: ctrl=<bool>, shift=<bool>`: what the game reported for the modifier keys.
- `Clan lists at open: <counts>`: how many entries each list of the clan screen had. It tells missing content from a failed read.
- `Board game move committed to <square>.`
- `Formation readout suppressed: a screen owns the keyboard.`

On the map:

- `Travel command issued: ...` and `Engage command issued: ...`: what G asked of the game. `encounterAtOnce=True` means that the game meets the target in its next frame, also while time is paused.

In a scene:

- `Scene mode: <mode>. The scene is <name>.` at a scene's start, and `Scene mode: <mode>, after <mode>.` at each change, also ending "set as at the scene's start": the game's own mark of the scene, in the game's names. A fight is "Battle". The combat mode follows it: `Spoke [High]: Combat mode on.` is the mode by itself, `Spoke [Interrupt]` the player's key.
- `The filter in front of the game's keys is in place. One question takes <n> microseconds without it and <n> with it.`: once at the start, and again whenever the row "Combat mode" was switched on.
- `What the game asked of its keys, in a scene: <n> questions a frame, <n> at most, over <n> frames. Kept from it: <key> <presses>, ...`: at the end of each scene, and the same for the time outside one. "none" where no key was kept.
- `The combat mode is switched off (CombatMode in settings.txt).`: at the start, where the player switched it off. No filter stands there then.
- `The game does not ask the filter in front of its keys: ...`: a warning. Every key acts as it did before the filter, and the line names what stands there.
- `F acts on the bracket target: <name>` or `F acts on the chosen interactable: <name>`: which of the two lists the F key followed.
- `Interaction focus handed to the game's F: <name>`, also with "from the seat": the choice was given to the game. `Object used: <kind>` or `Object released: <kind>` right after it shows that the game acted.
- `Sitting via F on <name> at <meters> m.`: the sit without aiming.
- `Player mounted: <name>` and `Player dismounted`.
- `Player agent removed: state <state>.`: the player's own character left the scene. "Routed" is no fall, and the line then ends in "no fall, nothing said".
- `Character '<name>' has no words for what they do: ...` and `has an unworded behavior`: add the words from that line, with a test.
- `Tracking <name> (<id>) at <x>, <y>, <z>.` and `Tracking stopped (<name>).`
- `Way to <name> from <x>, <y>: <n> points, <meters> m, first ... For a body of <radius> m: ...`: a measurement at each press of M, until it is settled why a walk stopped at a fence. "the same" means that the body's width changes nothing. The points are the game's own, to a centimeter.
- Where such a way is "none", the line names which of the game's answers left none: no mesh at the start or at the target, or what the game's search returned. Since round 145 it goes on with where each of the two faces lies, the island it is on and its middle's height above or below the body, and with what the game answers from the body's own place as the game keeps it.
- `Turning the horse toward (<x>, <y>).` and `Horse turn ended: <how>`.
- `Outside the area at <x>, <y>. The nearest point of its edge: <x>, <y>.`: once a second while the game's countdown runs. The player's next places should come nearer to that point when they follow the way back.
- `Switched to first person at the start of the session's first scene`.

How fast:

- `Slow key press: <keys> <place> took <milliseconds> ms. Of that: ...`: the mod's work in the frame a key went down took more than 8 milliseconds. Written the first time for a key and a place, and again only when it is slower than ever there. The place is the screen on top when the key's work ends, so a key that opens a screen is named on the new one. What follows says how much went into waiting for the log, making its lines, writing them and speech calls, and how many garbage collections fell into it. The rest is the key's own work.
- `Slow log line: <n> ms waiting for the log, <n> ms making the line, <n> ms writing it, on <thread>. ...`: one part of one line took more than 8 milliseconds, also outside key presses, by the same rule. Only a line "on the game's thread" kept the game waiting. Time that passed before the write began is not the drive's.
- `Slow speech call: ...`: one call to the screen reader over 8 milliseconds, by the same rule.
- `Log lines this session: <n>. On the game's thread, lines over 1 ms: ..., of them over 8 ms: ..., over 50 ms: ..., over 200 ms: .... The slowest took <n> ms.`: the log's last line, after "Bannerlord Access unloaded." It decides whether the log needs a thread of its own. A log that ends without it was cut off.

Sound:

- `Sound output: library ..., <rendering>, ... opened in <n> ms (<what each step took>)`: how the device renders, and where the time of its opening went. It names no device. The library's files are written into the game's folder and the library is loaded from there; the device and its context are Windows' sound.
- `Sound library prepared: settings in ..., its own log in .... <which files were written> That took: <what each part took>.`: the opening's step "on the library's files", in five parts: making the folders, composing what the two files hold, comparing or writing the two files, deleting the library's old log, naming the settings to the library. Composing is the processor's work alone; the folders, the two files and the old log wait for the drive.
- `The sound output is opened at the main menu, for the sound cues that are on (SoundOutputAtMainMenu in settings.txt).`: only where that line was typed into the settings file. It is off otherwise, and the output opens with the first scene.
- `Path beacon: <state>, the path <where>, <meters> m.`: written when the beacon changes what it sounds, never at every sound.
- `Path beacon course reads in the last minute or less: ...`: what reading the course cost.
- `Path beacon sounds: <cue> on course, <cue> off course, <cue> behind.`
- `Sweep of everything: <n> of <m> targets, <k> of them behind. <counts>.`, from Slash, and `Sweep of 'Hostile': ...`, from Shift plus Slash: each sweep that played. It says how many sounded, not in which order: the order is asked of the owner, or rebuilt from the bracket presses around it.
- `Sweep sound for <kind>: <cue>.`: a sound chosen on the options screen, or read from the settings at the start.
- `Pulses on (from the options).`, `Pulses off (from the options).` and, at the start, `Pulses are on (Pulses in settings.txt).`: the one switch of pulses. `Pulses for <kind>: on.` or `off.` is a kind's switch, and `Pulse sound for <kind>: <cue>.` its sound. `Pulses off for this session: the sound output did not open.`, and the same of the path beacon, is a warning: the cue is silent until the game starts again, or until its option is switched off and on. The settings file still has it on.
- `Pulses in <seconds> seconds: <n> sounds, <counts by kind>; at the most <n> things at once; <n> beats passed for want of a voice.`: one line for each stretch in which pulses ran, with how long it was. A stretch ends at a rest (a screen, a conversation, a sweep, pulses switched off), when the game stood still, after a minute, and with the scene. The sounds divided by the seconds say how dense they were: someone who is no enemy makes one in two seconds. A beat passes when eight voices sound already, which four things seldom bring about.
- `Pulse looks at the scene in <seconds> seconds: ...` and `Pulse reads of the things that are due in <seconds> seconds: ...`: what the two reads cost in that stretch: how many, the average, the longest, and all together.
- `Hearing quiz round <n> done (sound <cue>): ...` and `Hearing quiz table: ...`, one line for each direction with what it was heard as.
- `Attack timing: ...`: only with the timing log switched on. `docs/COMBAT-TIMING.md` says how to read it.

A screen of the mod's own:

- `The keyboard is taken from the game's layer '<name>' ...` and `The keyboard is given back; the game's layer '<name>' has it.` stand around every opening. The two layers should be the same one.
- `The keyboard could not be taken: ...`: a dialog of the game was up.
- `The console's key was pressed. ...`: Alt plus Tilde. What follows says whether the engine's own window came up and was shut again, or was shut by the press. `The keys were hidden from the game: <keys>. ...` follows when the keys stayed hidden after a press, and names them.
- `The keys stay hidden from the game, whether the engine's console window is open or shut. ...`: a warning. The engine's window is left alone until the game sees a key.
- `The keys were hidden from the game, with no press of the console's key: <keys>. ...`: while the mod's console was up, something over the game took these keys, such as a screen reader its commands. The window is left alone. Written once for each set of keys.
- `Console command: <command>`: every command that was run in the mod's console; its answer follows as spoken. `The game brought up no dialog for the console.` where it did not open. `Console check: ...` is a check start's.
- `Something of the game's came up over the options screen`: the game brought up a screen of its own, and the mod's closed.
- `Option changed on the options screen: <key>=<value>.`
