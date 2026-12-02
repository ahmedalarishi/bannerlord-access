## Round 107: the first scored quiz round read, a hitch that paused the sound, a person faced at the chest, and the path key turning a horse the way a rider does (2026-11-28, 1,948 tests, deployed; the chest-height facing and the horse turn await the user in the game)

The user's notes on round 106: seven items. Before them they played the hearing quiz.

Four commits: the quiz session's three fixes, the chest-height facing, the horse turn, this record.

### 1. What a visitor of the new repository sees (the user's item 1)

Their question: with everything put into a new repository, would someone see that a commit was made months ago, or is that scrubbed away too.

- **They see every commit at its own date.** The dates are part of each commit. The scrub of round 99 left each commit's author, dates and order as they were.
- **Counted in the repository**: 222 commits when the question was asked: 51 from July 2026, 45 from August, 46 from September, 80 from November; the first on 15 July. Author date and commit date are the same in every one of them, so GitHub's commit list and a profile's timeline show the same days.
- What is new in a new repository is only its own creation date, on the repository's page. The history under it starts in July.

### 2. The first scored round of the hearing quiz (the user's item 5: "done")

Their session (the round-106 build), read from the log. No warning.

- **The round**: the ping, forty sounds.
- **The directions are not equally hard to tell apart.**
- It is what the ear differences measured in round 103: the directions behind are the easy ones (the duller sound), the diagonal ahead against the side is the hard pair.
- **Step 1c is done for the directions**, with the ping and the library's ear data. Whether the mod's own head model does better on the hard pair is the next thing the quiz can score, once the game's device can be opened with it.

**Found in the same log, and mended**:

- **Two rounds were started over.** The first after five sounds, the second after three.
- **The sound device had been paused during a sound of the first.** "Sound device paused: the game stopped ticking." stands in the log about every 32 seconds, each time for a tenth of a second, nine times in the five minutes the device was open: at the main menu the game's tick halts for about a third of a second every half minute, and the watchdog's limit was a quarter second. Round 100's watch item had named exactly this sign.
  - **The limit is a second now** (`SoundCheck.StaleAfter`). The cues are single short sounds; a hitch cannot make them sing on. A game that really stopped is still silenced within the second.
  - What halts the tick was not looked for. It is not the mod's doing as far as the log shows: nothing of the mod runs on a half-minute beat.
- **All three rounds carried one seed in the log**, the session's. Each round has its own now, with the round's number ("Hearing quiz round 3 started: ..., seed N"), so that a round's order can be found again.
- **Space on the Sound row** was pressed and said nothing. It says "Left and Right change the sound."

### 3. A person is faced at the chest (the user's item 3: yes)

- `CharacterNavTargetSource` gives every person a point to face, their chest (`Agent.GetChestGlobalPosition`): hostile, friendly and neutral alike. Comma turned to the ground under their feet before.
- **The aim readout follows**: the "aim N degrees up" or "down" of the line read while choosing is measured to the point the key turns to (`NavBearingComposer.ComposeTarget`'s `aimAt`), for a person's chest and a horse's body alike. After Comma the line has nothing left to correct.
- For talking nothing changes (F acts on the chosen person wherever the view points). Against an enemy it is an aiming aid: that is why it was asked first, and the user said yes.
- Not changed: a chair is still faced at the floor under it (not asked; F sits through the hand-over).

### 4. The path key turns a ridden horse, the way a rider does (the user's item 2)

Their question on round 106's proposal: is there no way to turn the horse naturally, where the proposal turned it at once.

- **There is, and it is the rider's own way.** A rider steers with two keys. While one is held, the game raises a turn flag on the rider and writes the key's value into the rider's input, and the engine turns the horse at the rate the horse and its speed allow (`MissionMainAgentController`, v1.5.7, decompiled). So the natural turn is that key, held for the rider until the horse faces where the path leads.
- **Built**:
  - `Services/MountSteering` (pure, tested): which way to hold, always the short way; done within five degrees, and then "Horse on course."; ended without a word when the rider steers or is off the horse; given up after eight seconds, "The horse has not finished the turn."
  - `Hooks/RiderSteering` (game-facing): sets the rider's turn flag and input exactly as the key does, from the input postfix the combat keys use, after the game has built the frame's input. Nothing is written to the horse: no heading, no position, no speed.
  - `MissionNavigator.TurnToPath` asks for the turn through a delegate (`steerMount`) and ends its line with "Turning your horse." when there is a horse to turn. The facing key never turns the horse: it is for looking and aiming.
- **It stays a turn**: one press, one turn. Speed stays the rider's. The next bend needs the next press, as on foot.
- Round 106's instant turn (`Agent.SetMovementDirection`) is not used.
- **For the field**: whether the engine takes the held turn as it takes the key; how a turn at a gallop feels; whether eight seconds are enough for a horse turning on the spot. The direction words while riding still count from the view, which M has just turned along the path.

### 5. The game's lock-on: backlog (the user's item 4)

Their word: it is the game's own thing; nothing to build except, later, a key for it.

### 6. Far to near, confirmed (the user's item 6)

With fifteen steps of pitch the distances are much easier to judge.

### 7. Which sound plays where, made precise (the user's item 7)

Their correction of round 106's note: the mod decides which sound plays in which context; a player may change that later in the settings. It was recorded as if the player alone chose.

### Other things in this round

- **The game's copy**: the round-107 build is deployed and passed the check start with the quiz.
- The middle commit of the round was built and tested by itself in a temporary checkout: four files carried two concerns and were split by a script.

**Mod words this round (raised)**: "Turning your horse.", "Horse on course.", "The horse has not finished the turn."; "Left and Right change the sound."

**Tool lessons**:
- A watch item written three months of rounds ago was the answer: "many of them while the game runs smoothly would mean the limit is too tight". Read the watch list when a log shows something odd.
- A restart that the user reports is a finding. The log said why before they were asked.
- A test run with `--no-build` answers for the last build that succeeded. After a build error it says "passed" for code that no longer exists: build first, then believe.
- A public test method cannot take a type that is not public; the theory's cases are then written as words or numbers.

