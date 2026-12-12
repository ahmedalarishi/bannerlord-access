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

Their recipes, with the reasons, are in `Audio/CueSounds.cs`. What each is for, until the player chooses another:

- **The ping**: bright, bell-like. In a sweep, whatever is no person.
- **The knock**: low and dry. The path beacon, for what is behind.
- **The tick**: one plain tone, soft and short. The path beacon, ahead and to the sides. It has two limits: behind it is only quieter, and at the side it is the hardest to place. [105, 106]
- **The coo**: a soft, plain tone that swells. In a sweep, someone on no side. It is heard the most, so it is the softest, and of two recipes the owner chose the plainer. Behind it is quieter more than duller. [121, 122]
- **The chime**: a small chord, a note with its third and its octave. In a sweep, someone on the player's side. [121]
- **The growl**: short, low and rough. In a sweep, an enemy. It says who is there and is no alarm: the warnings of step 5 need a sound of their own. [121]

A kind's sound is the same in a sweep and as its pulse: one row of the options screen chooses it for both. [144]

Two limits on every new sound. It may not move in pitch to have a character, since a glide says above or below. And roughness is the enemy's sign alone: a buzz in the neutral sound would blur the two. [121]

## Rules for every sound system

They stand in `.claude/rules/sound.md`, which is read before any file of the sound engine is changed. In short: a sound is placed from a read of the game made as it plays; a system asks the director before it sounds; a number the ear may change is a named constant; the device opens away from the game's thread; tests measure sound through the real library.

A listening test for the owner is one question for each file, with the values spoken inside the file. A scene may test its listener: it plays without saying what comes, and says it afterwards. The steps are in the skill `listening-test`.

## The steps

- **1a. The library runs inside the game.** Done. The sound check on F11. [100, 101]
- **1b. Cues, codes, placement, auditions without the game.** Done; every code was confirmed by ear. [102, 103]
- **1c. The hearing quiz.** Its first form is done: eight directions on the numpad, practice, a scored round. The hard pair is a side against the diagonal ahead of it. Still to come: height and distance; the two headphone renderings scored side by side; a moving task in a scene; speech against a crowd of sounds. [106, 107]
- **2. The path beacon.** Done and confirmed in the field. A tick where the next stretch of the path leads, the knock behind; it leads to the tracked target only. [108, 109]
- **3. What is around you, and the director.** In progress. [111, 121, 122, 124, 144]
  - Confirmed in the field: the sweep, and the beacon that rests while it plays. In a tavern the kinds could be told apart, and twelve sounds in a row were not too much. [126]
  - Shown by a log from the field: Slash for everything, with a sound for each kind of person and one for things; Shift plus Slash where no enemy is; and the beacon going on during a sweep, which is how the mod starts now. [126]
  - Awaiting the field: Shift plus Slash in a fight.
  - Built in round 144, awaiting the field and the ear: pulses. Everyone near the player repeats their kind's sound by themselves, by the pace of the distance code. The nearest six within 60 meters sound, each kind that is on keeping one place. Two sounds of one kind are at least 40 milliseconds apart. A new thing starts after a share of its period that is worked out from its identity, so nothing begins all at once. Off from the start, switched on the options screen, with a switch for each kind: the three kinds of people on, things off.
  - How pulses stand to the other systems: they are the lowest rank. They rest while a sweep plays, whatever the beacon does then; the beacon goes on beside them. Each sound asks the director for a voice, and with none free its beat passes. Six things seldom fill the eight voices: no sound is longer than the fastest pace, so a thing has two voices at once only when its beat was held back by another of its kind and its next one came on time. The budget is there for when the numbers change.
  - Five listening files ask what the numbers cannot: the pace beside the listener, an enemy among four, how many people can still be told apart, the beacon among pulses, and the rest during a sweep.
  - Still to come: battles recorded to a file and replayed in tests; a sound for each kind of thing that is no person; the quiz and the options screen's preview asking the director.
- **4. What is in the way.** Not built. The research is done, and the owner's word is to measure first: "The walk that stopped" in `docs/history/0113-0199/round-0121-sounds-for-people.md`. A person in the way, something solid with its distance, a person on the next stretch of the path, and the test for being stuck. [94, 121] The game's own calls for a walkable line, the end of the walkable ground, a way's length and a line of sight stand in `docs/history/0113-0199/round-0143-the-pulses.md`. The mod calls none yet. [143]
- **5. Combat.** Not started. Warnings for attacks meant for the player. The gate is the attacker's own target, asked of the game as the wind-up begins, with a wait of about 30 milliseconds. About one second passes from wind-up to blow. [105]
- **6. A sounds screen.** The options screen already holds the first rows. [110, 111]

## What listening and the fights found

- Left and right, all eight directions, height by the glide, the far end, two sounds apart: all read. [103]
- Ahead and behind can be told apart. Far against behind can be told, though not easily: in a sweep, a far thing at a front corner sounds a little like one at a back corner. [105, 107, 121]
- A sweep can be read: each thing's place, ahead against behind, near against far. Five sounds a second are not too fast. [121]
- The three sounds for people are easy to tell apart, near and far, and a sweep of a town square says whether an enemy is there and where. Ahead against behind is hardest straight ahead and straight behind, with no angle to help. [122]
- The front diagonals against the sides are the hard pair. Through the library's ear data the level difference for a few tones shrinks toward the side, as a real head does it; the head model keeps both signs growing. [103, 104]
- Walking and riding by the beacon alone work. [109]
- In the fights blows came from behind too, where "warnings follow sight" gives none. The rule stands until the owner says otherwise. [104]

## The budget

A sounding voice costs about 0.4 percent of one processor core with the library's ear data and 0.25 with the mod's own. The plan reckoned with about sixteen voices at the same instant. The director's budget is eight, since round 144: above five to ten sounds a second the ear takes their sum and no longer each one, and a cue lasts a tenth to a sixth of a second. A read of the beacon's course costs under a millisecond on short routes and about four on a route across a town, so the course is read when a sound is due and never on every frame. [102, 109]

Seven voices at once peak at 0.75 of full scale in the binaural rendering. A denser scene needs the director's budget or the library's limiter before it can clip. [103]

Counted in the listening scenes of pulses: two people on no side, 5 to 8 meters away, make 54 sounds in eight seconds, four make 107 and six make 159. That is about 7, 13 and 20 a second. At 60 frames a second the 40 millisecond rule works out to 50, so one kind sounds 20 times a second at the most. What pulses' two reads of the scene cost is not measured in the game yet: the log gets it once a minute. [144]

No sample of the five scenes' own sounds is above 0.45 of full scale, in any rendering. The spoken labels are laid in after that measure, and with them the loudest of the five files to listen to reaches 0.48. [144]

## Loudness by direction

Measured through the real library: one cue from 24 directions around the listener, both ears together, against straight ahead. [143]

- The mod's own head model: as loud from everywhere, within 0.43 decibels. It was written to keep the two ears' power together the same.
- The library's ear data: it colours by direction, as a measured head does. The ping stays within 1.4 decibels; the tick, the brightest cue, falls 4.2 under at 120 degrees.
- Plain stereo: 1.5 decibels over at the sides and 3.4 under straight behind, the same for every cue. Left so for now by the owner's word; the backlog has it.

## Where the code is

- `Audio/`: `CueSpec`, `CueSynth`, `Loudness`, `CueCoding`, `Placement`, `CueVersions`, `CueSounds`, `CueBank`, `CuePlayer` for the sounds; `HeadModel`, `EarDataFile`, `SoundRendering`, `RenderLayout`, `LibrarySettings`, `LibraryFiles`, `LibraryLog` for the rendering; `SoundWatchdog`, `DeviceOpening`, `SoundCheck` for the device; `SoundDirector`, `ListenerSpace` for the stage; `OutputWait`, `CueSupply` for what the systems share; `PathBeacon`, `SweepKind`, `ThingChoice`, `SweepPlan`, `SurroundSweep`, `PulseChoice`, `PulseBeat`, `Pulses`, `QuizScore` for the systems.
- `Narration/HearingQuiz.cs`: the hearing quiz's session. It shows its rounds as rows of a screen of the mod's own, so it stands beside the screens since round 132; its counting stays in `Audio/QuizScore.cs`.
- `Abstractions/IAudioDevice.cs` with `Abstractions/Adapters/OpenAlDevice.cs`: the seam and the library.
- In the game's folder, under `Modules\BannerlordAccess\Logs`: `OpenALSoft.log`, the library's own account of its start, `BannerlordAccess.OpenALSoft.ini`, the settings the mod pins for it, and the folder `EarData` with the mod's own head model. The mod's log lay beside them until round 124; it now lies under Documents, where the game keeps the player's files. [102, 124, 126]
- In the tests: `SoundScene`, `Auditions`, `BeaconScript` and `StageScript` play the real systems into scenes, which are measured and can be written as sound files with `tools\render-auditions.ps1`. `docs/SOUND-AUDITIONS.md` says what the scenes are and how they are made. `FakeSoundOutput` stands for the sound output in the systems' tests, and `PlayedSounds` steps a frame and names a played cue.
