## Round 106: the hearing quiz, Friendly and Neutral, finer pitch steps, the tick as a cue, and five answers (GitHub's old commits, friend and neutral, steering a horse, where Comma looks, the game's lock-on) (2026-11-28, 1,929 tests, deployed; the quiz and the new categories await the user in the game)

The user's notes on round 105: eight numbered items and two notes on the sound files.

Five commits: the license, Friendly and Neutral, the pitch steps with the tick, the quiz, this record.

### 1. The license: the owner's name alone (the user's item 1)

The copyright line names the owner and nothing else. `ProjectLicenseTests` holds the line to a person's name alone, still without spelling it. The privacy scan's acceptance for `LICENSE` stands.

### 2. How long GitHub keeps removed commits, and what that means for the release (the user's item 2)

Their question: is there really no stated time; and their wish: to publish the project with its whole timeline, so that the work since July shows, and not as one thing that appears on release day.

- **Searched again; there is no stated time.** GitHub's own guide on removing sensitive data says that after a forced push the old commits may still be reached by their ids in GitHub's cached views, and that removing them for good is done by GitHub Support, who run the clean-up on request and only for sensitive data that cannot be made harmless otherwise. No number of days is given anywhere in it.
- **What others measured**: researchers who looked at commits removed by forced pushes found them still retrievable by their ids years later, by the full id and by its first four characters, and concluded that GitHub keeps them as far as anyone can tell for good. That is their finding, not a statement by GitHub.
- **A deleted repository** can be restored for 90 days: the one number GitHub does state.
- **The timeline does not depend on the repository.** Every commit carries its own dates. GitHub's documentation says a profile places a commit by its author date, and a repository's list by its commit date. The scrub of round 99 kept both dates of every commit byte for byte. So the whole history, pushed into a newly created repository, shows every commit since July at its own date, on the profile as well: commits count there once they are on the default branch of a repository that is no fork and their e-mail address belongs to the account.
- **The one thing not to do** is to switch the present private repository to public. GitHub keeps commits that a forced push removed, and a public repository's activity lists its forced pushes.
- **The plan for release day, unchanged and now with its reason**: create a new repository, push the history as it is, keep or delete the private one. What a new repository does not carry over is its own creation date, and stars, issues and releases, of which there are none.
- Not verified: whether deleting a repository removes its unreachable commits from GitHub at once. It does not matter for the plan: nothing links a new repository to them.

### 3. Friendly and Neutral in place of Characters (the user's item 3)

Their question: is the old "Characters" list now the friendly people (then call it that), and does the game know only friends and enemies, or also neutrals.

- **The game knows three kinds of people in a scene**, by its own names (v1.5.7, decompiled): `LocationCharacter.CharacterRelations` is Neutral, Friendly, Enemy. `MissionAgentHandler` spawns a neutral character on no team at all (`Team.Invalid`), a friendly one on the player's allied team, an enemy on the player's enemy team.
  - Neutral: townsfolk, guards, merchants, the tavern's people, an arena's master and spectators.
  - Friendly: the player's clan members and the companions of their party (`HeroAgentSpawnCampaignBehavior`), a bodyguard who came along.
  - Enemy: sentries of a stealth mission, a hideout's guards.
- **In a battle there are no neutrals**, and the friendly side is two kinds: the player's own team and allied teams. The HUD's markers keep them apart (`TeamTypes`: the player's team, an allied team, an enemy team, neutral).
- So "Characters" held two kinds. It is two categories now: **Friendly** (on a team that is not an enemy's) and **Neutral** (on no team). `Services/PersonRelationRule` holds the rule, pure and tested; `CharacterNavTargetSource` reads its two facts (the engine's enemy test, and whether the person has a team). The order: Hostile, quest markers, points of interest, objects, items, Friendly, Neutral, mounts.
- Not built: the player's own troops apart from allies.
- The names are the mod's: "Friendly" and "Neutral", beside the user's "Hostile". Raised in the reply.

### 4. Steering the horse onto the path (the user's item 4: research)

Their question: when mounted, could the path key steer the mount as it steers the character on foot.

- **How a rider steers** (decompiled `MissionMainAgentController`): the A and D keys set the rider's turn flags (`MovementControlFlag.TurnLeft` and `TurnRight`), and the engine turns the horse. The view is separate: M and Comma turn the view, which steers a walker and not a horse (round 98).
- **The game can set a heading at once**: `Agent.SetMovementDirection(direction)`. It uses it itself: for the riders it places at the start of a conversation (`MissionConversationLogic`, together with setting the mount's look direction), for cinematics, for the crew of siege engines.
- So the path key could turn the horse the way it turns the player on foot: one call on the mount, with the view turned along.
- **The catch**: at a gallop an instant turn is something no sighted rider can do, and a horse's turning is part of riding. A turn at once is fair where a walker's is: standing or at a walk.
- **Proposed, not built, awaiting the user's word**: mounted, M turns the horse onto the path when it stands or walks; at a trot or faster it says how far to steer ("steer right, 40 degrees") and turns nothing. The direction words while riding count from the horse's heading. Not tried in the game: what the engine does with a ridden horse whose heading is set under it.

### 5. Where Comma looks, and what it changes for F (the user's item 5: research)

Their questions: would talking to people still work if Comma turned to the chest; is a chest only a person's; what about items, arrows, chairs.

- **How the game decides what F acts on** (decompiled `MissionMainAgentInteractionComponent.FocusTick`): a line from the camera along the view, ten meters at most and cut where it meets the ground or a wall. The nearest person whose body that line meets (three tenths of a meter thick) is the focus; for things, the nearest usable object the line meets. In this game what is faced is what is targeted: there is no other targeting for F.
- **For people, the chest is the safer point**: the line to the feet ends at the ground and meets the legs only just before it. Talking keeps working either way.
- **F does not depend on where Comma looks for a chosen target**: since rounds 87 and 94 the mod hands the game the chosen thing itself, from either list.
- **A chest is a person's.** Each kind of thing has its own right point: an item lies where it is (exact today), a horse's is its body (round 97), a chair's is its seat (today Comma looks at the floor under it, which is why the crosshair misses chairs and F sits through the hand-over), a door's is the door.
- **What it would change in play** is only a fight: a thrust or an arrow goes where the view points, so chest height on an enemy is an aiming aid. For friendly and neutral people it changes nothing but the crosshair.
- Not built. The user's decision.

### 6. The game's lock-on, explained (the user's item 6)

- It is an option of the game, "Lock Target", off by default, on the key "Lock target" (the middle mouse button). It works in battles, arena and tournament fights, hideouts and street fights, with a melee weapon or empty hands.
- **Nothing has to be targeted first.** On the key's release the game looks for enemies within twenty meters whose direction lies within about eighteen degrees of where the view points, sideways and in height, and takes the one closest to the middle of the view, a nearer one counting a little more. No enemy in that cone, no lock. It is not "the nearest enemy": it is the one being faced.
- Held longer than three tenths of a second, the key shows which enemy it would take.
- **While locked** the game turns the player's look to that enemy every frame, at head height, as both move. Moving, attacking and blocking stay the player's.
- **It ends** on the key again, when the enemy falls or is more than twenty-five meters away, with a ranged weapon in hand, or when the fight ends.
- For a blind player the missing piece is the facing: the Hostile category with Comma faces an enemy, after which the game's own key would take them. Looking at the feet from close by can fall outside the cone's height, which chest height would not.
- A key of the mod could set the lock on the selected enemy directly. Not built: the user's decision, with item 5.

### 7. The hearing quiz (the user's item 7: go, with 0 as its own answer)

Step 1c of the plan, in its first form.

- **A screen of the mod at the main menu.** Ctrl plus F11 opens and closes it; Escape closes. Away from the main menu it does not open, and it closes if the main menu goes away: under a screen of the mod the game's own keys keep working (arrows steer the party on the map, the numpad switches weapons in a scene).
- **The numpad is a compass**: 8 ahead, 9 ahead and right, 6 right, 3 behind and right, 2 behind, 1 behind and left, 4 left, 7 ahead and left. 5 plays. **0 is for a sound that cannot be placed** (the user's addition): counted by itself, never as a wrong direction.
- **Practice**: a compass key plays that direction, three pings five meters away, and names it afterwards. 5 plays once around.
- **A scored round**: forty sounds, five from each direction, drawn by chance, no words. 5 plays the first; an answer brings the next. At the end a few sentences: right, within one step, ahead and behind mixed up, could not tell, the hardest direction and what it was taken for, and the plan's two marks (nine in ten within one step; ahead for behind at most one time in ten).
- **The log** gets each sound's truth, answer, time and replays, and one line for each direction with what it was heard as.
- **Rows**: the sound (ping, knock, tick; Left and Right choose and play it), practice, the round, the last result, close.
- **How it is built**: `Audio/QuizScore` (the compass and the counting, pure), `Audio/HearingQuiz` (the session on the device, speech and clock seams), `Input/HearingQuizHotkeys`, `SoundCheck.EnsureOpen` (the sound output handed to another user, quietly), `Key` with the numpad's digits, `IGameLocation.IsAtMainMenu`.
- **A screen of the mod's own, for the first time**: any object can be a screen. It is registered under its own type name beside the catalog and put on the stack like a screen of the game. Closing takes it off as a release while it still counts as open, so the screen underneath says its name again.
- **Verified in the real game** with `tools\smoke-start.ps1 -Quiz`: asked for at start, the output opened in 0.7 seconds, the screen attached and spoke, right then left played, it closed, "Main menu" was said again; zero warnings.
- **Left for later forms**, as the plan lists them: height, distance, the two headphone renderings side by side, a moving task in a scene, speech against a crowd of sounds.

### 8. The hearing tool: parked (the user's item 8)

Their word: ignore it for now. No download is asked for. The facts stay in round 105's section.

### 9. The user's ear on round 105's two files

- **The meters spoken**: good, the distances can be told. Their criticism: the gaps between sixty, forty and twenty; something that comes closer quickly leaves twenty meters misjudged. They want every ten meters at the far end.
  - **Built**: the pitch has fifteen steps where it had eight (`CueCoding.PitchSteps`), half a semitone each; each step is a distance about a quarter farther. Every ten meters from sixty to twenty has a step to itself.
  - The bank of versions grew with it, so `CueVersions` makes the versions as made at once (the loudest: a cue that cannot be that loud is still refused when the bank is built) and a darker version when it is first asked for.
  - The file says sixty, fifty, forty, thirty, twenty, fifteen, ten, six, four, two.
  - Measured on the way: twenty-nine steps would have doubled the test time, and at a quarter of a semitone the rounding made fifty to forty a single small step.
- **Ping or tick**: both are great; the tick is "very good", quiet and small, and would suit the path or a target for movement.
  - **Built**: the tick is one of the mod's cue sounds (`CueSounds.Tick`), with its limits written beside it: behind it is only quieter, and a single tone is the hardest to place at the side. The quiz offers it.
  - **Catalogued for the settings screen** (their note): which sound plays in which context, to replace or mix.

### Other things in this round

- **The game's copy**: the round-106 build is deployed. Check starts: the plain one, and the one with the quiz.
- The whole suite takes about thirty seconds now (it was twenty-one): the finer steps of pitch are tested at every step.

**Mod words this round (raised)**: "Friendly", "Neutral"; everything the quiz says ("Hearing quiz", its hint, the row texts, "Round done.", the summary's sentences, "Zero is for a sound you cannot place. It counts in the scored round.", "Press 5 for the sound first.", "Once around, from ahead to the right.", "Hearing quiz closed.", "The hearing quiz opens at the main menu.").

**Tool lessons**:
- `Select-Object -First` stops the script it reads from. A deploy cut that way left the old program in the game, and the check start then tested the wrong build without a word. Collect a script's output first, then pick lines.
- A screen with no view model of the game needs its own check in the real game: an unattended run behind a switch of the smoke start, as the sound check has.
- Closing a screen of the mod's own: take it off the stack before it stops counting as open, or the stack sweeps it away silently and the screen underneath is never named again.
- Measure before choosing a number: the step count that looked finest was the slowest and not the clearest.
- A question about a service's rules is answered from its own documentation first and from what others measured second, and the two are told apart in the answer.

