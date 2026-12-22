# Siege engines: what choosing them on the map has to work with

Groundwork for the troop deployment mode, by the owner's word of round 158. Nothing of it is built. While it is not, a player who commands a siege with this mod has no engines, since the game builds none by itself for a commander.

Everything here is read from the game's code and its screens' files, v1.5.7. What reading cannot settle stands at the end.

## What the game shows

While the player is in a siege, the map draws a view over the besieged town: `GauntletMapSiegeOverlayView`, movie "MapSiegeOverlay", view model `MapSiegeVM` (`SandBox.ViewModelCollection.MapSiege`). The view is there wherever `PlayerSiege.PlayerSiegeEvent` is not null (`SettlementVisualManager`). It belongs to the map screen and is no screen of its own: the siege's menu, `menu_siege_strategies`, stands beside it and keeps the keyboard. The game has no key for any of it. The mouse alone chooses.

It shows:

- The camp's bar, "Building Siege Camp", until the camp is ready.
- Places for engines, each with a picture, a bar and a number in the queue: up to three close engines and four ranged ones for the attackers, up to four ranged ones for the defenders. How many places there are is the town's own: the frames in its model.
- The wall sections, each with its bar.

## The types

- `MapSiegeVM.PointsOfInterest`, a list of `MapSiegePOIVM`. The game sorts it anew in every frame by the distance from the camera. A list of the mod's must be ordered by `Type` and `MachineIndex`, never by the game's order.
- `MapSiegePOIVM.Type`: WallSection, DefenderSiegeMachine, AttackerRamSiegeMachine, AttackerTowerSiegeMachine, AttackerRangedSiegeMachine. `MachineIndex` is the index in the game's own array. The towers' indexes go on after the rams'.
- `MapSiegePOIVM.Machine` is the engine there, a `SiegeEvent.SiegeEngineConstructionProgress`, or null for an empty place. `IsPlayerSidePOI`, `HasItem`, `IsConstructing`, `CurrentHitpoints` and `MaxHitpoints` are what the picture is drawn from. `QueueIndex` is -1 for the other side's engines.
- The bar has three meanings: the building progress while it is built, the progress of the move while it is redeployed, and else the hit points.
- An engine: `SiegeEngine` with `Name`, `Description`, `ManDayCost`; `Progress`, `IsConstructed`, `IsActive`, `IsBeingRedeployed`, `RedeploymentProgress`, `Hitpoints`, `MaxHitPoints`. It is one object from its first hour on, wherever it is moved.
- `MapSiegeVM.ProductionController`, a `MapSiegeProductionVM`: the choice for one place. `IsEnabled` is whether it is open, `LatestSelectedPOI` the place, `PossibleProductionMachines` the buttons, each a `MapSiegeProductionMachineVM` with `Engine`, `NumberOfMachines` (how many of it are in reserve), `IsReserveOption` and `ActionText`.
- Without the view model, the game's own data is the same: `PlayerSiege.PlayerSiegeEvent.GetSiegeEventSide(side).SiegeEngines`, with `SiegePreparations`, `DeployedSiegeEngines`, `ReservedSiegeEngines`, `DeployedMeleeSiegeEngines` and `DeployedRangedSiegeEngines`. The mod reads it so already for the camp and for the finished engines (`PlayerSiegeAdapter`).

## The calls

1. `MapSiegePOIVM.ExecuteSelection()`, public: the click on a place. It opens the choice.
2. On an empty place the buttons are the engines of its kind. On a place with an engine there is one button: "Cancel" while it is being built, "Move to Reserve" once it stands or moves.
3. `MapSiegeProductionMachineVM.OnSelection()`, public: the click on a button. For an engine it takes one from the reserve, or begins a new one. It closes the choice.
4. `MapSiegeProductionVM.ExecuteDisable()`, public: closes the choice without one.

The game's own click also plays "event:/ui/panels/siege/engine_click", and a second click on the same place closes the choice (`GauntletMapSiegeOverlayView.OnSiegeEngineClick`). As the camp or an engine of the player's side is finished, that view plays "event:/ui/panels/siege/engine_build_complete". The game has no words for either.

## The conditions

- The click counts only while a menu is up (`SettlementVisualManager.OnMouseClick`), with a siege of the player's, and not while the fight is in the lord's hall (`MapSiegeVM.OnSelectionFromScene`).
- Only for the one who commands: `EncounterModel.GetLeaderOfSiegeEvent(siege, side)` is the main hero, and `SiegeEvent.IsPlayerSiegeEvent`. In an army's siege that another lord commands, the game answers the click with nothing.
- The game does not look at the side of the place that was clicked. On an enemy's place its choice would act on the player's own engine with the same index. The mod should offer the choice on the player's own places alone, by `IsPlayerSidePOI`.
- "Cancel" on an engine that is not finished throws it away, and its progress with it. The game does not ask first.
- "Move to Reserve" keeps the engine. It takes two hours of the game to stand again.
- Which engines are offered (`DefaultSiegeEventModel`): attackers, close: Battering Ram, Siege Tower. Attackers, ranged: Ballista, Onager, Trebuchet, and the fire versions with the perks for them. Defenders: Ballista and Catapult, and their fire versions the same way.
- A side that the player commands has the plan "Custom" from the start, and with it the game builds nothing by itself (`SiegeEventCampaignBehavior.SetDefaultTactics`, `DefaultSiegeStrategyActionModel`). So a player who cannot choose has no engines at all. In the assault that is fought, a tower's place without a tower has ladders (`DeploymentPoint`). When another lord takes the command, the game chooses a plan of its own again.

## How long it takes, and what it is worth

- The camp comes first. Then one engine at a time, in the order in which they were placed.
- An engine takes its cost divided by the square root of the healthy men, in days, before skills, perks and the leader's traits (`DefaultSiegeEventModel.GetConstructionProgressPerHour`). The costs: camp 48, Ballista 8, Battering Ram 12, Siege Tower 16, Catapult 16, Onager 20, Trebuchet 24. With 400 men a Battering Ram takes 0.6 days, and the camp 2.4.
- Some events of a siege, such as "Besiegers' Blues", move the camp forward by 10 or 20 percent, and one can breach a wall.
- "Send troops" weighs the engines: at walls of level 1 the walls count 5.0 for the defenders without any, about 3.0 with a ram and two towers, and about 2.5 with four ranged engines as well. Finished engines in reserve count too. Walls that are all broken count far less (`DefaultCombatSimulationModel.GetSettlementAdvantage`).
- In an assault that is fought, the finished engines stand in the scene (`SiegeDeploymentMissionController`).
- "Send troops" that ends without a winner costs the camp: it is built again from nothing.

## The words the mouse shows

`SandBoxUIHelper.GetSiegeEngineInProgressTooltip(engine)`, `GetSiegeEngineTooltip(type)` and `GetWallSectionTooltip(settlement, index)`, all public and static, give the tooltip's rows. The mod's `TooltipReader.ComposeRows` can read them.

They say: the name, the description, "Build Cost", "Hit Points", for a ranged one its rate of fire and its damage; then "In Progress: 40%" with "Currently Building" or "In Queue: 2", or "Redeploying: 40%", or "Hit Points: 85% (425 / 500)"; for a wall "Hit Points" or "Breached". The first engine in the queue says "Currently Building" also while the camp is still being built and nothing of it is.

## The rows proposed

A panel of its own beside the siege's menu, or a part of the encounter panel:

- "Siege engines, heading"
- "Battering Ram, In Progress: 40%, Currently Building"
- "Siege Tower, In Progress: 0%, In Queue: 1"
- "Siege Tower 2, Empty"
- "Trebuchet, Hit Points: 100% (3200 / 3200)"
- "Ranged engine 2, Empty"
- "Walls, heading", then "Wall 1, Hit Points: 85% (425 / 500)" or "Wall 1, Breached"
- "Defenders' siege engines, heading", then theirs

"Empty" is a word of the game's (`str_empty`). "Ranged engine" would be the mod's own: the empty place has only a picture.

The keys: Period reads the tooltip. Space on an empty place of one's own opens the choice in the panel's place, as a party's popup opens in the settlement panel: "Ballista", "Onager, 1 in reserve", "Trebuchet". Space chooses, and the cursor is back on the place. Space on an engine opens the one button, "Cancel" or "Move to Reserve". Left closes the choice. For everybody but the commander Space says that they do not command this siege.

## To ask the owner then

- Whether "Cancel" asks first, since the game throws the engine away without a question.
- Whether the menu's text should say that no engine is chosen, once the camp is ready. The screen shows only empty places.
- Whether the panel is one of its own or a part of the encounter panel.

## What only a run can settle

- Whether the view is there from the first moment of the siege's menu, or some frames later.
- Whether `ExecuteSelection()` works while the menu has the keyboard. By the code it does: it asks nothing about the keyboard.
