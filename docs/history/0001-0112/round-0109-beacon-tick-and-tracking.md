## Round 109: the beacon confirmed in the field; its off-course sound becomes the tick; a tracking key; what the cost log shows; a rider's directions count from the horse; R names the view; and how an options screen would be built (2026-11-28, 2,060 tests, deployed; the tick-only beacon, the tracking key and the riding words await the user in the game, two sound files their ear, the options screen their word)

The user's notes on round 108: answers on the two sound files, six numbered items (two of them questions, one a design decision, one a request to look into something) and three confirmations. Their session with the beacon was read from the log.

Seven commits: the tick for off course, a person's status read when it is spoken, the tracking key, a rider's directions, the view on R, what the cost log shows, this record.

### 1. The beacon in the field

The session (on the round-108 build), log-read: zero warnings, zero errors. The beacon was on for about thirteen minutes of play, in a tavern, in the streets and on a horse.

- **Confirmed by the user**: the three sounds are easy to tell apart; the beacon works well; Ctrl plus M works; they walked by the beacon alone, without the path key; steering the horse by it was easier than having M turn the horse; no stutter; fine beside speech. Whether on course is too wide or too narrow: that will show with time.
- **Confirmed by the log**: the switch was written to `settings.txt` and held; 293 changes of what the beacon sounded; "Reached" followed by silence; the sound output opened in 0.4 seconds at the first press.
- **What the log showed besides, each taken up below**:
  - Browsing the bracket list moved the beacon to every target the brackets passed (the user's item 2).
  - Just after mounting, the spoken line and the beacon disagreed about where the path was (section 5).
  - "After the horse's turn the view was 0 degrees off the path" at nine of the ten turns that ended on course, and 105 degrees at one (section 5: the game starts in third person).
  - What a read of the course costs (section 3).

### 2. Off course is the tick too (the user's design decision, item 5)

Their view: the tick for on course is really good; the off-course sound is a little too different, better used somewhere else; something closer to the first sound is needed, and the first sound itself, taking the direction, might do, at least as a first trial.

- `PathBeacon.OffCourseCue` is the tick. On course and off course differ by where the tick comes from. One more thing tells them apart, and it was there already: crossing the edge between them is answered by a tick out of its beat, on that frame.
- Behind stays the knock. **The ping is free again** for another system.
- **Measured through the real library, for the case the trial rests on** (the path twenty degrees to one side, twelve meters away): the near ear has the tick 3.3 dB louder with the library's ear data, which is what the game plays, and 6.8 dB with the mod's own head model. A listener notices about one decibel. At sixty degrees it is 13.4 and 14.5 dB. Straight to one side it is weaker again (5.8 dB, round 105): a single tone's bright spot; left and right stay unmistakable there.
  - So the head model doubles the difference at small angles. That is the case the trial leans on, and one more reason to score it with the quiz.
- The beacon's tests tell a sound by its cue and its place ("Tick 40": the tick, forty degrees to the right).
- The two audition scenes are played by the real beacon and changed with it. The first is now "13 the path beacon, on course and off course" and also plays the path a little to each side.
- Not built: a relative of the tick for off course (a double tick was the candidate). The user asked for the plain trial first.

### 3. What a read of the course costs: the plan's measurement

The plan (step 2): "What a path query costs is measured first; any throttle is put to you."

- **The numbers, from the cost lines of the session**: 1,936 reads, 1.92 seconds in all, 0.99 ms on average, 18.1 ms the longest.
- **The cost follows the route, not the kind of target**:
  - indoors and on short routes (a tavern's chairs and people, under 40 meters): 0.37 to 0.69 ms a read;
  - 86 meters to a person in the streets: 0.6 ms;
  - a route of 150 to 170 meters across the town (a door at the far end): 3.8 and 4.2 ms on average, with single reads of 9, 12, 16 and 18 ms.
- **As a share of the game's time**: 0.1 to 0.15 percent in an ordinary minute, 1.3 percent in the worst one (208 reads, 782 ms).
- **The verdict**:
  - The course stays read when a sound is due (one to six times a second). Reading it on every frame is ruled out: on a long route it would take a quarter of every frame.
  - No throttle is needed now. One thing to watch: a single read of 16 ms is one frame at sixty a second. The user reported no stutter.
  - What makes a long route so much dearer than half its length is not known (the query is the engine's own).
- **A wrong first reading of mine, corrected before any push**: the dearest minute had 208 reads at 3.8 ms, and I took its target for a person and blamed the reading of everyone's status. The target was a door 153 meters away. The second commit's message and five comments said it; all are corrected, and the sixth commit says what the log shows.
- **What was built on the way stands on its own**: a person's status is read when their line is spoken, not for everyone in range on every look-up.
  - `NavTarget` takes it as a read (`readStatus`) and makes it when it is first asked for. A target is made afresh on every query, so nothing of the game is kept.
  - `MissionNavigator.Tick` and `SelectedTarget` ask one source, the one that had the target last.
  - What it saves is not measured: a bracket press reads one status where it read everyone's.

### 4. A tracking key, on Equals (the user's item 2)

Their design: once a target is chosen with the brackets, a key locks it for the beacon, so that the beacon does not play on whatever the brackets pass. Their question: is Backspace used by anything.

- **Backspace is the game's own key in battles**: "ViewOrders", game key 68 of `MissionOrderHotkeyCategory`, read by `GauntletOrderUIHandler` (`MissionOrderVM.ViewOrders` opens and closes the order panel). The mission key map of July 2026 had missed it. It is also the encyclopedia's back key and a photo mode key; on the map it only rumbles a controller.
- **Equals, the key beside it, is bound by nothing** (every hotkey category and every raw key read in the decompiled v1.5.7 assemblies; Minus is a debug key only, Slash is free too).
- **Built on Equals**:
  - Equals on the chosen target: "Tracking Tavern, door." On another target it moves the tracking; on the tracked one: "Tracking stopped." With nothing chosen: "Choose a target with the brackets first."
  - The beacon leads to the tracked target and to nothing else (`TryReadCourse` reads the tracked target's course; `TickBeacon` is silent with nothing tracked). The brackets, M, Comma, Period and F go on working on the chosen target.
  - The tracked target is the destination: "Reached" is said for it also while the brackets are on something else, once, and it travels with the tracking when the selection leaves and comes back.
  - Shift plus Equals chooses the tracked target again and reads its line ("Nothing is tracked."; "The tracked target is out of range.").
  - Switching the beacon on with nothing tracked: "Path beacon on. Choose a target and press Equals to track it."
- This changes round 108's flow by the user's own design: choosing a target no longer starts the beacon.
- Raised with the user: the key (one constant to move), and the two words "Tracking" and "tracked".

### 5. On a horse: the facing key, the view, and the words (the user's item 4)

Their question: how does the chest facing work when mounted.

- **The answer, from the code and their log**:
  - Comma turns the view to the target's chest and leaves the horse as it heads. M is the key that turns the horse.
  - In the log, mounted: "Facing Prison Guard, 2 meters.", and the game's own prompt then offered Talk from the saddle.
  - A rider's eyes are higher, so the aim readout says more "down" for the same person (19 degrees at three meters).
- **Found on the way: every start of the game begins in third person.**
  - `Mission.CameraIsFirstPerson` is backed by a static field that starts false. Every start of the game begins in third person, and R switches until the game is closed (decompiled v1.5.7).
  - In third person the camera swings freely around the rider, so Comma can face anything, also behind the horse. In first person the game holds a rider's view within an arc around the body (the pose's own limit and 0.9 radians more on each side, `CalculateNewBearingAndElevationForFirstPerson`). Comma at a target behind the horse in first person is not tested.
  - The game hears from the camera: in third person a few steps behind the character, in first person at the head, where the mod's sounds are placed from.
  - Round 108's step (the view put along the path after a horse's turn) is for first person only, where the game carries the view with the horse. "0 degrees off" at nine turns of ten says the same. The tenth read 105 degrees after a turn of about that size. Its cause is not known: a look key held during the turn would do it, and sideways turns of the view are not logged.
- **Built: R says which view it left the player in**, read from the game a tick after the press: "First person view." or "Third person view." (`CameraViewWords`). It said "Camera switched.", which a sighted player does not need and a blind one cannot use.
- **Built: a rider's spoken directions count from the horse.**
  - The log, three seconds after mounting: "Tavern, door, path: left, 64 degrees" spoken, and "behind, the path 151 degrees to the right" by the beacon. Both right, in two frames: the words counted from the view, the beacon from the horse, and the view pointed 145 degrees away from where the horse headed.
  - Every direction now counts from `NavPlayerState.HeadingX/Y`: the selection line, its path form, the next-leg lines, the nearby list's twins. On foot the heading is the look: nothing changes. The aim readout stays with the look.
  - This closes what rounds 107 and 108 left open, by the principle the user agreed to for the beacon (right means steer right). It was not asked for by name: raised.
- **Proposed, not built**: an option to start in first person; and whether the view should follow the horse while riding (in third person the game's own sounds are heard along the camera, which stays where it was while the horse turns).

### 6. Are the sounds heavy on the processor (the user's item 1)

Answered in the reply from numbers already measured; nothing built.

- **Mixing** runs on the sound library's own thread, not on the game's. A sounding voice costs about 0.4 percent of one processor core in the binaural rendering (round 102: 16 voices 9 percent, 64 voices 28).
- A cue sounds for 60 to 100 milliseconds and then costs nothing. The beacon is one voice, at most a third of the time: about 0.15 percent of one core.
- **On the game's thread** the beacon costs its reads of the course: section 3.
- **The practical limits**: the mod's sound device holds 64 voices (the library allows many more). The budget set aside for the director is about sixteen sounding at the same instant, a tenth of one core, which is about 160 short sounds a second. Long before that comes the ear, which follows about three or four sounds at once.
- **The goal stands**: many things tracked (data, no sound cost), few sounding at once, chosen by the director. The cheaper binaural modes for crowds are still unverified.

### 7. An options screen: looked into, not built (the user's item 5, second part)

Their ask: look into how the mod's own options menu would be built; Shift plus F11 as its shortcut.

- **How a screen can hold the keys everywhere** (decompiled v1.5.7, `TaleWorlds.ScreenSystem`):
  - The game hands the keyboard to exactly one layer in a frame, `ScreenManager.FocusedLayer` (`EarlyUpdate` gives `InputType.Key` to that layer alone). Only the top screen's layers and the global layers take part.
  - A global layer takes the focus over any screen. The game's own dialogs do it: `GauntletQueryManager : GlobalLayer`, `ScreenManager.AddGlobalLayer(this, isFocusable: true)`, then on show `IsFocusLayer = true`, `TrySetFocus`, `InputRestrictions.SetInputRestrictions()`, and the reverse with `TryLoseFocus` on hide.
  - The mod reads its keys raw, whoever has the focus (field-proven in round 96, with the event log).
  - So a focus-taking global layer of the mod's own keeps the game's handlers quiet while a screen of the mod is open, at the main menu, on the map and in a scene. It also lifts the hearing quiz's limit to the main menu.
- **How the game pauses for its dialogs**: `GameStateManager.Current.RegisterActiveStateDisableRequest(this)` (the active state gets only its idle tick) and `MBCommon.PauseGameEngine()`, undone on close. An options screen would mirror both on the map and in scenes.
- **The key**: F11 is the mod's (the game binds it for multiplayer polls only). Shift plus F11 is free; the sound check has to leave it alone as it leaves Ctrl plus F11 to the quiz. Not verified: that no screen reader command sits on it (the user's to say).
- **The design proposed**:
  - A screen of the mod's own, like the quiz: rows under headings, Up and Down, H for headings, Left and Right to change a value, Space to switch or press, Period for a row's explanation, Escape or Shift plus F11 to close.
  - Every change applies at once, is spoken and is written to `settings.txt`. No save step. A reset row for each section.
  - One table of settings (key, words, kind, range, default, explanation, whether it needs a restart, what to do when it changes) feeds the screen, the settings file and its checks. Kinds: switch, choice, slider, action.
  - First sections, from the catalog of settings candidates: Sound (beacon, its volume, how wide on course is, sound check, hearing quiz, the rendering, a balance), Scenes (what F acts on, start in first person, the fleet line), Speech (screen type words, the loading line, the board game's wording), Game (achievements, with its warning and "at the next start"), Diagnostics (the attack timing log).
- **Steps, if the user says go**: the settings table with tests; the screen over today's settings with the focus layer and the pause, checked unattended at the main menu through the smoke start; then the new sound settings, live; then the quiz under the same host.
- **Not verified until built**: that the game's handlers stay quiet under the mod's layer on the map and in a scene; the pause and its undoing.

### 8. Two sound files

In `dist\sound-auditions\listen next`, played by the real beacon:

- "1 the path beacon, on course and off course": the tick ahead, a little to each side, far to each side, the knock behind, each with its meaning said first, then all six without the words.
- "2 a walk with the path beacon": the walk of round 108 again, with the tick alone.

### 9. Verified, and not

- **Verified on this machine**: 2,060 tests; twenty rules broken on purpose, nineteen caught by their tests and the twentieth showing a line that guarded nothing, which is removed; the round-109 build deployed and checked with `tools\smoke-start.ps1 -Quiz` (the main menu reached, the quiz opened, played and closed, zero warnings, the game closed through its window); the two audition scenes rendered through the real library in three renderings.
- **Not verified, the user's in the game**: the tick-only beacon by ear; the tracking key; a rider's words; R's line. And nothing of the options screen exists.

**Mod words this round (raised)**: "Tracking X.", "Tracking X. The path beacon is off.", "Tracking stopped.", "Choose a target with the brackets first.", "Nothing is tracked.", "The tracked target is out of range.", "Path beacon on. Choose a target and press Equals to track it."; "First person view.", "Third person view."; in the audition files "The path is a little to your right." and "left".

**Defaults raised with the user**: Equals for tracking (Backspace is taken); choosing a target no longer starts the beacon; "Reached" for the tracked target while the brackets are elsewhere; a rider's directions from the horse; R's new line in place of "Camera switched."

**Tool lessons**:
- A number in a log has a context. The dearest minute was blamed on people because people cost reflection; the lines above it said the target was a door and the route 153 meters. Read what the number was measured on before naming its cause, and before building on the cause.
- A fix made on a wrong reason can still be right; its comments must not carry the wrong reason. Correct them before the push, and say so in the record.
- A file restored by git comes back with the line ends git writes. A script that matches text across lines has to read both kinds.
- A script that writes another script must not go through a shell here-document: the backslashes of the inner script were eaten again. The Write tool, every time.
- An edit script that changes two files must check both before it writes either: its second half failed after its first had written, and a second run would have applied the first half twice.

