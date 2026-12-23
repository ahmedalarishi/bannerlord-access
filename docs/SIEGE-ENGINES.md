# Siege engines: what choosing them on the map has to work with

Groundwork for the troop deployment mode, by the owner's word of round 158, and held against the game's code once more in round 162. The rest of that mode is in `docs/DEPLOYMENT.md`. Nothing of it is built. While it is not, a player who commands a siege with this mod has no engines, since the game builds none by itself for a commander.

Everything here is read from the game's code and its screens' files, v1.5.7. What reading cannot settle stands at the end.

## What the game shows

While the player is in a siege, the map draws a view over the besieged town: `GauntletMapSiegeOverlayView`, movie "MapSiegeOverlay", view model `MapSiegeVM` (`SandBox.ViewModelCollection.MapSiege`). The view is made in the first frame of the map with a siege of the player's, after a load too (`SettlementVisualManager.OnFrameTick`). It belongs to the map screen and is no screen of its own: the siege's menu, `menu_siege_strategies`, stands beside it and keeps the keyboard. The game has no key for any of it. The mouse alone chooses.

It shows:

- The camp's bar, "Building Siege Camp", until the camp is ready.
- Places for engines. An engine has a picture, a bar and a number in the queue. An empty place is a circle on the ground, which pulses for the commander: a sighted player is invited to choose.
- Every one of the 53 towns and 67 castles has one place for a ram, two for towers and four for ranged engines, and four for the defenders' engines (counted in the map's scene). The game allows no more.
- The two wall sections, each with its bar.

## The types

- `MapSiegeVM.PointsOfInterest`, a list of `MapSiegePOIVM`. The game sorts it anew in every frame by the distance from the camera. A list of the mod's must be ordered by `Type` and `MachineIndex`, never by the game's order.
- `MapSiegePOIVM.Type`: WallSection, DefenderSiegeMachine, AttackerRamSiegeMachine, AttackerTowerSiegeMachine, AttackerRangedSiegeMachine. `MachineIndex` is the index in the game's own array. The towers' indexes go on after the rams'.
- `MapSiegePOIVM.Machine` is the engine there, a `SiegeEvent.SiegeEngineConstructionProgress`, or null for an empty place. `IsPlayerSidePOI`, `HasItem`, `IsConstructing`, `CurrentHitpoints` and `MaxHitpoints` are what the picture is drawn from. `QueueIndex` is -1 for the other side's engines. `Machine` is renewed in the next frame (`MapSiegeVM.Update`): a row read right after a choice would still say "Empty", so it has to read the siege's own list at that index.
- The bar has three meanings: the building progress while it is built, the progress of the move while it is redeployed, and else the hit points.
- An engine: `SiegeEngine` with `Name`, `Description`, `ManDayCost`; `Progress`, `IsConstructed`, `IsActive`, `IsBeingRedeployed`, `RedeploymentProgress`, `Hitpoints`, `MaxHitPoints`. It is one object from its first hour on, wherever it is moved.
- `MapSiegeVM.ProductionController`, a `MapSiegeProductionVM`: the choice for one place. `IsEnabled` is whether it is open, `LatestSelectedPOI` the place, `PossibleProductionMachines` the buttons, each a `MapSiegeProductionMachineVM` with `Engine`, `NumberOfMachines` (how many of it are in reserve), `IsReserveOption` and `ActionText`.
- Without the view model, the game's own data is the same: `PlayerSiege.PlayerSiegeEvent.GetSiegeEventSide(side).SiegeEngines`, with `SiegePreparations`, `DeployedSiegeEngines`, `ReservedSiegeEngines`, `DeployedMeleeSiegeEngines` and `DeployedRangedSiegeEngines`. The mod reads it so already for the camp and for the finished engines (`PlayerSiegeAdapter`).

## The calls

1. `MapSiegePOIVM.ExecuteSelection()`, public: the click on a place. It opens the choice.
2. On an empty place the buttons are the engines of its kind. On a place with an engine there is one button: "Cancel" while it is being built, "Move to Reserve" once it stands or moves.
3. `MapSiegeProductionMachineVM.OnSelection()`, public: the click on a button. For an engine it takes one from the reserve, or begins a new one. It closes the choice.
4. `MapSiegeProductionVM.ExecuteDisable()`, public: closes the choice without one. A click on the ground does the same, and so does the game itself once the engine that the choice is about is gone.

The game's own click also plays "event:/ui/panels/siege/engine_click", and a second click on the same place closes the choice (`GauntletMapSiegeOverlayView.OnSiegeEngineClick`). As the camp or an engine of the player's side is finished, that view plays "event:/ui/panels/siege/engine_build_complete". The game has no words for either.

## The conditions

- The click counts only while a menu is up (`SettlementVisualManager.OnMouseClick`), with a siege of the player's, and not while the fight is in the lord's hall (`MapSiegeVM.OnSelectionFromScene`). Both are asked on the mouse's way, before `ExecuteSelection()`, which asks neither. The mod has to ask them itself.
- Only for the one who commands: `EncounterModel.GetLeaderOfSiegeEvent(siege, side)` is the main hero, and `SiegeEvent.IsPlayerSiegeEvent`. In an army's siege that another lord commands, the game answers the click with nothing. It has words for that elsewhere: "You are not in command of this siege."
- The game does not look at the side of the place that was clicked. On an enemy's place its choice would act on the player's own engine with the same index. The mod should offer the choice on the player's own places alone, by `IsPlayerSidePOI`.
- "Cancel" on an engine that is not finished throws it away, and its progress with it. The game does not ask first.
- "Move to Reserve" keeps the engine. It takes two hours of the game to stand again. Such moves run beside the building and beside each other.
- Some engines lie finished in the reserve from the start: a Ballista by a perk of the besiegers' leader, Ballistas and Catapults by the town's buildings, and a Catapult by a perk of its governor (`DefaultSiegeEventModel`). They stand in the reserve until somebody puts them on a place.
- Which engines are offered (`DefaultSiegeEventModel`): attackers, close: Battering Ram, Siege Tower. Attackers, ranged: Ballista, Onager, Trebuchet, and the fire versions with the perks for them. Defenders: Ballista and Catapult, and their fire versions the same way.
- A side that the player commands has the plan "Custom" from the start, and with it the game builds nothing by itself (`SiegeEventCampaignBehavior.SetDefaultTactics`, `DefaultSiegeStrategyActionModel`). So a player who cannot choose has no engines at all. In the assault that is fought, a tower's place without a tower has ladders (`DeploymentPoint`). When another lord takes the command, the game chooses a plan of its own again.

## How long it takes, and what it is worth

- The camp comes first. Then one engine at a time, in the order in which they were placed. All of it stands still while a battle at the siege goes on (`SiegeEvent.Tick`).
- An engine takes its cost divided by the square root of the healthy men, in days, before skills, perks and the leader's traits (`DefaultSiegeEventModel.GetConstructionProgressPerHour`). The costs: camp 48, Ballista 8, Battering Ram 12, Siege Tower 16, Catapult 16, Onager 20, Trebuchet 24. With 400 men a Battering Ram takes 0.6 days, and the camp 2.4.
- Some events of a siege, such as "Besiegers' Blues", move the camp forward by 10 or 20 percent, and one can breach a wall.
- "Send troops" weighs the engines: at walls of level 1 the walls count 5.0 for the defenders without any, about 3.0 with a ram and two towers, and about 2.5 with four ranged engines as well. Finished engines in reserve count too. Walls that are all broken count far less (`DefaultCombatSimulationModel.GetSettlementAdvantage`).
- In an assault that is fought, the engines stand in the scene that are finished, on a place and not on the move (`SiegeDeploymentMissionController`). The reserve does not come along.
- After every such assault the ram and the towers that stood ready are gone, whole or not, and a second assault needs new ones. Ranged engines keep the hit points they have left. After an ambush by the besieged everything stays that was not destroyed (`SiegeEvent.SetSiegeEngineStatesForSiegeSide`).
- "Send troops" that ends without a winner costs the camp: it is built again from nothing.

## The words the mouse shows

`SandBoxUIHelper.GetSiegeEngineInProgressTooltip(engine)`, `GetSiegeEngineTooltip(type)` and `GetWallSectionTooltip(settlement, index)`, all public and static, give the tooltip's rows. The mod's `TooltipReader.ComposeRows` can read them.

They say: the name, the description, "Build Cost", "Hit Points", for a ranged one its rate of fire and its damage; then "In Progress: 40%" with "Currently Building" or "In Queue: 2", or "Redeploying: 40%", or "Hit Points: 85% (425 / 500)"; for a wall "Hit Points" or "Breached". The first engine in the queue says "Currently Building" also while the camp is still being built and nothing of it is. The number in the queue counts every engine that is not ready, those on the move among them, so an engine on the move can say it too. Over an empty place the mouse shows nothing.

## The rows proposed

A panel of its own beside the siege's menu, or a part of the encounter panel (Q110). Each row names its place first and then what stands there, so it stays the same thing to the ear when an engine is chosen:

- "Siege engines, heading"
- "Ram's place: Battering Ram, In Progress: 40%, Currently Building"
- "Tower's place 1: Siege Tower, In Progress: 0%, In Queue: 1"
- "Tower's place 2: Empty"
- "Ranged place 1: Trebuchet, Hit Points: 100% (3200 / 3200)"
- "Ranged place 2: Empty"
- "Walls, heading", then "Wall 1, Hit Points: 85% (425 / 500)" or "Wall 1, Breached"
- "Defenders' siege engines, heading", then theirs

"Empty" is a word of the game's (`str_empty`). The names of the places would be the mod's own: an empty place has only its circle.

The keys: Period reads the tooltip. Space on an empty place of one's own opens the choice in the panel's place, as a party's popup opens in the settlement panel: "Ballista", "Onager, 1 in reserve", "Trebuchet". Space chooses, and the cursor is back on the place. Space on an engine opens the one button, "Cancel" or "Move to Reserve". Left closes the choice. For everybody but the commander Space says the game's "You are not in command of this siege." On the other side's places and on the walls it says "No action here."

## What the owner is asked

Q109 to Q112 in `docs/OPEN-QUESTIONS.md`: whether this is built first, where the list stands, whether the mod says that no engine is chosen, and whether "Cancel" asks.

## What only a run can settle

- Whether `ExecuteSelection()` works while the menu has the keyboard. By the code it does: nothing on its way asks for the menu, the keyboard or the mouse, and the engine is set by the campaign, which knows no screen.
- The way to try it: besiege a town as the commander, put a ram on its place, and hear the row at once. As the camp is ready its number rises. The mod then says "Battering Ram ready." as it does today, and in the assault the ram stands there.
