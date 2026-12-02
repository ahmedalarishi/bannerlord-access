## Round 111: the options screen on Ctrl plus F11, the arrow keys' turn and the sound rendering as options, the battle order panel in words, and step 3 of the sound engine: a sweep of what is around you, and the director (2026-12-01, 2,338 tests, deployed; all of it awaits the user in the game, and four sound files their ear)

The user's notes on round 110: nine items. Three were confirmations, two were questions, three asked for something to be built, and the last was the go for the next step of the sound plan. Their session on the round-110 build was read from the log.

The round was stopped once after its first four pieces, and an interim record stood here until it was finished in a later session.

Ten commits: the keys, the arrow turn, the sound rendering, the order panel, the interim record at the stop; then the listener's space, the director, the sweep, the sweep's auditions, this record.

### 1. Round 110 in the field

The session (on the round-110 build), log-read: zero warnings, zero errors.

- **Confirmed by the user**: the options screen at the main menu, on the campaign map and in scenes; the first-person option (they entered a scene and R answered "Third person view.", so the scene had begun in first person); the beacon's sounds changing while the game runs.
- **Confirmed by the log**: six openings of the options screen; "the game is paused" on the map and in scenes; the keyboard back with the game's layer every time; "First person view." spoken as the scene began; the sound output opened in 0.8 seconds.
- **Found in the log, no fault**: the game's pause menu came up a moment after three closings of the options screen in a scene. The game window had lost focus, which opens the game's pause menu by the game's own rule. No key had leaked.

### 2. The two questions (the user's items 1 and 5)

- **How long the tests take.** The whole suite takes about forty seconds. "The ten minutes" were the break-on-purpose run: every rule broken on purpose is a rebuild plus its tests. Checking each commit by itself is about seven minutes more.
- **What F11 does alone.** It is the sound check of round 100. The first press opens the sound output and says how it renders. Each further press plays a tick on the left and one on the right, then says "Left, then right."

### 3. The keys (item 2.1)

- The options screen is on **Ctrl plus F11**, the user's word. The hearing quiz had that key, so the two changed places: the quiz is on **Shift plus F11**. F11 alone stays the sound check; F11 with both held is nobody's.
- One mention of the old key had survived in the manual, wrapped over two lines where the replacement did not see it. Corrected with this record.

### 4. How far and how fast the arrow keys turn (item 8)

- `Services/ArrowTurn` (pure) holds the step of one press and the rate while held. With Shift both are a third, as before.
- Two rows under Scenes: "Arrow turn, one press" (5, 10, 15, 20, 30 or 45 degrees; 15 at first) and "Arrow turn, held" (30 to 180 degrees a second; 60 at first). The defaults are what the keys always did.
- A change holds from the next press. The mission behavior reads the values at every press.
- The row's explanation names the one thing a bigger step costs: the path beacon's on course zone is twenty degrees wide, and a step of thirty can jump over it.

### 5. The sound rendering as an option (item 7)

- `Audio/SoundRendering` names the three renderings round 102 built and measured: the sound library's own ear data (what the game has played since round 100), the mod's own head model, and plain stereo for speakers.
- The row "Sound rendering" under Sound. The sound device is made with the chosen one, and a device renders one way for as long as it is open, so a change takes hold at the next start of the game; the row says so. Switching while the game runs is not built.
- F11 says which one is on: "binaural", "binaural with the mod's own head model" or "stereo".
- A device for listening refuses the tests' own layout (the one that keeps every direction apart).
- **Why it matters now**: with the path twenty degrees to one side, the near ear has the tick 3.3 dB louder through the library's ear data and 6.8 dB through the head model (round 109). That is the hard pair of directions. The head model can now be tried in play.

### 6. The battle order panel (item 6: Backspace reads the formation cards, and the whole panel becomes accessible)

**What the game does, decompiled and read from its prefabs (v1.5.7)**:

- Backspace is game key 68, "ViewOrders" (`MissionOrderVM.ViewOrders`): it opens the panel at its top level and closes it again.
- The panel also opens on a digit (a formation is selected) and on an order key, and it closes after every order given by key, and on Escape.
- An order (`OrderItemVM`) has its name, its state for the selected formations (`OrderState`: disabled, default, partly active, active) and its own key (`ShortcutKey.KeyID`). The Return order has the back key, F9, wherever it stands in its group.
- The groups come from `DefaultVisualOrderProvider`: Movement (Move, Follow Me, Charge, Fall Back, Stop, Retreat, Return), Form, Toggle (among them the troop transfer), then groups of one order. A toggle order is named by its current state ("Firing at will", "Holding Fire").
- For every executed order the game writes "{formations}: {order}" into its message log.
- A formation's card (`Native/GUI/Prefabs/Order/OrderTroopItem.xml`) shows the digit that selects it, its troops by kind with a count for each kind, its morale, its ammunition where it shoots, a captain's mark, its current order as an icon, and a highlight when it is selected.
- The panel's view model refreshes morale and ammunition only while the panel is shown, every two seconds.
- The troop transfer is a popup inside the panel (`TroopController`): an amount, the formations to send to, Accept and Cancel. While it is up, the order layer has the keyboard and the game's own Confirm and Exit keys act on it.

**What was built**:

- `Services/OrderPanelWords` (pure): a card in words ("1: Infantry 24, morale 62, ammunition 80 percent, captain Gudra"), all cards with who is selected ("All selected.", "Selected: 1 and 3.", "None selected."), the groups with their keys, an opened group with its orders' keys and marks ("Charge, active", "partly active", "not available"), the opened panel, the overview on demand, an executed order's line.
- `Services/OrderPanelWatch` (pure): when "Orders open" and "Orders closed." are owed. Opened is said only when the panel's own key opened it; closed only when no order closed it. The game gets three frames to answer the key.
- `Hooks/OrderPanelNarrator` (game-facing): reads the cards live from the formations, with the calls the game's own cards use, because the view model's numbers are stale while the panel is closed. It mirrors the game's own line for an executed order; said first and letter for letter the same, the game's message-log line is then dropped as a repeat.
- **Spoken**:
  - Backspace: "Orders open", the cards, the groups with their keys. Closed without an order: "Orders closed."
  - An opened group: its orders with their real keys and marks. Return is read on F9 (it had been read as "F7").
  - The back key inside a group: "Back." and the groups again. It was silent.
  - An executed order: the game's own line, which names the formations ("Infantry, Archers: Charge"). It replaces "Ordered: Charge."
  - Ctrl plus O: the cards and the groups at any time, without opening the panel.
- **The troop transfer is a spoken screen**, "Transfer troops": the amount on Left and Right (ten with Shift, all or one with Ctrl), each formation to send to on Space (the one the troops come from reads disabled, with the reason), the popup's own two buttons. Enter and Escape stay the game's. It is an overlay session of the order panel on `TroopController.IsTransferActive`; the descriptor rules now accept routed child changes when a session consumes them.
- `NarrationCoordinator.TryGetOverlayViewModel` hands the live order panel to the narrator without side effects.

**Not verified**: anything of it in a battle. The words, the watch and the transfer rows are tested over fakes, and the member names are checked against the game's assemblies.

### 7. Step 3 of the sound engine: what is around you, and the director (item 9)

The plan's text for this step (round 100): a second system, the things of a chosen kind as a sweep or as pulses; the director, arriving when two systems compete, with its rules written down; tests on recorded scenes.

This round builds the step's first form: **the sweep on a key, and the director**. Pulses (things that sound by themselves) and the recorded battles are the step's next pieces.

**The sweep, as a player meets it**

- **Slash** in a scene. It plays the things of the list the brackets step through: the category chosen with Shift plus a bracket, or the first one.
- One sound for each thing, one at a time, each from where the thing is. Five a second.
- First what is ahead of the player and beside them, from left to right. Then, after a pause, what is behind them, from left to right again.
- Then one spoken line, in the words of the category line: "Neutral: 7 targets, 3 of them behind you." "Hostile: 2 targets, both behind you." "Neutral: the nearest 12 of 23 targets, 4 of them behind you."
- The path beacon rests while it plays.

**The decisions behind it**

- **One at a time**: two like sounds at once merge into one in the middle. The players of the two mods studied in round 99 found that by ear.
- **Two passes with a pause**: the order is a second sign of where a thing is. Behind is an easy direction by itself (round 107), but far and behind are not easily told apart (round 105), and in a sweep the distances differ from thing to thing. So behind is said three ways: the duller sound, the pause, and the count in the line.
- **Left to right is how far to the side a thing is**, which is what the ears get. Within a pass each sound comes from the same place as the one before or from further right.
- **Behind begins at 120 degrees**, where the spoken directions begin to say "behind you" and where the beacon changes to its knock. One number for all three.
- **The nearest twelve**, and the line says when there were more.
- **The times**: 0.2 seconds from one sound to the next (the two mods' players settled between a tenth and a fifth), 0.6 before the first sound behind, 0.35 from the last sound to the line. Twelve things take 2.6 seconds.
- **The line comes after the sounds**, at Normal priority: speech over the sounds would cover them.
- **The key answers at once**: the first sound plays on the frame of the press.
- **Its sound is the ping**, which the beacon left free in round 109. The option "Sweep sound" changes it.
- **Nothing is loaded before the first sweep.** That press opens the sound output and has the sound made off the game's thread. The sweep begins when both are there, with a look at the scene as it is then. After four seconds without them, or when the output cannot open, the line is said without the sounds.

**Nothing of the game is kept but the order**

- The order is planned once, as the sweep begins (`SweepPlan`): identities only.
- Where a thing is, is read again at the moment its sound plays, with the listener as they stand then. A player who turns during a sweep hears each sound where its thing is at that moment.
- A thing that has left by then is passed over, and the next one plays in its place.
- A paused game does not tick the mission. A sweep that was under way drops itself when the game comes back more than a second late: the look is old.

**The director**

`Audio/SoundDirector`, pure. Its rules, written at its top:

1. One stage. A system sounds only while nothing of a higher rank holds it.
2. The ranks: a warning, before what the player has just asked for, before standing guidance.
3. A system takes the stage for a stated time, and the hold ends by itself when that time is over. A system that fails, or is never ticked again, cannot silence the others for good.
4. A lower rank never takes the stage from a higher one. It is refused, and answers in words or not at all.
5. Whoever is silenced comes back by itself the moment the stage is free.

Who asks it today:

- **The sweep** takes the stage as "asked", and asks again with every sound, so a sweep that runs late keeps it. A warning would refuse it (the line still answers the key) or cut it short (no line is owed then). No warning system exists yet; the rule is tested through the director.
- **The sound check** takes it for its two ticks. The beacon's own sound is that very tick: with the beacon on in a scene, a tick heard during the check was not told apart from the beacon's. Not asked for by name; raised.
- **The path beacon** is standing guidance. It asks whether it may sound and rests when it may not, the way a screen silences it, so its first sound comes on the frame the stage is free.

Not under it: the hearing quiz and the options screen's sound preview. Both play under a screen of the mod's own, where the beacon is silent already.

Not in it yet: a budget of voices sounding at once. It comes with the first system that plays more than one sound at a time.

**The pieces**

- `Audio/SoundDirector`.
- `Audio/ListenerSpace`: a point of the world as the listener has it (meters to the right, up, ahead). The beacon carried this arithmetic inside itself; the beacon and the sweep now share it.
- `Audio/SweepPlan`: the order and the line.
- `Audio/SurroundSweep`: the session, pure over the cue player, the speech and clock seams and the director.
- `MissionNavigator.TryReadSurroundings` (the read a bracket key makes: it settles the category, and says why when there is nothing) and `TryReadThing` (one thing by its identity, asking the source that had the last one).
- The option `SweepSound`.
- Game-facing: the Slash key and `TickSweep` in the mission behavior (a screen with the keys or a conversation ends a sweep without a word), and the wiring in `SubModule`.
- Slash joined the keys answered with "You are down." and the scene's key summary.

**Why Slash**

- The game binds it nowhere (every hotkey category and every raw key read in the decompiled v1.5.7 assemblies; round 109).
- The mod's own use of it is panel focus, which needs a screen that has the keys (`NarrationCoordinator.CyclePanelFocus` returns without a word when none has). The sweep is polled only while none has.

**Found on the way**

- **The beat drifted.** A sound waits for the frame it is due in, and each next sound was timed from the frame that played the last: ten sounds took 1.95 seconds where 1.8 was asked. The beat is now kept from when each sound was due. After a hitch it starts afresh, so nothing is caught up in a burst.
- **A colon is a pause.** The audition's spoken labels are laid into quiet slots sized by an estimate that counted commas and full stops. The sweep's own line has a colon, and did not fit. The estimate counts colons now; labels of two sentences were split, as the rule from round 105 says.

**The auditions**

- `StageScript` (in the tests): the real sweep and the real beacon under one director, over a scripted stretch, the game's frames played to them sixty a second in the order the game ticks them. What they play and say is written down; the auditions lay that into a scene, and the tests assert on the same list.
- Five scenes, numbers 15 to 19: from left to right; ahead and behind; near and far; twelve things; a sweep while the beacon ticks.
- **A scene can test its listener.** Three of them play a sweep that was not announced, and say afterwards what it was. A listener can check what they heard without anyone reading an answer to them.
- Measured through the real library in both headphone renderings: left on the left and right on the right in sweep order; the pause before what is behind more than two and a half steps long; what is behind with less than six tenths of the brightness of what is ahead; a near thing more than four semitones higher than a far one, and more than 3 dB louder; twelve sounds in 2.6 seconds, each told apart in time.
- Measured on what the two systems played: the sweep's first sound on the frame of the key; no tick from the key to the line; the beacon's next tick on the frame the line is said.

### 8. Verified, and not

- **Verified on this machine**: 2,338 tests. 98 rules broken on purpose over the round, each once: 95 were caught at once; the other three were badly formed breaks (two changed nothing in effect, one did not compile) and were caught in a corrected form. Three gaps in the tests were found while the breaks were being written, and closed before the run: the rounding of how far to the side a thing is, the stage kept through a sweep that runs late, and one log line for a sweep with several failed reads. The build deployed and checked with `tools\smoke-start.ps1 -Options` (the main menu reached, the options screen opened and closed, zero warnings, the game closed through its window). The audition scenes rendered through the real library in three renderings. Each of the five new commits built and tested by itself, in a checkout of its own (2,235, 2,253, 2,325, 2,338 and 2,338 tests). The first attempt at splitting them did not pass that check: two commits did not build. They were made again before any push (see the tool lessons). The commit comparison then found the same few setup lines in several of the sweep's tests; helpers took their place, and the changed commits were built and tested once more. The privacy scan found nothing open.
- **Not verified, the user's in the game**: the sweep in a scene (the key, the sound output opening at the first press, the order by ear, the line, the beacon resting); the order panel in a battle; the arrow turn and the rendering by hand and ear.
- **Not built**: pulses; the recorded battles of the plan; a kind of its own sound for each kind of thing; switching the rendering while the game runs.

**Mod words this round (raised)**: "Orders open.", "Orders closed.", "Back.", the card wording, "All selected.", "Selected: 1 and 3.", "None selected.", "active", "partly active", "not available"; "Transfer troops", "Amount: N of M", "To formation N: ...", "N sent to formation K.", "Transfer canceled.", "Transfer closed."; the two arrow turn rows and the rendering row with their explanations; the sweep's line ("Neutral: 7 targets, 3 of them behind you.", "both behind you", "all behind you", "the nearest 12 of 23 targets"); "Sweep sound"; "Slash plays what is around you." in the scene's key summary.

**Defaults raised with the user**: the quiz moved to Shift plus F11; an executed order said in the game's own line; the rendering needing a restart; Slash as the sweep's key; the sweep following the bracket list's category; two passes with a pause; the nearest twelve; five sounds a second; the sound check's two ticks silencing the beacon.

**Numbers the user's ear may change** (constants at the top of `SurroundSweep` and `SweepPlan`): the step of 0.2 seconds; the pause of 0.6; the line 0.35 after the last sound; twelve things at the most; behind from 120 degrees; the ping.

**Tool lessons**:

- A replacement of words in a document misses them where they wrap over two lines. After such a pass, search for each word of the phrase by itself.
- A voice's pauses decide whether a spoken label fits its slot: a colon and a sentence break cost more than a comma. Several short labels, or a list with commas.
- A rule that two pieces of code share is checked in both by one test of each: the listener's space went wrong nowhere because the beacon's tests ran over the shared piece at once.
- Timing kept "from now" drifts by a frame for each event. Keep a beat from when things were due, and start it afresh only after a real stall.
- When a break on purpose is not caught, ask first whether the code it breaks is needed. Two takes of the stage looked redundant until a test of a sweep that runs late showed what the second is for.
- A break on purpose has to change what the code does. Three of this round's did not (a rank that a warning refuses anyway, a flag that was false already, a field left unread, which does not compile): look at what the test sets up before writing the break.
- One file with two concerns can be staged hunk by hunk without anything interactive: `git diff -U0` gives each change by itself, and `git apply --cached --unidiff-zero` stages the chosen ones. But a hunk without context is placed by its line numbers, an insertion by the new side's, and those count the hunks that were left out. They have to be recomputed for the chosen hunks. Left as `git diff` wrote them, an insertion landed one line too late and two commits did not build. Building each commit by itself before the push is what found it: that check is never skipped.
- A shell here-document mangled backslashes again, this time inside a script that wrote another script. Scripts go through the Write tool, also the small ones.

