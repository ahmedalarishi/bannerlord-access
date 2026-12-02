# The sound engine: the plan as it stands

Speech is slow for what changes while the player moves: where the target is, what is around, who is attacking. Sound cues say those things at once. The plan was approved in round 100 and is built in steps. This is its present form; the reasons and the measurements are in the rounds named in brackets, under `docs/history`.

The combat timing study, which step 5 rests on, is `docs/COMBAT-TIMING.md`.

## The decision

1. **The engine is the mod's own.** Everything that decides what is heard is the mod's C#, tested like the sentence builders. [100]
2. **The mixing core is OpenAL Soft, behind a seam** (`IAudioDevice`). It mixes on its own thread, renders with height, and can render into memory, so tests run through the code that plays. [100]
3. **Three renderings**, the player's choice: the library's ear data, the mod's own head model, plain stereo. The option takes hold at the next start. [102, 111]
4. **Many things tracked, few sounding at once.** A director decides who is heard. [111]
5. **Cue sounds are made by code**, matched in loudness by measurement. No sound files. [102]
6. **Nothing is forced.** Every cue has its own switch, off by default. Nothing loads until one is switched on. Speech stays complete without them. [100]

## One code for each thing a sound says

- Left or right: the rendering. Which ear is louder and earlier.
- Ahead or behind: timbre. Behind is darker.
- Above or below: a glide inside the cue. Rising is above, falling is below.
- Near or far: pace for cues that repeat, and pitch. Nearer is faster and higher; volume follows as a second sign. [103]
- What it is: the cue's own sound.
- Volume alone never means anything.

The numbers are in `Audio/CueCoding.cs`: a glide of 7 semitones; five steps of darkness down to 10 dB; a repeat every 0.16 seconds at 2 meters and every second at 60; pitch a fifth lower at 60 meters, in fifteen steps; every cue at one loudness.

## The cue sounds

In `Audio/CueSounds.cs`: the ping (bright, bell-like), the knock (low and dry), the tick (one plain tone, quiet and small). The tick has two limits: behind it is only quieter, and at the side it is the hardest to place. [105, 106]

## Rules for every sound system

- A sound is placed from a read of the game made at the moment it plays. Nothing remembered goes into a sound.
- A system asks the director before it sounds, with its rank: a warning, before what the player asked for, before standing guidance. A hold on the stage ends by itself.
- A number the player's ear may change is a named constant at the top of its class, and a candidate for the options screen.
- The sound output opens away from the game's thread. A game that stops ticking has its sound paused.
- Tests measure sound: rendered through the real library into memory and compared ear against ear. A test's rule is broken on purpose once.
- A listening test for the owner is one question for each file, with the values spoken inside the file. A scene may test its listener: it plays without saying what comes, and says it afterwards.

## The steps

- **1a. The library runs inside the game.** Done. The sound check on F11. [100, 101]
- **1b. Cues, codes, placement, auditions without the game.** Done; every code confirmed by the owner's ear. [102, 103]
- **1c. The hearing quiz.** Its first form is done: eight directions on the numpad, practice, a scored round. The hard pair is a side against the diagonal ahead of it. Still to come: height and distance; the two headphone renderings scored side by side; a moving task in a scene; speech against a crowd of sounds. [106, 107]
- **2. The path beacon.** Done and confirmed in the field. A tick where the next stretch of the path leads, the knock behind; it leads to the tracked target only. [108, 109]
- **3. What is around you, and the director.** Begun. The sweep on Slash and the director are built and await the field. Still to come: pulses (things that sound by themselves, each on its own clock); battles recorded to a file and replayed in tests; a sound of its own for each kind of thing; the quiz and the options screen's preview asking the director. [111]
- **4. What is in the way.** Not started. A person in the way, something solid with its distance, a person on the next stretch of the path, and the test for being stuck. [94]
- **5. Combat.** Not started. Warnings for attacks meant for the player. The gate is the attacker's own target, asked of the game as the wind-up begins, with a wait of about 30 milliseconds. About one second passes from wind-up to blow. [105]
- **6. A sounds screen.** The options screen already holds the first rows. [110, 111]

## What listening and the fights found

- Left and right, all eight directions, height by the glide, the far end, two sounds apart: all read. [103]
- Ahead and behind can be told apart. Far against behind can be told, though not easily. [105, 107]
- The front diagonals against the sides are the hard pair. Through the library's ear data the level difference for a few tones shrinks toward the side, as a real head does it; the head model keeps both signs growing. [103, 104]
- Walking and riding by the beacon alone work. [109]
- In the fights blows came from behind too, where "warnings follow sight" gives none. The rule stands until the owner says otherwise. [104]

## The budget

A sounding voice costs about 0.4 percent of one processor core with the library's ear data and 0.25 with the mod's own. The director's budget is about sixteen voices at the same instant. A read of the beacon's course costs under a millisecond on short routes and about four on a route across a town, so the course is read when a sound is due and never on every frame. [102, 109]

Seven voices at once peak at 0.75 of full scale in the binaural rendering. A denser scene needs the director's budget or the library's limiter before it can clip. [103]

## Where the code is

- `Audio/`: `CueSpec`, `CueSynth`, `Loudness`, `CueCoding`, `Placement`, `CueVersions`, `CueSounds`, `CueBank`, `CuePlayer` for the sounds; `HeadModel`, `EarDataFile`, `SoundRendering`, `LibrarySettings`, `LibraryLog` for the rendering; `SoundWatchdog`, `DeviceOpening`, `SoundCheck` for the device; `SoundDirector`, `ListenerSpace` for the stage; `PathBeacon`, `SweepPlan`, `SurroundSweep`, `HearingQuiz`, `QuizScore` for the systems.
- `Abstractions/IAudioDevice.cs` with `Abstractions/Adapters/OpenAlDevice.cs`: the seam and the library.
- Beside the mod's log, in its `Logs` folder: `OpenALSoft.log`, the library's own account of its start, and `BannerlordAccess.OpenALSoft.ini`, the settings the mod pins for it. [102]
- In the tests: `SoundScene`, `Auditions`, `BeaconScript` and `StageScript` play the real systems into scenes, which are measured and can be written as sound files with `tools\render-auditions.ps1`.
