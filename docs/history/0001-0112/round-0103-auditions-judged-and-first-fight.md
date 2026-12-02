## Round 103: the auditions judged by ear, the cues a little less sharp, pitch as a sign of the distance, two measures that stand in for hearing, the first attack times from a fight, and the license questions (2026-11-28, 1,711 tests, deployed; the changed auditions await the user's ear, the license steps their word)

The user's notes on round 102: a verdict on the nine audition files, three observations, one question, questions on the license proposal, and the go-ahead for the attack timing log. While the round was being built they fought in the arena with the log on.

- **Confirmed by the user's ear** (the round-102 audition files):
  - left and right on their sides; all eight directions told apart; the pitch heard rising and falling; the far end easy to hear; the turn followed all the way around, and the eight directions much easier while turning; the two sounds easy to tell apart; the ping followed across the crowd; the steady tone without clicks or crackle.
  - Which rendering is best is an open question; the quiz of step 1c will score the renderings.
- **Their observations**:
  - The three directions behind were easier to tell at once than ahead-and-right and ahead-and-left.
  - Behind sounds quieter; whether that is enough has to be tested in practice.
  - Judging a distance needs the pitch.
  - The sounds are slightly too sharp, the ping most.
- **Their question**: can the assistant not judge the sounds too, through some tool.

Six commits: the sharpness measure with the softer cues, the pitch for the distance, the attack times with the instrument's two changes, the ear differences, the notices on the System Access file, this record.

### 1. The cues a little less sharp, and a measure for "sharp"

- `Sharpness` (in the tests, pure): how sharp a sound is to an ear, in acum, the unit of psychoacoustics for it.
  - It asks where a sound's loudness lies along the ear's own frequency scale (the critical bands, in Bark), and counts what lies high for more: the weighting of the German standard DIN 45692.
  - It is that weighting over a loudness taken band by band. It leaves out the spread into neighbouring bands and the ear's own frequency response, so a plain 1 kHz tone reads 0.94 and not the standard's 1. The numbers compare sounds of one kind with each other; they are not standard values.
  - What lies sixty decibels under a sound's strongest band does not count.
  - Held to nine facts before it was trusted, and broken on purpose once.
- **Measured**: the ping was 2.14 acum, the knock 1.10. The plain tick of the sound check, which the user had found not too sharp in round 101, is 1.42.
- **Found**: among a cue's overtones, how strong each is matters little to sharpness; which ones are there matters most. Lowering all overtones a little (rolloff 0.85 to 0.78) took 4 percent off; removing the top one took 13.
- **Changed** (`CueSounds`): each cue lost its top overtone. The ping has five (1.86 acum, 13 percent less), the knock six (1.05 acum, 5 percent less).
- Each darkening corner came down a little (2,600 Hz and 1,300 Hz), so that behind differs from ahead by more than before: the ping loses 8.5 dB above its corner and 4.3 dB of loudness straight behind (was 7.9 and 3.9), the knock 7.7 and 4.0 (was 8.4 and 3.7).
- `CueSoundsTests` holds both cues to the sharpness they have now, so that a later change cannot make them sharper unnoticed.

### 2. Pitch as the third sign of the distance (the user's design)

- **Why they are right**: the pace takes two repeats to hear, and a cue that plays once (a sweep over the things around) has no pace at all. The pitch is there in a single cue.
- **How it fits "one code per dimension"**: the pitch that says the distance is the whole cue moved down; the glide that says height is a move inside one cue. The round's tests measure them together.
- `CueCoding`: `PitchSteps` (8) and `FarPitchSemitones` (7, a fifth). Zero switches the sign off.
- `Placement`: `PlacedCue.Lowering`, 0 near to the last step far, each doubling of the distance by the same step: the rule the pace and the volume already follow.
- `CueVersions`: every cue in every step of pitch too (8 steps, 3 glides, 5 steps of darkness: 120 versions of each cue).
  - A step moves the cue's darkening corner down with its pitch, so a far cue has as much to lose behind as a near one.
  - Each step is brought to the common loudness by itself. A lower cue therefore brings no hidden change of volume; the volume says the distance by its own rule.
- **The numbers**: the ping runs from 1,200 Hz at two meters to 801 Hz at sixty, the knock from 500 Hz to 334.
- **Why a fifth and no more**: the two cues were told apart mostly by their pitch. With a whole octave the far ping (600 Hz) would sit beside the near knock (500 Hz). With a fifth the lowest ping stays at 801 Hz, well above the highest knock; a test holds that. A wider span needs cue sounds that differ in more than pitch.
- **Held at every step of pitch**: the one loudness; the stated difference of behind from ahead (6 dB above the corner, 3 dB of loudness); no version near full scale (strongest samples: ping 0.36 near and 0.38 far, knock 0.59 and 0.64); silence at both ends; a farther version never sharper than a nearer one (ping 1.86 near, 1.32 far).
- **Auditions**:
  - The height scene keeps its three places at one distance now, so only the glide differs there.
  - A tenth scene, "far or behind", sets the two signs that could be mistaken for each other side by side: far is the lower and quieter sound, behind the duller one at its own pitch. Its cues come at one fixed pace, so the pace gives nothing away.
  - Measured through all three renderings: the pitch climbs the whole fifth from sixty meters to two and never steps down on the way; behind keeps the pitch of its distance; far is quieter ahead and behind alike.
- The rule was switched off on purpose once: nine tests failed.
- **To raise with the user's verdict**: pitch can mean one thing. With the distance taking it, ahead against behind stays the duller sound. Their thought that pitch might also help the directions ahead is answered by section 3 and by the beacon's own tone for "on course" in step 2.

### 3. What tells an ear left from right, measured (the second measure that stands in for hearing)

- `EarDifference` (in the tests, pure): from a stretch of rendered sound, how much louder it is in one ear and how much earlier it reaches it. Those two differences are what a listener places a sound by. The time difference is the shift at which the two ears agree best, read between two samples. Held to sound made with known differences, down to half a sample.
- The auditions' `measurements.txt` lists both for each of the eight directions in each rendering, in plain sentences, with each cue's pitch range, sharpness and strongest sample.
- **What it showed at once**, for the ping five meters away:
  - binaural, the library's ear data: ahead and to the right, the right ear is louder by 10.9 dB and earlier by 555 millionths of a second; straight to the right by 7.8 dB and 882. **The level difference shrinks from the diagonal to the side**, where a listener expects it to grow; only the time difference grows. Behind and to the right: 10.2 dB and 292.
  - head model, the mod's own: 12.6 dB and 430 at the diagonal, 16.6 dB and 685 at the side. Both grow together. Behind and to the right: 11.8 dB and 438.
  - stereo: 22.5 dB at the diagonals with no time difference, and at the side only one ear gets the sound. Plain stereo is for loudspeakers.
- **Checked with a burst of noise**, which has no pitch to mislead the measure: the library's time differences are the same (521, 851 and 281), and for noise its level difference does grow toward the side (12.2 to 15.8 dB). So the shrinking is the ping's own tones on the library's ear data, which is how a real head treats single tones.
- **It matches what the ear found without the numbers**: ahead-and-to-one-side was harder than the directions behind, which carry the duller sound as one more sign.
- **A prediction for their next listen**: the front diagonals should be easier to tell from the sides in the head model.

### 4. The question about hearing

- There is no tool that lets the assistant take in sound: no sound reaches it, and nothing in the session's tools changes that.
- What can be had is measuring what a hearing would get. Two such measures were built this round and both earned their place within the hour: sharpness turned the wish for softer sounds into a number, and the ear differences explained an observation of the user's and produced a prediction.
- The measures before them: the loudness of the broadcast standard (round 102), energy far from a tone as the sign of a click (round 102), one ear against the other in every rendering test (round 100).
- **Candidates, not built**: a table that predicts which pairs of directions will be confused, from the ear differences against the smallest differences a listener notices; how much a crowd of cues covers speech, where the plan's masking test has only the user's ear so far; pictures of a sound's frequencies over time, which the author can look at.
- **What no measure replaces**: whether a sound is pleasant, whether a code can be learned, and what the user's own ears make of all of it. That is what the auditions and the quiz are for.

### 5. The first fight with the attack timing log

- `LogAttackTiming=true` was added to the mod's `settings.txt` in the game folder on the user's go-ahead. It is still there.
- **Checked first, against the v1.5.7 code**: the instrument listens to enemies by the game's own test, the same one the game's block assistance uses. In the training field the first melee trainer is on the defender team and the two trainers of the advanced part switch to the player's enemy team for the fight; the block assistance worked against the first trainer in rounds 9 and 10, so that test holds there.
- **The session** (an arena practice): 118 attack lines, no warning and no error. The instrument's first run in a fight.
  - 46 blows were measured.
  - 39 attacks near the player reached nobody, or someone else: an arena practice is all against all, and the instrument listens seven meters around.
  - 7 wind-ups were given up, five of them after one frame.
  - 26 lines were the instrument's own fault (below).
- **The times**, for the 46 blows that met the player (the shortest; the value half of them stayed under; the longest):
  - the wind-up as seen: 0.24, 0.50 and 0.60 seconds;
  - the swing to the blow: 0.16, 0.43 and 0.61 seconds;
  - the whole attack: 0.55, 0.92 and 1.11 seconds.
  - By weapon, the swing to the blow: one-handed swords 0.36 to 0.52 seconds (37 blows), two-handed polearms 0.47 to 0.56 (5 blows).
- **What they say**:
  - The wind-up as seen is the drawing back plus the holding. 36 of the 85 wind-ups seen lasted 0.50 to 0.55 seconds, which fits the game's rule that an enemy holds a drawn weapon a quarter of a second at most (`AIHoldingReadyMaxDuration`): about a quarter to draw back, then the hold. Better fighters hold less.
  - A sound at the start of the wind-up leaves about nine tenths of a second, six tenths at the least here.
  - A sound only at the start of the swing leaves about four tenths: after the sound's own delay and a person's fifth of a second, about a sixth of a second for the block to rise. Possible, and too tight to be the only warning.
  - Almost half of the attacks nearby were not for the player. A warning for every wind-up in reach would cry wolf.
- **The instrument's two changes** (`AttackTimingTracker`, tests first):
  - After a blow landed, the rest of the same swing was counted as a second attack with "wind-up not seen": all 26 such lines followed a blow of the same fighter. A blow's follow-through is not an attack any more, and a second report of the same swing is no line.
  - `Services/AttackThreat` (new, pure, 22 test cases): the game's own measure of whether an attack is meant for the player, as numbers: the three factors its block assistance multiplies (in front of the player, near, facing the player), mirrored from the code down to how the game makes a vector of no length one long (it becomes "along y"; read in the decompiled `Vec3.Normalize`). Each line now ends with its value at the start of the wind-up and at the start of the swing, and the three factors: "..., 1.1 m away, threat 0.30 at the wind-up and 0.61 at the swing (in front 1.00, near 0.63, facing 0.98)."
  - This is also the rule the warning sounds will be gated by in step 5, so it is a tested piece of that step already.
- `docs/COMBAT-TIMING.md` has the figures, the line format, and where to fight: the training field's first melee trainer holds each blow back by script, so his wind-ups are long by design.
- **Deployed and checked** with `tools\smoke-start.ps1` (the main menu reached, zero warnings, the game closed through its window), so the user's next fight records the new lines. The user's arena log was copied aside first: a check start is a session, and the mod keeps only two.

### 6. The license questions (the user's items 1 to 4)

- **The System Access client** (items 1 and 1.1).
  - What it is: the small library through which a program hands text to System Access, a commercial screen reader first made by Serotek. Tolk carries it for that one screen reader.
  - Is it true that dropping it affects nothing else: yes, verified two ways. Tolk looks for the file by name when it starts and does without it when it is missing (`LoadLibrary` in its `ScreenReaderDriverSA.cpp`), and the mod's own preload marks it as not required. Without it, a System Access user would hear the Windows voice.
  - **Found, on digging**: its makers published the library themselves on 2025-02-02: `PneumaSolutions/sa-api` on GitHub, version 1.0.0, **under the MIT license**, written anew, with a build (`sa-api-1.0.0.zip`, 12,077 bytes; GitHub shows no checksum for it). Its notes say an application has to ship the library with it, and that the new build may be given the old file's name. Its header offers the four calls Tolk's driver looks up.
  - The file bundled here is the old build, which came without any license text. The notices and `libs/tolk/README.md` say so now.
  - **Round 101 corrected**: it said the screen reader "is no longer sold". That was not verified then and is not now. What its makers' site says: feature development has stopped and the product is maintained as needed (a post of June 2022); the browser version ends with Internet Explorer. A page that a search result quotes as saying "discontinued" answers "not found" today.
  - **Proposed, awaiting the user's word and their permission for the download**: replace the old file with the MIT build under the old name, checked the way the sound library was (its checksum recorded, 64-bit, the calls offered by name, what it needs from Windows). System Access keeps working, and no bundled file is left with unknown terms.
- **Harmony** (item 2): the user's decision, it stays bundled with the installer. Open: the bundled copy has never run on v1.5.7 here. One check start with it in place of the Workshop copy settles it; it was left for a moment when the user is not about to play.
- **0BSD against MIT** (item 3): both let anyone use, copy, change, sell and relicense the work, and both disclaim warranty. MIT has one condition, that the copyright line and the license text stay on copies. 0BSD has none. The proposal stands: 0BSD, which is the user's wish as a license.
- **Anthropic's terms** (item 4), read on 2026-11-28:
  - Claude Code's documentation says which terms govern its use: the Consumer Terms with Free, Pro and Max accounts, the Commercial Terms with Team, Enterprise and API accounts.
  - Consumer Terms, effective 2025-10-08: Anthropic assigns to the user whatever rights it has in what the service produces, "if any", as long as the user keeps the terms. It promises neither that the output is original nor that it is protected. There is no indemnity for consumers (the commercial terms have one). No attribution is required.
  - Its restrictions bind the person using the service (not to build competing models with it, the usage policy). They do not travel with the code to people who receive it.
  - The open part is copyright law, not Anthropic: the U.S. Copyright Office's report of January 2025 says prompts alone do not make an author, while a person's selection, arrangement and changes can be protected. Other countries differ.
  - For a license that asks nothing, none of this changes anything: whatever rights exist are given away, and where none exist nobody could restrict the code anyway.

### Other things in this round

- **The game's copy**: the round-103 build is deployed. Nothing the player hears has changed: no cue plays in the game yet, and the sound check's tick is the old one.
- **The crowd audition's loudest sample** rose from 0.53 to 0.75 of full scale in the binaural rendering with the pitch sign (0.43 in the head model). Seven voices; a denser scene needs the director or the library's limiter before it can clip. A watch item.
- **For step 1c, proposed in the reply**: the numpad as a compass for the quiz's answers (8 ahead, 9 ahead and right, 6 right, 3 behind and right, 2 behind, 1 behind and left, 4 left, 7 ahead and left, 5 plays the sound again), with NumLock on as for the combat keys; both headphone renderings scored in turn.

**Mod words this round**: none spoken. The audition labels "Near, ahead.", "Far, ahead.", "Near, behind.", "Far, behind." and the timing log's "threat" are in files only.

**Tool lessons**:
- An instrument's first run in the field shows the instrument's own faults first: read the data for the instrument before reading it for the subject. 26 of 118 lines were the tracker's doing.
- A measure built to stand in for a sense is held to sound with a known answer before an odd result of it is believed, and then to sound that cannot mislead it (the noise burst, which has no pitch).
- Before a check start, copy the user's logs aside: the mod keeps two sessions, and a check start is one.
- A statement about a product's status is a claim like any other. "No longer sold" stood in the record for a day and came from nowhere.
- A license question is not closed by "none found" until the maker's own repositories have been searched: the answer was one code search away.
- A shell here-document with program text in it broke on its quotes again. Program edits go through a script file.

