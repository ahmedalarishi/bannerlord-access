## Round 108: round 107 confirmed in the field, and step 2 of the sound engine: the path beacon (2026-11-28, 2,029 tests, deployed; the beacon awaits the user in the game and two sound files their ear)

The user's note on round 107, one sentence: the chest-height facing, the horse's turn and the Friendly and Neutral categories are tested and seem to work correctly. Their session was read from the log. With nothing against it, the round then took the plan's next step.

Six commits: one bank and one player for the cue sounds, the navigator's course, the beacon with its place in the game, the view after a horse's turn, the audition scenes, this record.

### 1. Round 107 in the field

The session (on the round-107 build), log-read: zero warnings.

- **The horse's turn.** A ride of 154 meters from the horse to a door, with the path key pressed 29 times. 23 turns ended "Horse on course."; the other six were replaced by a newer press before they ended. None was given up, none ended by the rider's own steering. Arrival: "Reached Dungeon, door.", then "Rouncey, Dismount" from the nearby list and "Dismounted."
- **The categories.** "Friendly: 1 target." was the companion who came along; "Neutral: 23 targets." in the tavern, 52 and 40 in the streets. Nobody was hostile in a town: Hostile leading the list is still not exercised.
- **The chest.** People two meters away read "aim 11 degrees down" where the ground under their feet would have read about forty. Comma: "Facing Prison Guard, 1 meter."
- **What the log shows besides**: walking and riding by the path key takes many presses. Walking by ear takes a key press and a spoken line every few steps: this is what the beacon is for.
- **One gap of 0.23 seconds between two log lines of a single key press**, with no work between them. Its cause is not known; the log's own write to disk is a candidate. A watch item.

### 2. The path beacon: what it is

Step 2 of the plan (its text is in the round 100 section): a sound where the next stretch of the path leads, with tones for on course, off course and behind.

- **Ctrl plus M in a scene switches it**: "Path beacon on." or "Path beacon off." Off by default. The choice is written to `settings.txt` (`PathBeacon`) and holds at the next start. Switching it on is what opens the sound output and loads the sound library; with no target chosen it says "Path beacon on. It sounds once a target is chosen."
- **It sounds from the point the path key would turn to at that moment**: the walking path's next bend, on the last stretch the path's end at the target. So the sound and the spoken directions are one answer.
- **Three sounds, each the cue that is strong where it is used**:
  - on course, the tick: the user's choice for movement, quiet and small, heard most of the time. It is only ever played ahead, where its two weaknesses do not matter (behind it is only quieter, and at the side it is the hardest cue to place).
  - off course, the ping, on the side the path lies on: the cue of the quiz's scored round.
  - behind, the knock: low and dull, and darker still by the coding.
- **The angles.** On course is within 10 degrees of the heading. Behind begins beyond 120 degrees, where the spoken directions begin to say "behind you" (`NavBearingComposer.SideMaxDegrees`, now the one number for both). Each has slack on the way back (15 and 110 degrees), so a sound does not flicker at an edge.
  - The plan said "the same angles the spoken directions use". That holds for behind. For on course it cannot: the words' "straight ahead" is 2 degrees, too narrow to hold while walking, and "slightly" is 30, too wide to walk by. Ten degrees is the beacon's own number: wider than one tap of the arrow key is long (15 degrees, so some number of taps always lands inside), and wider than where a horse's turn ends (5). Raised with the user.
- **The distance is the next bend's**, by the codes every cue has: about once a second at sixty meters, six times a second at two; higher and louder when nearer. On the last stretch a target more than a meter above or below glides up or down; a bend of the path has no height and is said level.
- **Turning is heard at once.** A turn that changes which sound it would be is answered on that frame, not at the next beat; two sounds are never closer together than 0.12 seconds.
- **Silent**: arrived (from "Reached" until the navigator would say it again), no target, a screen with the keys, a conversation, the player down. A paused game does not tick the mission at all (`MissionState` skips the tick while `MBCommon.IsPaused`; the mission's pause menu, pausing dialogs and scene notices set it; the game opens the pause menu itself when its window loses focus; v1.5.7, decompiled).
- **Speech is unchanged.** Every spoken line is there with the beacon on.

### 3. Nothing remembered into a sound, and what a read costs

The plan: "It declares its sound every tick from live reads. Nothing remembered. What a path query costs is measured first; any throttle is put to you."

- **Every sound is placed from a read of the course made on the very tick it plays.** A read is asked for when a sound is due, and when the player's turning (3 degrees since the last look) seems to have changed which sound it would be. For that guess alone the beacon keeps the last point it was told; a sound is never made from it, and a test holds that.
- So the course is read as often as the beacon sounds: one to six times a second, more while turning through an edge. It is not read on every frame. **This is the throttle the plan says to put to the user**: said in the reply, with what it leaves open (a bend passed while walking straight is heard at the next beat, which near a bend is a sixth of a second).
- **A read is the navigator's `TryReadCourse`**: the pose, the chosen target found again, and one path query. The target is looked for in the source that had it last, so a read asks one source and not all seven (a person's status alone is reflection work for everyone within 75 meters).
- **The cost is measured where it happens**: `Services/CostMeter` around every read, and one log line a minute while the beacon runs: "Path beacon course reads in the last minute or less: N, x ms on average, y ms the longest, z ms in all." The first numbers come from the user's next session. They decide whether the course can simply be read on every frame.

### 4. The pieces

- `Audio/CueBank` (new): every cue in all its versions, made once, by one coding. It may be asked from any thread.
  - **Found by the tests' clock**: making one cue's versions takes about 0.15 seconds, so the beacon's three cost about half a second. On the game's thread that is a freeze at the key press. The beacon has them made on a pool thread and is silent until they are there; `IsPrepared` never waits.
- `Audio/CuePlayer` (new): a bank on a device, the one thing that plays cues. The hearing quiz moved onto it; quiz and beacon share one in the game.
- `Audio/PathBeacon` (new, pure): the three sounds, the angles with their slack, the beat, the gap, when it asks, the switch. Its numbers are constants at its top.
- `MissionNavigator.TryReadCourse` with `NavCourse`, and `SelectedId`.
- `NavPlayerState.HeadingX/Y`: where the movement goes. On foot the look; on a horse the horse's own direction (`Agent.MountAgent.GetMovementDirection`, the vector the horse's turn already steers by, field-proven in this round's log).
- `Services/CostMeter` (new, pure).
- `AccessMissionBehavior.TickBeacon`, `ReadBeaconCourse`, and Ctrl plus M in the key polling; `SubModule` makes one beacon for the game and hands it to each mission; `ModSettings.PathBeacon`, written by `SubModule.RememberPathBeacon`, which reads the file afresh first so a setting the setup program wrote meanwhile is not lost.
- The beacon writes into the log what it sounds when that changes, never at every sound: "Path beacon: off course, the path 40 degrees to the right, 60 m."
- Tests first throughout. Each rule was then broken on purpose, once (27 breaks, each caught by its tests).

### 5. Riding: the beacon counts from the horse, and the view after a turn

- **On a horse the beacon counts from where the horse heads**, as the user agreed for the plan (answer 6: right means steer right). Press M and the ping comes around to the front and becomes the tick as the horse turns. This is the first form of what the plan's riding note asked for: a rider hears where the horse is heading against the path.
- **Found in the game's code while working that out** (not from a report): in first person the game carries the view along with a turning horse. `MissionScreen` adds the mount's turn to the camera's bearing each frame while the option "turn camera with horse in first person" applies; its default (2) applies with a melee weapon or empty hands. The view is also held within a limit around the rider's body.
  - So the view the path key puts on the path at the press has left it again by the time the horse faces there, by up to the size of the turn. The directions spoken afterwards count from that view.
  - **Mended**: when a turn ends on course, the view is put along the path once more (`MountSteering.TakeViewDirection`, applied in `AnnounceHorseTurn`). Where the game did not carry the view, this changes nothing.
  - **Not verified in the game**: the log line "After the horse's turn the view was N degrees off the path" will show at the next ride whether the carry is as the code reads.
- Still open: the spoken path directions count from the view while riding. After a turn by M they now agree with the horse. With a ranged weapon in hand the game does not carry the view, and then the words (from the view) and the beacon (from the horse) can differ.

### 6. Two sound files

Two audition scenes, played by the real beacon: `BeaconScript` (in the tests) plays the game's frames to `PathBeacon`, sixty a second, over a scripted walker, writes down what it plays, and lays that into a scene.

- **"13 the path beacon, its three sounds"**: each sound for three seconds with its meaning said first, then all four once more without the words.
- **"14 a walk with the path beacon"**: twenty meters straight on to a bend, the path going off to the right, a turn onto it with the arrow key's rate, and on to the target, with no words while it lasts.
- Measured on what the beacon played: ticks to the bend, the gaps shrinking to less than half; a ping on the right within a beat of the bend; the tick again within the turn's watch step and the gap of the moment the walker is on course; no knock; nothing after the target is reached. Through the library in both headphone renderings: right and left where the words say, each sound at its own pitch, as many sounds as were played.
- **A check of mine that was wrong**: "on course is the brightest, behind the dullest". Measured, the tick and the ping have the same share of their energy above 1,300 Hz (0.72 and 0.69). The three differ in pitch, each more than eight semitones from the next, and the check now measures that.

### 7. Verified, and not

- **Verified on this machine**: 2,029 tests; the fail-on-purpose runs; the round-108 build deployed and checked with `tools\smoke-start.ps1 -Quiz` (the main menu reached, the quiz opened, played and closed through the shared cue player, zero warnings, the game closed through its window); each of the round's five commits built and tested by itself in a checkout of its own (1,956, 1,971, 2,019, 2,021 and 2,029 tests).
- **Not verified, the user's in the game**: everything about the beacon in a scene. The key, the sound output opening at the press, the three sounds while walking, the horse, the silence rules, the setting written and read back, the cost line.

**Mod words this round (raised)**: "Path beacon on.", "Path beacon on. It sounds once a target is chosen.", "Path beacon off."; in the audition files "On course.", "Off course. The path is on your right." and the like.

**Numbers the user's ear may change** (all constants at the top of `PathBeacon`): on course within 10 degrees (15 on the way out); behind beyond 120 (110 on the way back); which cue plays for which of the three; the gap of 0.12 seconds; and the cue coding's own numbers, as before.

**Tool lessons**:
- A helper that runs an action once to warm it and then measures a second run cannot show that something was made the first time: use a plain question to the object ("is it made").
- A guessed threshold is a claim. The brightness check failed because the claim was false, and the numbers said what the true difference is.
- Time the tests: seventeen seconds for forty tests said that making a cue is slow, before the game could say it as a freeze.
- While a background run edits and builds the source, nothing else may touch the source or the tests. Documents can be written meanwhile.
- The commit comparison earned its place again: it found the same few setup lines in five of the beacon's switch tests. One helper replaced them, and the round's last four commits were made again before any push.

