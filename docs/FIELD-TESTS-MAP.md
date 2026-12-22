# What awaits a test on the campaign map

The part of `docs/FIELD-TESTS.md` for the campaign map: what you hear there, its notices, and a menu of its that waits. The same rules hold: an item leaves when the owner confirms it or a log shows it, and the number in brackets is the round that built it.

## On the map

- **M13.** At the closest view, one tap of PageDown. Expect the height with one decimal, such as "Camera height 0.2 percent.", and never "0 percent". [130]
- **M14.** Choose a destination with a bracket, load a game from the pause menu, then press G on the map. Expect "No destination selected." [147]
- **M15.** Let the camera come to rest on a town's walls, with W, A, S and D. Expect "No open ground", then its direction and its way, where it said "Off the map." before. Period adds the nearest settlement. [147]
- **X10.** A travel event on the map: while it is up, press N. Expect: if the encyclopedia opens over it, the encyclopedia has the keys, and the event has them again when it closes. [88]
- **M20.** F1 after your party has come to where you sent it, or has lost the party it chased. Expect "Paused", as the map bar shows it. Then 2, 3 and Space: "Playing.", "Fast forward.", "Paused." [158]
- **M21.** The brackets over towns and villages. After the name comes its side, "hostile", "yours" or "allied", no word for a neutral place; at the end its kingdom: "Poros, hostile, southeast, about 9 hours away, Southern Empire, 2 of 53." Before that a village's product: "Sheep". Near enough to see the place also "tournament", "your quest here" for one quest taken there, and "part of your quest" where a quest sends you; from afar none of these. [158]
- **M22.** The category Parties. Expect "Looters, hostile, 12 troops, west, about 2 hours away, 1 of 5."; an army by its name, with all its troops: "Derthert's Army, 420 troops". [158]
- **M23.** Period after a bracket or M. Expect the details of that place or party, "Poros. Owner. Clan: ...", with "unknown" for what the game hides; a hidden number of troops, which is rare, has its size: "unknown, up to 100". After W, A, S or D it reads the ground, and after the next bracket the place again. To tell me: is it too long anywhere. [158]
- **M24.** Ctrl plus Period after a bracket. Expect the town's page, and for a lord's party the lord's; Escape, then M: the same destination. For a hideout or a caravan "No encyclopedia entry here." [158]
- **M25.** Ride on until an enemy comes into sight. Expect "Hostile Looters in sight." by itself and at once, over a line of the message log but not over the answer to a key; in a menu that waits, such as "Wait here for some time" in a town, the same; after any other menu, who came meanwhile; after a load, nothing. To tell me: does it come too often. Log: "Spoke [Warning]:". [158]
- **M26.** With "Caravans in sight" switched on (A39), near a town. Expect "Caravan of ... in sight.", and "3 parties in sight." where many come. [158]
- **M27.** G on a party faster than yours. When it gets away, expect "Temion's Party out of sight." once. Then M: the same, and the nearest party after it. Under Quest targets, G on a party you do not see says that it is out of sight. [158]

## The notices on the map

- **M28.** A notice as it comes on the map, such as an offer of peace or a decision of your realm. Expect its title and its text, in their turn: "Decision: Vote for the new owner of Vostrum." A war, a peace, a siege or a conquest: heard once, in the words you know. Log: a line "Map notice" for each, with its kind, title and text, and why where it was not spoken. [158]
- **M29.** Load a campaign while notices stand on its map. Expect behind the map's first line how many: "3 notices. Slash opens them." With none, nothing. Log: each of them as "Map notice, put up again by the load". [158]
- **M30.** On the map, Slash. Expect "Notices. 3, the newest first.", the keys, then each with its title and text. Time stands, and after Slash or Escape it is as before. Space on a decision: "Notices closed.", then the kingdom screen; on an offer the game's question; on a siege the camera goes there and the mod reads the point. Nothing behind it: "No action here." [158]
- **M31.** In that list, U on a piece of news: "Put away.", then the notice in its place. On an offer, such as a ransom: "Putting this away declines the offer. Enter puts it away, Escape keeps it."; Escape: "Kept." In a town while there are notices, the menu's hint says "Slash opens the settlement panel, then the notices.": Slash twice opens the list, Slash closes it, and you hear the town's menu again. [158]

## A menu that waits

- **M18.** Taken prisoner. Expect the menu to say who holds you, then "Space pauses or runs time. The brackets, M and Period read the map around you.", and no word of browsing options. Space pauses and runs time, 1 to 3 its speeds, each with "Paused.", "Playing." or "Fast forward."; the brackets, M, Period and the zoom read the map, the camera following your captor. An offer, such as a ransom: its text ends with the keys for its options. F3: "Prisoner of" your captor. [152, 158]
  - G, Shift plus G and Home there: "You cannot perform this action while you are imprisoned.", and nothing after it. Up: the menu's text again. [152, 158]
- **M19.** To tell me: a surrender at an encounter, where the menu turns into captivity in place. Is the hint about Space and the map there, as in M18? [152]
- **M32.** Waiting in a town or a village. 1, 2 and 3: "Paused.", "Playing." and "Fast forward.", also while you stand on an option. The menu's hint names them: "1 pauses time, 2 and 3 run it." Home, for the menu's text, then Space: time stops or runs, with the same words. Down to "Stop waiting" and Space: it is chosen, and no word of the time. Log: a line "Time key" for each press; one on an option says "kept from the game for the row in focus". [158]
- **M33.** Waiting in a town. The menu's hint has "Shift plus Tab turns to the map." Press it: "Map.", and the keys there. The brackets, M and Period read, Space pauses and runs time, and Down says "On the map. Shift plus Tab returns to the menu." G: "Not while a menu is open." Shift plus Tab again: the option you were on, and you still wait. In a town's first menu, which does not wait: "Shift plus Tab turns to the map only in a menu that waits.", and you are still in town. If Steam's overlay opens at that key, tell me. Log: "The map's keys are on", then "off". [158]
