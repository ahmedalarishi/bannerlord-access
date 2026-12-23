# What awaits a test on a screen

The part of `docs/FIELD-TESTS.md` for the screens that open over a town's menu or over the map. The same rules hold: an item leaves when the owner confirms it or a log shows it, and the number in brackets is the round that built it. What a screen needs first, such as a fief of your clan's, is in `docs/FIELD-TESTS-SPECIAL.md`.

## A trade, and the inventory

- **T8.** A trade: the Armors filter. Expect under it the helmets, capes and body armor, as the screen shows them. Left and Right on the Filter row, in the game's order, are in round 138's log. [130, 138]
- **T9.** A trade: hold Right on an item until its last one has gone, or Left on one of yours. Expect the row with each new number, then all that went since you pressed the key, and that once more as you let go: "Moved 12 Grain." With Shift held, the same. One press that takes the last one says "Moved one Grain." After it Left and Right do nothing there. [130, 138, 154, 155]
- **T10.** A trade, since round 137 moved Period's reading behind a seam: Period on a trade good, such as grain, once you have seen other markets; and U on an item of yours with the Equipment set row on civilian. Expect after the stats "Trade rumors:" and the game's lines, where it has any; and "Equipped" with the item's name, or that it "cannot go in the civilian set". [137, 138]
- **T14.** A trade: Space on a row with Ctrl held. Expect the whole stack, as in "Moved 20 Grain."; one and, with Shift, five are in round 158's log, from a town's stash. Space on a thing you wear: "U unequips it." Then A with a filter on: "All items taken. Filter: Mounts.", or both numbers where some are left, as in "12 items taken, 3 left." D with yours: "given". Escape puts everything back. [147, 149]
- **P33.** The inventory, I on the map: Space on a thing of yours. Expect "Moved one Grain to the discard pile." Leave with Escape, which puts everything back. The other way, "Moved one War Horse.", is in round 162's log. [147, 149]

## Recruiting

- **T11.** Recruiting, in a village: Space on a volunteer, then Space again. Expect the second press to say "Nothing focused" and to choose nobody; Down goes on to the next one. [147]
- **T12.** Recruiting: Space on a volunteer, then Down past the volunteers. Expect the heading "Chosen" with the same one under it. Space there: "Gave back one Imperial Recruit." Then A, the game's key for everybody: "5 volunteers chosen. Total Cost: 140." The button for everybody, the numbers below it and Escape with the game's question are in round 158's log. [147]

## The party screen

- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P37.** Party screen: upgrade for more gold than you have, then Enter. Expect the game's reason, "Insufficient funds!" Escape drops it all. [147]
- **P43.** A town or castle of your own: "Manage garrison", and "Manage prisoners" in its dungeon. Expect "Party. Garrison of Poros." as the screen opens, then its first row, "Garrison of Poros, 511 of 695, 34 wounded: Imperial Archer, 40"; in the dungeon "Prisoners of Poros, 0 of 150, heading". Your own stay "Your troops". [158]
- **P44.** The party screen after a battle, and with P on the map. Expect "Party." and no name, then that side as the screen calls it: "Dismiss, prisoners, 12, 5 wounded: Looter, 12". With P, after Space on a troop of yours: "Dismiss, troops, 1: Imperial Archer, 1". A companion's party has its name: "Minarvina's Party, troops, 20 of 84". [158]
- **P49.** The party screen, P on the map, a companion's row. Expect Right "Talk, 1 of 1", Period "Talk", and U: the talk with them, then "Party." and its first row again. After Space on a troop, U first brings the game's question "Apply Changes?". On a captured lord Right says "Talk, 1 of 2", and U talks to the lord you stand on. [159]
- **P51.** The party screen, a troop with two paths, such as Imperial Recruit. Right: "Path 1 of 2" and the name. Down, Up, then U. Expect "This troop has 2 upgrade paths. Left and Right preview them, then U upgrades along the previewed path.", and nobody upgraded. After Right again two presses of U both go that way. [160]

## The clan screen

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]

## The character sheet

- **P15.** Character sheet: spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P41.** Character sheet: Space on a skill that can take no focus, with no points left or at its most. Expect the skill and the game's reason: "Riding. You don't have enough points.", or "Riding. You cannot give anymore focus points to this skill." The same on the first row of its details, behind Right. [154, 155]
- **P42.** Character sheet, in a skill's details: Space on a perk that reads "locked", "active" or "not chosen". Expect its name and that word alone, "Warrior's Diet, not chosen.", where the whole row was read again before. The same on an attribute with no point to give: "Vigor: 4." [155]

## The encyclopedia

- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P38.** The encyclopedia, opened on a person from another screen with Ctrl plus Period. Expect that person's page: "Encyclopedia, hero." and the name. A list says its own name, as in "Settlements". The pages inside it, without "Encyclopedia", are confirmed in round 150; "Encyclopedia, hero." with a name, as it came up over a scene another way, in round 154's log. [149, 150]
- **P45.** The encyclopedia: each part begins with the page's own title. Expect on a person "Info: Culture: Empire", "Friends:" and "Enemies:", on a clan "Part of:" and "Wars:", on a village "Bound settlement: Poros". On the character sheet H stops at "Party Role", which was "Character". [158]

## The appearance screen

- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P32.** The appearance screen, V on the map: E and Q, the game's keys for its categories. Expect the new category, said once, and Down to read it from its top. [147]
- **P39.** The appearance screen, V on the map: Space on a slider, such as Height. Expect "Left and Right change it." On the first row: "Left and Right switch the category." Space on Change Clothing: "Change Clothing, selected", and again without "selected". [149]

## The campaign options

- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]
