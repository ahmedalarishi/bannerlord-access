## Round 102: step 1b of the sound engine: cue sounds with their codes, placement, sound files to judge by ear in three renderings, motion and cost measured, the device opened off the game's thread, the library's settings pinned and read back, the head model as ear data, and the combat study (2026-11-28, 1,591 tests, deployed; the auditions await the user's ear, the attack times a fight)

No new notes from the user: this round carries out the approved plan's step 1b (the plan is in the round 100 section). It was built while round 101's answers on the license were still open.

Eleven commits: the device's voices, the cue's shape with the loudness measure, the placement with the cue bank, the auditions, the motion and cost tests, the opening on its own thread, the library's settings, a first record, the combat study with its measuring instrument, the head model with the third rendering, this record.

**What step 1b asked for, and where each part stands**

- Done, all of it: the cue synthesizer and the loudness measure; placement with one code per dimension; rendering tests on all three axes, behind against ahead by a stated amount, the turn without clicks, no clipping, no memory per tick, the load test; the head model as an ear-data file, with its proof, as the third rendering; auditions as sound files; opening the device off the game's thread; a settings file of the mod's own, named through the C runtime and read back; the combat study on paper.
- **What the study could not get from paper**: an attack's times in seconds. The animations' lengths are inside the game's binary assets, so the mod got an instrument that measures them in a fight (section 9). Those numbers, and the user's ear on the auditions, are what step 1b leaves open.

### 1. The device: voices, and the three axes pinned

- `SoundPlacement` is a place from the listener (right, up, ahead, in meters) and a strength. `IAudioDevice.Play` returns a voice; `Move` gives it a new place; `Stop` ends it; a voice can loop. A device with all voices busy refuses a sound and logs once: it never steals one.
- **Decision: brightness and pitch are not the device's business.** The library's own filter acts only above a fixed 5 kHz, which leaves most cues unchanged. "Darker behind" and the glide are made when the cue is made, so they are the same through every output and can be tested as numbers.
- `RenderLayout.AllDirections` renders into four channels that keep every direction apart (first-order ambisonics: the whole sound, then its share to the left, upward and ahead). The convention is the format's own, not the mod's, so a wrong sign of the mod shows (round 48's lesson). `OpenAlDirectionTests` pins ahead, behind, left, right, above and below with it.

### 2. A cue's shape, and the loudness measure

- `CueSpec` is a cue's recipe as numbers: pitch, length, how many overtones and how fast they weaken, how far the cue dies away, a glide in semitones, how much brightness it loses above a corner frequency.
- `CueSynth.Cue` makes the samples. The tick of round 100 is one recipe among others.
  - Overtones the sample rate cannot carry are left out, never folded back.
  - The glide is centred on the pitch, so a rising and a falling cue are mirror images around the same pitch.
  - The darkening is a shelf curve (second order: half the cut at the corner, the whole cut far above), applied to each overtone by where it stands at each moment. A gliding cue is therefore darkened correctly too.
  - A darker cue is made on the scale of the cue as made, so it is also the quieter one, as a sound behind is. A sample beyond full scale is refused, never clipped.
- `Loudness` is the broadcast standard's measure (ITU-R BS.1770, the standard's two filters at 48,000 samples a second). It is checked against the standard's own figure: a full-scale tone of 997 Hz reads -3.01.
  - For cues there is the standard's "momentary" window of 400 milliseconds. A cue is shorter than that, so the number follows its energy: of two short cues at one level, the longer counts as louder, as it does to an ear.
  - grimdark measures the mean over each file's own length, which depends on how long the file is. That is the one place where this differs from it.

### 3. One code per dimension: `CueCoding`, `Placement`, `CueVersions`, `CueSounds`

- `CueCoding` holds the plan's codes as numbers. The cue bank and the placement read the same object, so they cannot disagree. These are the numbers a sounds screen will let a player change.
  - Behind: five steps of darkness, the darkest 10 dB down above the cue's corner.
  - Above and below: a glide of 7 semitones. No glide within 10 degrees of level, or within 1 meter of the listener's height (a step, a table).
  - Near and far: 2 meters and nearer repeats every 0.16 seconds at full volume; 60 meters and farther every 1.0 seconds at 0.35 of the volume. In between, each doubling of the distance slows the repeat by the same factor.
  - Loudness: -26 LKFS for every cue as made. The round-100 tick measures -25.6, and the user called it comfortable.
- `Placement.Place` turns a place into what a cue says about it.
  - The device gets the direction at one meter.
  - Behind is judged on the ground plan only, so height does not brighten it. Only the half behind the listener darkens, growing evenly from the side line to straight behind. That is the rule the players of darkvision-wotr tuned by ear, read in its source.
  - A place that is not a number is no place (round 59's lesson). A call takes no memory.
- `CueVersions` makes a cue in three glides times the steps of darkness, all on one scale. A cue that cannot reach the common loudness without clipping is refused by name.
- `CueSounds` lists two cues. Mod-made sounds, named for how they sound, not for what uses them.
  - Ping: 1,200 Hz, 100 milliseconds, six overtones, bright and bell-like. It peaks at 0.36 of full scale.
  - Tock: 500 Hz, 90 milliseconds, seven overtones, a low dry knock. It peaks at 0.60: a short knock needs more peak for the same loudness.
  - The binaural rendering raises a cue's peak by at most 1.5 dB, measured over all directions.
- **The stated amount for "behind is darker"**: straight behind, a cue has lost at least 6 dB of what lay above its corner and at least 3 dB of its loudness. Measured: the ping 7.9 and 3.9 dB, the knock 6.9 and 3.7 dB.

### 4. Auditions: the scenes measured, and written as sound files

- `SoundScene` (in the tests) puts sound events on a time line and renders them through the real library into memory, each event on the exact sample of its time. A repeating cue is placed afresh at each repeat and paced by its distance, as the engine will do it. A recorded battle will be replayed through the same class in step 3.
- Nine scenes: left and right; eight directions; ahead and behind; above, level, below; near and far; a turn; two kinds of sound; a crowd; a steady tone going around.
- `AuditionTests` holds them to numbers in the binaural and the stereo rendering: left on the left; behind duller than ahead; the glide kept through the rendering; the pace following the distance; a turn to the right passing on the left first; nothing near full scale; the same samples on every run.
  - Measured in the binaural rendering: ahead, 45 percent of the energy lies above 3 kHz; behind, 15 percent, and 3 dB less in level. The crowd of six knocks and a ping peaks at 0.53 of full scale.
  - The library's plain stereo lowers a sound behind by about 2.6 dB by itself, on top of the darker version.
- `tools\render-auditions.ps1` writes the same renderings as sound files into `dist\sound-auditions`: a `binaural`, a `head model` and a `stereo` folder (section 10 has the head model), `index.txt` (what each file holds and what to judge in it), `measurements.txt`. About 27 MB for each rendering.
- Each file says in words what comes next ("Ahead.", "Behind.") and then plays it. The words come from a voice Windows brings, laid into quiet slots; words longer than their slot are refused. A screen reader's own speech bridge is never chosen: it would speak through the screen reader and not into the file. The labels are no part of what the tests measure.
- **What this cannot prove**: the sound device, and what a person perceives. The files, and after them the quiz of step 1c, are for that.

### 5. Motion, memory and cost, measured through the real library

- **A full turn in one second**, updated 20, 30 and 60 times a second: the energy far from a steady tone's pitch stays between -61 and -70 dB of the whole, in both renderings. A hard switch, made on purpose, measures -41 dB (binaural) and -37 dB (stereo), so the measure can fail.
- **The library smooths every change of place itself**, within about two milliseconds. Even a jump across the head measures -58 dB. So the mod's update rate decides how finely a motion is stepped, not whether it clicks.
- **No memory per tick**: a hundred thousand placements, a thousand moves of a voice, and playing on voices that are free again take none.
- **What sounding voices cost**, as a share of one processor core on the development machine:
  - binaural: 16 voices 9 percent, 64 voices 28, 128 voices 52, 256 voices 100;
  - plain stereo: 2, 2.5, 3 and 4.5 percent.
  - A sounding voice in the binaural rendering costs about 0.4 percent of a core, 35 times a stereo voice. 256 binaural voices cannot be kept up on one core here.
  - With the mod's own ear data (section 10) a voice costs about 0.25 percent: 16 voices 6 percent, 64 voices 17. Its filters are half as long as the library's.
  - **This is the budget the director gets.** Sixteen voices sounding at the same instant are about a tenth of one core. A tick sounds for a tenth of a second and then costs nothing, so many more things than sixteen can be tracked.
  - Not verified: the library also has binaural modes that mix all sounds into a few channels first, at a fixed cost. They are blurrier, and a candidate for crowds in steps 3 and 5.

### 6. The device opens away from the game's thread

- `DeviceOpening` starts an opening on a thread of its own and hands its outcome over exactly once, to whoever asks on a later tick. It never speaks and never touches the game.
- The sound check: the F11 press returns at once, and the tick that finds the device open says so. A press while the device is still opening does not open it twice. An opening that takes longer than three seconds is said once.
- Until the device is open, nothing touches it, the watchdog included. `OpenAlDevice.IsOpen` answers without waiting for its lock: an opening holds that lock for most of a second.
- Unloading while the device is still opening waits for it, up to three seconds, and closes it. A device left open at exit could hold the game's exit, and an exit that hangs brings the safe-mode question.

### 7. The library's settings, and the read-back from its own log

- **Found: a settings file elsewhere beats what the mod asks for through the library's interface.** In a try such a file's "sources" replaced the number of voices the mod had asked for. The plan's named risk was real.
- **Round 100 corrected**: its record said two lines of such a file stand under a block name the library does not read. The library's own log shows it reads all three settings.
- The mod writes its own settings file at each start, `BannerlordAccess.OpenALSoft.ini` in the mod's `Logs` folder, and names it to the library, which reads it last; a later file wins, key by key (`Audio/LibrarySettings`). It pins the precise binaural rendering, the ear data inside the library, a ceiling for the number of sounds, and no blending of left and right in plain stereo.
- The library is asked to write its own log, `OpenALSoft.log` in the same folder. At that level it names each settings file it reads, each setting the file makes, and the rendering it ends up with. It writes a few dozen lines when a device opens, none while sound plays.
- After opening a device the mod reads that log back (`Audio/LibraryLog`, with `Judge`).
  - Its own file not read last, a pinned setting missing, or a binaural rendering other than the full one is a warning: logged, and spoken in the sound check's ready line.
  - A settings file elsewhere is named in the log with what it sets.
  - The library's own warnings reach the mod's log. The first one it showed: the mod asked a device that renders into memory for its block rate, which is an error to the library. Fixed.
- **The variables go through the C runtime the library reads them with** (`Adapters/CRuntime`, msvcrt's `_wputenv_s`). Verified: the library's import table names msvcrt's `_wgetenv` and no Windows call for the environment. Tried on purpose: set through .NET alone, the variables did arrive in the test process, where nothing had asked the runtime for its environment before. In the game that cannot be counted on.
- **A folder with any letters in its name**: the settings arrive from one too.

### 8. In the game, on the development machine

The smoke start with the sound check, after deploying: the main menu reached, zero warnings, the game closed by itself.

- The device opened in the background in 895 milliseconds: binaural, 48,000 Hz, 100 mixing blocks a second, ear data "Built-In HRTF".
- The log names the three settings files the library read: one in the roaming folder with three settings, none beside the game's program, and the mod's own, last, with its four.
- Both ticks played. The watchdog paused and resumed the device once while the game loaded.
- Run again after the last two commits: the same result. The mod's settings now also name the ear-data folder, and the game's device still says ear data "Built-In HRTF", as asked.

### 9. The combat study, and an instrument for what could not be read

`docs/COMBAT-TIMING.md` is the study. Read from the game at v1.5.7: its decompiled code and its data files.

- **An attack's stages** as the code names them, on action channel 1 (`Agent.GetCurrentActionStage(1)`): AttackReady and AttackQuickReady (the wind-up), AttackRelease (the swing). `GetCurrentActionDirection(1)` gives the direction. Every melee blow is reported through `MissionBehavior.OnMeleeHit` with what it met (struck, blocked, parried).
- **Who is attacking the player: the game's own rule**, from its block assistance (`SandboxAutoBlockModel.GetBlockDirection`; the custom battle model is the same code). For every human enemy in one of the three stages it multiplies three numbers:
  - in front of the player: full from about 78 degrees off the player's look inward, nothing at about 143 degrees;
  - near: full at half a meter, half at one and a half, a quarter at three and a half, no cut-off;
  - facing the player: full when the enemy looks within 60 degrees of straight at the player, nothing from 120.
- **What this answers.** The plan's answer 4 (combat cues follow sight and fade, nothing straight behind) has numbers in the game itself, and the game's own assistance reaches further around than the picture: to about 143 degrees. And with the block direction on Auto the player's task is one key, so a sound has to say that a blow is coming and in time, not from which side.
- **What the files say about speed** (Native's `native_parameters.xml`, names and values only; what each does is in native code): wind-ups are sped up 2.2 times, swings 1.2, blocks 3.2; a block lasts a quarter of a second at least. An enemy holds a wind-up for at most a quarter of a second, and not at all from half the top melee level on (`AIHoldingReadyMaxDuration`).
- **What could not be read**: the animations' own lengths. `action_sets.xml` names them and `prebaked_animations.xml` holds bone positions, but the seconds are inside the binary assets.
- **The instrument**: `Services/AttackTimingTracker` (pure, 13 tests) with its wiring in the mission behavior. `LogAttackTiming=true` in `settings.txt` switches it on; off by default, nothing spoken, nothing in the game changed. For each attack of an enemy within seven meters it writes one line: "Attack timing: Looter, One Handed Axe, AttackLeft: wind-up 310 ms, swing 190 ms to the hit on you, 500 ms in all, 1.6 m away." A swing into the air and a wind-up given up have lines of their own.
- The wiring is game-facing code. It builds against the game's assemblies and the game starts with it; its first real run is a fight with the line on.

### 10. The head model as ear data: the proof, and the third rendering

- **The proof the plan asked for holds**: the sound library renders with ear data the mod makes itself.
- `Audio/HeadModel` is the model the players of darkvision-wotr tuned by ear, as numbers: a level difference between the ears capped at 12 dB, a time difference of up to 0.66 milliseconds by the round-head formula, a shadow of up to 8 dB above 1.5 kHz on the far ear, and a side fraction made steeper near the middle. It says nothing about ahead against behind or about height: the cues carry those themselves.
- `Audio/EarDataFile` writes it in the library's own format for ear data, which the library's documents describe in full: 826 directions (every ten degrees of height, every five degrees around at the horizon), each a filter of 32 taps and a delay, 80 KB in all.
- The mod writes the file at each start into `Logs\EarData` and names the folder in its settings. A device chooses its ear data by name (`RenderLayout.BinauralHeadModel` for the mod's own). **The game's device keeps the library's own ear data**; nothing a player hears has changed.
- **Found, from the library's log: the folder's entry must end with a comma.** Without it the library listed only the files in that folder and dropped its own built-in ear data from the list.
- **Measured through the real library**: a sound at the right is 12 dB quieter in the left ear and later by the model's delay plus a tenth of a millisecond, which the shadow filter adds at low tones (a real head does the same); ahead, both ears alike and at once. The library's log says it loaded the file. A folder with any letters in its name works in the settings file too.
- Its level is set 1.8 dB down, where the two renderings are equally loud (the average over both cues and four directions).
- The auditions are written in three renderings now, and every scene measurement holds in all three.

### Other things in this round

- **The balance setting**: not built. Windows has a balance for each sound device, which also covers the game and the screen reader. A balance for the cues alone can come through the mod's own ear data, which now exists: one side of the data made louder. To put to the user with the renderings.
- **A wrong folder name** in the build guide's sound library section is corrected.

**Mod words this round (raised)**: "The sound output is still opening."; "Warning: " with its sentences in the sound check's ready line ("the sound library did not read the mod's own settings last, so a settings file elsewhere on this machine may change the sound", "the binaural rendering is not the precise kind", "the sound library's own log could not be read, so its settings are not confirmed", "the ear data in use is 'X', not 'Y' as asked"); the cue names Ping and Tock; the spoken labels and the folder names of the audition files; the lines of the attack timing log, which are written and never spoken.

**Tool lessons**:
- Windows' speech synthesizer registers an operation with the calling thread's context and never completes it. On a test's own thread the test run never ended, though every file was written. It works on a thread of its own.
- A claim about how a library reads its environment is checked two ways: its import table, and the wrong way tried on purpose. The second showed that the wrong way can work in one process, which is exactly why it cannot be trusted in another.
- A library's own log is the read-back when its interface has none.
- A change made on purpose to prove a test can fail must still compile: with warnings as errors, unreachable code fails the build and proves nothing.
- The test framework's analyzer refuses blocking waits on tasks in tests. Plain threads with a time limit do the same work.
- A number in a commit message is counted, not estimated: the ear-data file's directions were first written as 827 and are 826. Caught before the push.
- When a library drops something from a list, its own log says why: the missing comma was one line there.

