# The troop deployment: what a mode for it has to work with

Groundwork for the troop deployment mode, which the owner asked for in round 153. It was written in round 162. In round 179 the owner named a model for it: the way Darkvision lets a player explore a map. It has a part of its own below. The design is worked out with them from there, once the overhaul of the screens is done. Until then the mode rests, and where the proposals further down differ from the model, the model goes first.

Nothing of what is proposed here is built but its first step: the siege engines on the campaign map, in round 163, which have a document of their own, `docs/SIEGE-ENGINES.md`.

Everything about the game here is read from its code and its screens' files, v1.5.7. "Counted" means counted in its scene files. What reading cannot settle stands at the end.

## When there is such a phase

- The game marks the scene with `MissionMode.Deployment` as it starts (`DeploymentHandler.AfterStart`). The screen comes up seconds later, as a log shows. In the tutorial's battles the mark is there and the screen never comes (round 150).
- The screen comes when at least twenty healthy men stand under the player's command, in one of three cases: the player's party leads the side, a town or castle of the player's own clan does, or the player fights in another lord's army (`SandboxBattleInitializationModel.CanPlayerSideDeployWithOrderOfBattleAux`). In the third case all men of the side count, and the player can place only their own hero.
- There is none in a sally out, in a hideout, in a lord's hall, in an alley, and when the player helps in a battle of another lord without being in their army.
- A village raid and a fight for a caravan are field battles, with the same phase. Naval battles belong to a module that was not looked into.

## What a sighted player sees and does there

- The list, which the mod reads.
- The field from above, with the border of each side's area drawn as small banners (`MissionDeploymentBoundaryMarker`), a marker over each own formation, and no number and no distance anywhere.
- The enemy, only when the player defends. When the player attacks, every defender is hidden until the battle begins (`DeploymentMissionController.HideAgentsOfSide`).
- They choose formations with a click or with the digits, and place them with a click or a drag on the ground (`OrderTroopPlacer`). The troops stand there at once. After Ready they would have to walk.
- They give any order with the game's order keys.
- In an assault the commander also changes which engine stands on which place.

The game has done the work before them. On a field with a path between the two sides, infantry stands in front and archers three meters behind, cavalry on the left wing, horse archers and light cavalry on the right (`DefaultDeploymentPlan.DeployFlanks`); on any other field the scene has a point for each formation. In an assault the engines are on their places already, and the game leads the troops. Who changes nothing has a sound line-up.

## The types

- `OrderOfBattleVM`, in the campaign `SPOrderOfBattleVM`: the screen. `IsEnabled` is whether it is shown, `IsPlayerGeneral` whether the player commands the side.
- `OrderOfBattleFormationItemVM.Formation`: the game's formation behind a card.
- `OrderOfBattleVM.SiegeDeployment`, a `SiegeDeploymentVM`: the places for engines. `DeploymentTargets` are the places and `SiegeDeploymentList` the choices for the one that is open, both of `DeploymentSiegeMachineVM`. `IsSiegeDeploymentListActive` is whether a choice is open, `IsSiegeDeploymentDisabled` whether the order panel blocks it.
- `DeploymentPoint`: a place in the scene, with its type, what stands on it and its position.
- `Mission.DeploymentPlan`: each side's area.

## The calls that move a formation

1. `Mission.PlayerTeam.PlayerOrderController`: `ClearSelectedFormations()`, `SelectFormation(formation)`.
2. `SetOrderWithTwoPositions(OrderType.MoveToLineSegment, left, right)`: the call the mouse makes. The two points are the ends of the front line, the left one first, since the formation faces to the left of the way from the first to the second. Two equal points keep the width and the facing.
3. What the mouse does after it: `OrderOfBattleVM.OnUnitDeployed()`, which renews the markers, and the sound "event:/ui/mission/deploy".

All are public. The order takes effect in the same call (`DeploymentHandler.OrderController_OnOrderIssued_Aux`). Where a formation stands is on `Formation`: `OrderPosition`, `OrderGroundPosition`, `Direction`, `Width`, `Depth`. The player's own choice of formations has to be put back afterwards.

A dry run exists: `SimulateNewOrderWithPositionAndDirection` gives each soldier's place without an order.

## The area and the ground

- `Mission.DeploymentPlan.GetDeploymentZoneFrame(team)` in the field: its origin is the middle of the front border, and it looks toward the enemy. The front border lies ten meters before the foremost formation. The area is 50 to 300 meters wide (`DefaultTeamDeploymentPlan.ComputeDeploymentZoneFromFormations`).
- In an assault the corners are points of the scene, and the frame is where the infantry starts, not the front. Counted: each side has exactly one area in all 73 siege scenes.
- So what fits both is the distance from the formation to the border in the four directions, reckoned from the corners of `GetDeploymentBoundaries(team)`.
- `HasDeploymentBoundaries(team)` says whether there is a border at all. Where there is none, the mod must not speak of one.
- A click outside the area does nothing, without a word. An order to a place outside is drawn back to the border along a walking way, so it can end somewhere unexpected (`DefaultTeamDeploymentPlan.GetPathDeploymentBoundaryIntersection`). An order to a place where nobody can stand leaves the formation where it was. The game says none of this.
- Whether a place can be used: `Mission.IsOrderPositionAvailable`, and for one soldier `Mission.IsFormationUnitPositionAvailable`.
- The two sides start about 200 meters apart with up to 20 troops, and up to 600 at the largest battle size (`Mission.ComputeSpawnPathDeploymentOffset`).
- Nothing marks high ground before the battle. What the mod can say is a height in meters.

## The orders given with the game's keys

- They work while the screen is shown, but not while a hero is selected or a type choice is open: the list has the keyboard then (`MissionGauntletOrderOfBattleUIHandler.HandleLayerFocus`).
- Orders without a place act as in a battle: Shield Wall, Hold Fire, Dismount and the like. Engage and Fallback change nothing yet, and Transfer does nothing.
- "Move to Position" sends the troops to where the mouse points (`GauntletOrderUIHandler.GetVisualOrderExecutionParameters`, `OrderFlag`). In a battle it is where the player looks. A player who hears the game cannot know that place. "Reset Deployment" puts the troops back.

## An assault: the places for engines

- A place is for a ram, for a tower, for a ranged engine, or it is a breach: a tower's place whose wall is broken, where nothing can be put.
- A tower's place without a tower has ladders (`SiegeTower.OnDeploymentStateChanged`).
- Counted: in 49 of the 73 siege scenes there is, at wall levels 1 and 3, one place for a ram, two for towers, four for the attackers' ranged engines and four for the defenders'. The other 24 show another picture in the count. So the list comes from the game each time.
- On the screen are only the places for which the side has an engine. With no engine there is none.
- A press on a place is `ExecuteAction()` of its entry, and so is a press on a choice. `RemainingCount` says how many of a kind are left. The last choice is empty and takes the engine away. The same place pressed twice closes the choice.
- A choice with none left, and the kind that stands there already, do nothing (`SiegeDeploymentVM.OnSelectDeploymentSiegeMachine`).
- Only the general can press a place. While the order panel is open nobody can.
- The screen shows pictures alone, with no name and no tooltip; its only word is "BREACHED" (Prefabs/Order/Siege.xml of the game's module Native).
- An attacker sees the defenders' engines on the walls, by reading, though not their men.

Left and right are not to be taken from the game. Its names for the sides are the attackers' view, for both sides, and in one scene of 55 they are the wrong way round (counted). Its own sentence for defenders turns them around. The mod reckons them from the positions, as the player's side sees them facing the enemy.

## An assault: the troops

- The game leads every formation of the player's from the start. After Ready it goes to the ram, the towers and the ladders by itself.
- Any order but the two for the game's lead ends that for the formation (`OrderController.BeforeSetOrder`). From then on it waits for orders. "Delegate Command" gives it back. So who moves a formation before an assault has to hear this.
- With the order panel open, a click on a gate, a ram, a tower, a ladder, a ranged engine or a pile of stones sends the chosen formation there (the `GetOrder` methods of `IOrderable`).

## The keys there

What the game reads while the screen is shown is in `docs/KEYS.md`, under "Panels and screens". For this mode it comes to three things.

- The arrows, M, the brackets and Period are free of the game there.
- The mod's keys for a scene rest while the screen is shown, and the combat mode is off. The keys of every screen act on the list, and Enter is the mod's alone.
- Space acts twice: it presses the mod's row, and while it is held it lifts the camera.

## The model: exploring a map as in Darkvision

The owner's word of round 179: a player moves over the field with the movement keys, and one key sends the chosen troops to the point they have reached. The keys and the sounds that belong to it are the model too, and more can be added.

How it works there, read from its guide and its code, at commit 8a4385c of 2026-12-14:

- A point moves over the ground, apart from anybody's body. W, A, S and D glide, and with Shift twice as fast. The arrows go step by step, five feet at a time. Q and E turn the facing, and the keys and the sounds turn with it.
- A glide says nothing while it lasts. Where the point comes to rest its line is said once. A step reads each landing.
- Backspace sends the chosen people to the point. Enter acts on what is there. C brings the point back to the leader, and Slash or Home to what was last chosen in a list. K says where it is.
- Ctrl with a digit chooses one of the party, and Ctrl plus A all of them.
- Each kind of thing has a key that goes from one to the next, the nearest first. The point stays where it is meanwhile, so a player can look around from there.
- What is heard: the game's own sounds from the point and not from a body. A tone for a wall, for each of four directions, the louder the nearer. A tone for the slope, only while the height changes. A sweep over everything near.
- At each choice one of four sounds says how to get there: straight, by a way round, not at all, or out of sight.

What fits here, and has to be worked out with the owner:

- The game has such a point already. W, A, S and D move its camera over the field in this phase, Space lifts it and Z lowers it. On the campaign map the mod reads what lies under the same kind of camera (M44).
- The digits choose a formation, as the game has it. Backspace is taken there: it is one of the game's order keys.
- Nobody moves before Ready, and the field is seen from above. So nothing runs away from a player who looks around.
- The edge of the area would take the place of the walls, and ground where nobody can stand the place of "not at all".
- The slope is worth the most here: nothing on the screen marks high ground.

Open: whether places are told from the point or from where the player stands, as answered in round 165. Which of the sounds come first. How the width and the facing of a formation are set.

## The mode proposed

- On while the deployment screen is shown under the mark Deployment, off with the first of the two that ends. The mark alone is not enough.
- It has no line of its own. "Battle deployment." is said as the screen comes, and "Combat mode on." after Ready.
- In the code one more value of `KeyMode` in `src/BannerlordAccess/Services/KeyModes.cs`, with the heading "In the troop deployment" on the Controls tab. `src/BannerlordAccess/Hooks/SceneMode.cs` has the mark already.
- Its keys are those that move a formation, and a player can change them. The list keeps the keys of every screen. The order keys stay the game's.
- While it is on, Space is the mod's alone.

## The rows proposed

Under each formation in use, one more row:

- "Place: 13 meters behind the front border, in the middle, facing the enemy"
- In an assault, where the game keeps no middle: "Place: 13 meters behind the front border, 20 meters from the left one, facing the enemy"
- Period adds the width, the room on each side, the height against the front border, the nearest other formation, and where the player's own body is.

In an assault, under the heading "Siege engines", behind the heroes and before the two buttons, so that End and Enter stay the short way:

- "Ram's place: Battering Ram"
- "Left tower's place: Siege Tower", "Ladders" or "Breached"
- "Ranged place 1 of 4: Trebuchet" or "Empty", counted from left to right

Space opens the choice in the list's place: "Siege Tower, 1 left", "Ladders". Left closes it. A choice with none left says so and does nothing. The enemy is said only where a sighted player sees them. The mod never says that a place is good.

## Moving a formation, as proposed

- Space on the Place row takes it: "Archers taken."
- Up leads toward the enemy, Down back, Left and Right along the front: five meters a press, on and on while held. Each press says the number that changed. A held key says the place once, on letting go. Ctrl with an arrow goes to the border.
- Space puts it there, and the place is read anew from the game: "Archers placed, 18 meters behind the front border."
- Escape leaves it where it stood. While a formation is in hand, Escape is kept from the game.
- A step ends at the border and says "border". Where nobody can stand it says "no footing here", and Space there is refused with the same words.
- Until Space it is only reckoned, with the game's own test of the ground. Then one order is given, the mouse's.
- In an assault, taking a formation says that the game leads it now, and that it will wait for orders once it is placed.
- Turning and width come later. The order keeps both as they are.

## The steps

1. Done in round 163: the engines on the campaign map, by `docs/SIEGE-ENGINES.md`. The choice in the list's place is a part of its own since then, `src/BannerlordAccess/Narration/ListInAListsPlace.cs`, for the lists of the later steps too.
2. The places for engines in an assault. The list of the deployment moves out of `src/BannerlordAccess/Narration/KnownScreens.Missions.cs` into a file of its own first.
3. The Place row: hearing where each formation stands. Useful by itself.
4. Moving a formation, first in the field, and in an assault after that.
5. Later, each by itself: turning and width, the six filters, sending a formation to a gate or an engine, the enemy's engines in sight, the formations as something the brackets find.

## What the owner answered, and what is open

- Where a formation stands is told from where the player stands. So the examples above that measure from the front border get new words. [165]
- The order "Move to Position" begins the moving. [165]
- How a formation is moved is Q113 in `docs/OPEN-QUESTIONS.md`. It has its model since round 179, and the design is worked out with the owner. The steps before that need no answer.

## What can be tested without the game

- The reckoning: the four distances in an area of any shape, a step, the border, left and right for both sides, turned by each quarter.
- The sentences, the rows, each refusal, the row right after a choice.
- That an attacker hears nothing of the defenders, and that no border is named where there is none.
- The keys: which acts where, what is kept from the game, the heading on the Controls tab.

## What only a run can settle

- That an order of the mod's moves the troops, and that the place read right after it is the true one.
- That left and right are true, held against something outside the mod.
- That an assault has a border: the scenes write the tags in small letters, and the code asks with a capital.
- That an attacker really has the defenders' engines in sight.
- That Space no longer lifts the camera.
- How long the reads take with full armies.
- Whether and how a naval battle has this phase.
