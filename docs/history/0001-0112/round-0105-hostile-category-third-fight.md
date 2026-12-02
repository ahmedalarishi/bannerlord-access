## Round 105: a Hostile category, the license's name, the third fight's verdict, two sound files from the user's asks, and what could let the assistant judge sound (2026-11-28, 1,739 tests, deployed; the Hostile category awaits a fight, the two files the user's ear, one download their permission)

The user's notes on round 104: six numbered items, and their answers on the four sound files. Before the round they fought in the arena a third time.

Five commits: the license, the Hostile category, the third fight, the two auditions, this record.

### 1. The third fight: the attacker's target sorts the blows (the user's item 1)

An arena practice on the round-104 build: 66 attack lines, no warning. Details and figures are in `docs/COMBAT-TIMING.md`.

- **37 of the 39 blows measured came from an attacker whose target was the player** when the wind-up began. The other two were aimed at someone else and caught the player in their arc.
- The game names a target for every fighter who winds up: "nobody" did not occur.
- **As a gate for the warning sounds**, "the attacker's target is the player at the wind-up" lets through 56 attacks (37 that landed, 8 that fell short, 11 given up) and holds back 9. Seven of the given-up wind-ups lasted one or two frames; a wait of about 30 milliseconds before the sound removes them.
- The threat measure beside it: zero at the wind-up for 10 of the 39 blows measured. It stays the block assistance's question, as round 104 found.
- The times agree with the first two fights: about one second from the wind-up to the blow. 124 blows in all three.
- These are the numbers of a fight without any warning sound.
- **In the same log, the reason for item 3**: the user pressed the brackets in the middle of the fight and heard "Characters: 220 targets.", the arena's spectators with the fighters among them.

### 2. The license names its author (the user's item 2)

- They asked for their name to be added to the license. The copyright line now reads the owner's name, then "and Bannerlord Access contributors". Read as "add": the contributors stay. Raised in the reply in case they meant their name alone.
- **The privacy scan found the name**, as it must. It is accepted for `LICENSE` alone, under a new heading of the allow list for the owner's own decisions.
- `ProjectLicenseTests` holds the line to its shape (a person's name, then the contributors) and does not spell the name: one file holds it.
- A release copies the license into `Licenses\LICENSE.txt`, so a scan of built files will find the name there too. It is on the pre-release list.

### 3. A Hostile category in the bracket list (the user's item 3)

Their ask: a category named Hostile for enemy targets, as a staging ground for the sound system; and first to find out how the game tells friend from enemy, or whether it has other kinds of sorting.

**How the game sorts people** (v1.5.7, decompiled):

- **The engine's test.** Every agent has a team. Teams have a relation, which a mission sets and changes as it goes (`Team.SetIsEnemyOf`). `Agent.IsEnemyOf(other)` reads it (a native call), and so does `Agent.IsFriendOf`.
- **Names relative to the player**, on top of it: `Team.IsPlayerTeam`, `IsPlayerAlly` (the same side as the player's team), `IsPlayerEnemy`, and `TeamSide` with the three values the HUD uses (`TeamSideEnum`: the player's team, an allied team, an enemy team). `Mission.PlayerTeam`, `PlayerAllyTeam`, `PlayerEnemyTeam`.
- **Why the side names are not enough.** An arena practice puts all six opposing teams on one side and makes each the enemy of every other, and the enemy of the player only while the player practices (`ArenaPracticeFightMissionController`). A street fight moves people onto the enemy team and back afterwards (`MissionFightHandler`). The relation is the truth; the side is a label.
- **What a sighted player gets from it**:
  - a banner over the heads of their own and allied troops, none over enemies (`MissionAgentLabelView`);
  - formation markers and the compass, which mark each formation by its team (`MissionFormationMarkerTargetVM.TeamTypes`: the player's team, an allied team, an enemy team, neutral; `CompassTargetVM.IsEnemy`);
  - the name of whoever is in the crosshair: in a battle or a duel anyone's, elsewhere an enemy's name alone, without "Talk" (`MissionFocusableObjectInformationProvider.GetHumanAgentTexts`).
- **Found on the way: the game has its own lock-on.** The option "Lock Target" (off by default; its text: "Enable being able to lock onto enemies while using a melee weapon."), on the key "Lock target", the middle mouse button. It takes the enemy nearest the camera's aim within 20 meters and a narrow cone (an enemy's horse counts as its rider), and keeps the view on them until 25 meters, the key again, or a ranged weapon in hand. Battle and stealth modes only (`MissionMainAgentController.FindTargetedLockableAgent`, `LockedAgent`). It uses `Agent.IsEnemyOf`.

**What was built**, tests first:

- `NavTargetCategories.Hostile`. `CharacterNavTargetSource` puts each person under Hostile or under Characters by `Agent.IsEnemyOf(player)`, asked afresh on every call. Nobody is in both.
- Someone hostile carries what shows at a glance and matters in a fight: "mounted", "fleeing" (`Agent.HasMount`, `Agent.IsRunningAway`; `AgentActivityWords.DescribeHostile`). No activity words and no talk verdict.
- **Hostile leads the categories** (`MissionNavigator.CategoryRank`): with anyone hostile near, the first bracket press of a fight lands on the nearest enemy. The rank test was seen failing without the rank.
- The same 75 meters as Characters. "Reached" and the Comma key are unchanged for a hostile target.

**Left as they were, and raised with the user**:

- Comma turns to a hostile target's feet, as for every person. Turning to the chest would make it an aiming key for a moving enemy.
- The game's own Lock Target could be given the selected hostile target by a key of the mod. It is the game's own assist for sighted players, and it makes a fight easier.
- Allies as a category of their own (the game's "allied team"); the weapon in an enemy's hand as a status.

### 4. The quiz and the numpad, explained (the user's item 4)

Their question: is the numpad compass a script for the sound tests, and how does it work. Explained in the reply; nothing built.

- It is the hearing quiz of the plan's step 1c: a screen inside the mod, opened by a key, not a script and not sound files.
- The mod plays a sound from one of eight directions and says nothing. The answer is the numpad key that lies in that direction on the pad: 8 ahead, 9 ahead and right, 6 right, 3 behind and right, 2 behind, 1 behind and left, 4 left, 7 ahead and left. 5 plays the sound again.
- The mod writes the truth and the answer into its log. From the log comes a table of which directions get mixed up, with which rendering.
- NumLock on, as for the combat keys.

### 5. What could let the assistant judge sound (the user's item 5)

Their point: the data is 3D, not one channel, so something is needed that hears or reads it; look for more candidates and say what each one's limits are. Searched and read; nothing installed.

- **The one-channel limit belongs to one kind of candidate only**: an AI model that takes sound. Google's documentation says several channels are combined into one before its model hears them, and the sound is reduced in quality. OpenAI's documentation does not say how its audio models treat two channels.
- **The engine's 3D reaches headphones as two signals**, one for each ear. That is all a listener gets, and it is what the models of human hearing take. The engine can also render the format in which every direction is kept apart (four channels), which the tests already read exactly: that is how all three axes are pinned.
- **Models of human hearing** (the Auditory Modeling Toolbox, version 1.6.0, GPL version 3, for Octave or MATLAB):
  - `barumerli2023`: the whole sphere. It takes the sounds at the two ears and estimates where a listener with given ears would place them. Verified by its makers against the published results.
  - `baumgartner2014`: up, down, ahead, behind. It takes the ear filters, not arbitrary sounds. Verified.
  - `may2011`, `dietz2011`: left and right from a two-channel signal.
  - Their limits: they model a listener with particular measured ears, not the user's. They know natural cues: the mod's own codes (darker is behind, a glide is height) are conventions a listener learns, which no such model knows. They need Octave (about 460 MB to 540 MB) and the toolbox, which downloads further parts itself when it is set up; whether a model's ear data is fetched as it runs was not stated on the pages read.
- **Language models trained on spatial sound** (research code): BAT (two ear signals, a 7-billion-parameter language model, trained on everyday sounds in simulated rooms, direction errors around 18 degrees), OWL (two ear signals, direction by the hour of a clock), SPUR and "The World is Not Mono" (the four-channel format). They need a strong graphics card, were not made for short synthetic cues, and are coarser than the differences being tuned here.
- **A network trained to localize like people** (Francl and McDermott): its code comes with a Linux container image for an old TensorFlow, and it states no license. Not practical here.
- **Binaspect** (Python, Apache 2.0): time and level differences between the ears over time and frequency, as numbers and pictures. An analysis tool like the mod's own ear-difference measure, not a model of perception.
- **Still to be fetched for these**: Octave, and the numeric libraries for Python.
- **Recommended, awaiting the user's permission for the downloads**: Octave unpacked into a tools folder outside the repository (nothing installed into Windows) and the toolbox's full package; then the mod's renderings fed to the whole-sphere model. It answers "where would a listener who has not learned the codes place this sound", front and back mix-ups included. The quiz answers the other half: whether the user can read the codes.
- **Needs no download and was not built**: pictures of a sound's frequencies over time, one for each ear, for the assistant to look at.

### 6. ZDSR is a pre-release item (the user's item 6)

Their word: catalogued for later, before a release. It is on the pre-release list.

### 7. The user's ear on the four files of round 104

- **Pitch for the distance**: it helps a lot, also to know that something is coming closer. To judge the amount they need the meters said with each ping (their idea, built: section 8). **Their future wish**: a slider for the pitch change in the mod's own options screen. Catalogued.
- **Far or behind**: the two can be told apart, though not easily; things will mostly be at an angle, so the game will show more.
- **Softer sounds**: "much better". And: try the sound check's tick too (built: section 8).
- **Two ways**: a difference they notice and do not find decisive. No choice between the renderings follows from it; the quiz will score them.

### 8. Two sound files from those answers

- **"11 closer, with the meters spoken"**: a voice says the meters, then the ping plays from there for two seconds as the game would play it. Sixty, forty, twenty, fifteen, ten, six, four, two: the eight numbers are chosen so that each has a step of pitch to itself (with eight steps, sixty and fifty would share one). At the end the same eight once more, one ping each, without the voice.
- **"12 ping or tick"**: the ping, then the sound check's tick as a cue, in the same places: around the listener, then an approach, then both taking turns.
  - The audition's tick is the sound check's tick, sample for sample, before the codes are laid on it.
  - **A single tone has no brightness to lose.** Behind, the tick is 9.3 dB quieter and nothing else, where the ping is 4.3 dB quieter and duller. With the tick, "behind" would rest on loudness alone, which the plan rules out ("volume alone never means anything").
  - **A single tone shows the head's bright spot more.** Through the library's ear data the tick's level difference between the ears falls from 9.4 dB at the diagonal to 5.8 dB at the side (the ping: 10.9 to 7.8).
  - It is the softer sound: 1.42 acum against the ping's 1.86.
  - The far tick (1,335 Hz) lies a tone above the near ping (1,200 Hz).
  - It stays an audition's candidate (`Auditions.TickSpec`) and is not one of the mod's cue sounds.
- Tests first, and seen failing with each scene broken on purpose.
- `dist\sound-auditions\listen next` holds the two files and their questions; the four answered files are gone from it.

### Other things in this round

- **The game's copy**: the round-105 build is deployed and passed a check start (the main menu reached, zero warnings, the game closed through its window). The user's logs were copied aside first.
- **The privacy scan** has nine accepted findings: the seven of before and the two on the license's line.

**Mod words this round**: "Hostile" (the user's name for the category), "mounted", "fleeing". In files: the audition labels (the spoken numbers, "The ping, around you." and the like).

**Tool lessons**:
- The user's own log often holds the reason for an ask: "Characters: 220 targets." said what was wrong before the request was read twice.
- A name the privacy scan looks for belongs in one file. A test can hold a line to its shape without repeating the name.
- A shell here-document turned the two characters of a carriage-return escape into the character itself, inside a line of a test that still passed. Program text with a backslash goes through a script file, every time; and after such a slip, look at the bytes.
- A spoken label that does not fit its quiet slot is a refused file. Write several short labels.
- A sound that seems the obvious softer choice can fail a code: measure what it can still say (the tick behind) before offering it.

