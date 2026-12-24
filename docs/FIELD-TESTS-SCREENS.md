# What awaits a test on a screen

The part of `docs/FIELD-TESTS.md` for the screens that open over a town's menu or over the map. The same rules hold: an item leaves when the owner confirms it or a log shows it, and the number in brackets is the round that built it. What a screen needs first, such as a fief of your clan's, is in `docs/FIELD-TESTS-SPECIAL.md`.

## A trade, and the inventory

- **T8.** A trade: the Armors filter. Expect under it the helmets, capes and body armor, as the screen shows them. Left and Right on the Filter row, in the game's order, are in round 138's log. [130, 138]
- **T9.** A trade: hold Right on an item until its last one has gone, or Left on one of yours. Expect the row with each new number, then all that went since you pressed the key, and that once more as you let go: "Moved 12 Grain." With Shift held, the same. After it Left and Right do nothing there. One press that takes the last one, "Moved one Iron Ore.", is in round 167's log. [130, 138, 154, 155]
- **T10.** A trade, or the inventory: U on an item of yours with the Equipment set row on civilian. Expect "Equipped" with the item's name, or that it "cannot go in the civilian set". Period on a trade good, with its "Trade rumors:" behind the stats, is in round 167's log. [137, 138]
- **P77.** The inventory or a trade: Period on a longbow. Expect behind its numbers the small pictures of its card, "Not Usable With One Hand, Can't be used with Mounts, Can't be used with Shields", and "Bow" not a second time. On most clothes "Civillian", as the game spells it. On grain "Civillian, Consumable", and then the trade rumors. Log, where no picture is ever said: "The small pictures of an item's card are not said". [167]
- **P78.** The inventory: Period on a thing of yours, then Down and Space, then Down and U. Expect each key to act on the row you stand on, as before. Period now has the game fill a card that is not on the screen, and nothing on the screen may change by it. [167]
- **P79.** The inventory, once you or a companion have the perk "Mounted Crossbowman": Period on a heavy crossbow with that person in the Equipping row, and then with somebody without the perk. Expect "Can't Reload on Horseback" only the second time. The same with "Horse Master", a longbow and "Can't be used with Mounts". [167]
- **T14.** A trade: Space on a row with Ctrl held. Expect the whole stack, as in "Moved 20 Grain."; one and, with Shift, five are in round 158's log, from a town's stash. Space on a thing you wear: "U unequips it." Then A with a filter on: "All items taken. Filter: Mounts.", or both numbers where some are left, as in "12 items taken, 3 left." D with yours: "given". Escape puts everything back. [147, 149]
- **P52.** The inventory, I on the map: Space on a row of yours, then Up to the other side. Expect "Hog, Value: 50, count 1". The same after a battle, in a stash and in a warehouse. Period on "Equipping": the skills of whoever it is. A row of yours, "Value: 12257, you have 1", and a town's trade, which keeps "cost" and "stock", are in round 167's log. [164]
- **P33.** The inventory, I on the map: Space on a thing of yours. Expect "Moved one Grain to the discard pile." Leave with Escape, which puts everything back. The other way, "Moved one War Horse.", is in round 162's log. [147, 149]
- **P68.** Not to be tested yet, and neither are P69 to P71: slaughtering is switched off, by the owner's word, until it is built as decided in round 168. The inventory, on an animal of yours, such as a hog: U. Expect "Slaughter. You will not be able to undo this action. U again does it." Then Down, Up and U: the question again. The same after Space on the row, and after the game's A, which takes the pile back. U once more: "Slaughtered one Hog." The row has one less, and the meat is in your list. [165]
- **P69.** Not yet, see P68. The same with several of a kind: Shift plus U. Expect "Slaughter 5.", or the number there is, the warning, and "Shift plus U again does it." Ctrl plus U: the number of all of them. Pressed again: "Slaughtered 5 Hog." With the last one its row goes, and Up and Down go on from there. [165]
- **P70.** Not yet, see P68. A town's trade: move one thing, then U on an animal of yours. Expect "First confirm what you moved, then it can be slaughtered." On the trader's: "Only your own animals can be slaughtered." Escape puts all back. In a town's stash: "Nothing can be slaughtered here." [165]
- **P71.** Not yet, see P68. The inventory, I on the map: Space puts something you can spare on the discard pile, then slaughter an animal, then Escape. Expect the screen to close without a question, and both to be gone when you open it again. Read from the game's code. [165]
- **P72.** The inventory: U on grain. Expect "Grain cannot be equipped." U on a hog, once and again: "Hog cannot be equipped.", and nothing is slaughtered. U on a saddle or a harness while the one who is chosen has no mount: "Saddle was not equipped.", with its name. U on a horse still puts it on: "Equipped", and its name. [165, 166]

## Recruiting

- **T11.** Recruiting, in a village: Space on a volunteer, then Space again. Expect the second press to say "Nothing focused" and to choose nobody; Down goes on to the next one. [147]
- **T12.** Recruiting: Space on a volunteer, then Down past the volunteers. Expect the heading "Chosen" with the same one under it. Space there: "Gave back one Imperial Recruit." Then A, the game's key for everybody: "5 volunteers chosen. Total Cost: 140." The button for everybody, the numbers below it and Escape with the game's question are in round 158's log. [147]
- **T34.** Recruiting, in a village: Period on a volunteer. Expect the kind of troop and the popup of the mouse: "Infantry. Tier 1. Required XP to Upgrade: 300. Daily Wage: 2 Denars. Skills. Athletics: 20", and so on. The same on one under "Chosen". Period on "Speed": what it is made of. Ctrl plus Period: the troop's page. Log: no line with "troop popup read", which would tell of a failure. [164]
- **T35.** Recruiting: a volunteer whose row ends in "needs more relation, disabled". Expect Space to say how much: "Imperial Archer. You don't have a high enough relation to acquire this troop. You have 5. You need 20." Period says the same behind the kind of troop. The arrows say no more than before. [164]

## The party screen

- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P37.** Party screen: upgrade for more gold than you have, then Enter. Expect the game's reason, "Insufficient funds!" Escape drops it all. [147]
- **P43.** A town or castle of your own: "Manage garrison", and "Manage prisoners" in its dungeon. Expect "Party. Garrison of Poros." as the screen opens, then its first row, "Garrison of Poros, 511 of 695, 34 wounded: Imperial Archer, 40"; in the dungeon "Prisoners of Poros, 0 of 150, heading". Your own stay "Your troops". [158]
- **P44.** The party screen after a battle. Expect "Party." and no name, then the other side as the screen calls it: "Dismiss, prisoners, 12, 5 wounded: Looter, 12". A companion's party has its name: "Minarvina's Party, troops, 20 of 84". With P on the map "Dismiss" is confirmed, by your word and round 167's log. [158]
- **P49.** The party screen, P on the map, a companion's row. Expect Right "Talk, 1 of 1" and U: the talk with them. After it "Party.", and behind its keys the companion's row again: "Gudra, 1, 3 of 4". Down goes on from there. After Space on a troop, U first brings the game's question "Apply Changes?". On a captured lord Right says "Talk, 1 of 2", and U talks to the lord you stand on. [159, 164]
- **P51.** The party screen, a troop with two paths, such as Imperial Recruit. Right: "Path 1 of 2" and the name. Down, Up, then U. Expect "This troop has 2 upgrade paths. Left and Right preview them, then U upgrades along the previewed path.", and nobody upgraded. After Right again two presses of U both go that way. [160]
- **P53.** The party screen, P on the map: F1. Expect how many of each kind you have: "Your troops: Infantry 20, Archers 12". Upgrade one with U, then F1: first what it does, such as "You will pay 120 Denars.", and the horses it takes by name. To tell me: is it too long. Escape puts it all back. [164]
- **P54.** The party screen: Period on a companion. Expect the hit points first, "Hit Points: 85/105. Max. Hit Points: 105. Base: +100.", and at the end "Talk". On your own row, the first of yours: your hit points, then "Party Troop Size Limit." and what it is made of. On "Your prisoners, 0 of 10, heading": the same for prisoners. [164]
- **P55.** The party screen after a battle: the other side's prisoners. Expect the name and the number, "Looter, 12", and no word of recruiting. U there: "Move them to your side first." After Space the row on your side says "none recruitable yet" as before. [164]
- **P56.** Choosing troops for a quest or for an alley of yours: F1. Expect "Progress bar: 3 of 11." before the kinds of troops. Log: the "Spoke" line. [164]
- **P73.** The party screen, P on the map, while somebody can be upgraded or recruited: the two rows in front of your troops. Expect "Upgrade Troops, 5" and "Recruit Prisoners, 3", with the numbers of those who are ready now. Where nobody is, "Upgrade Troops, 0, disabled: You don't have any upgradable troops", and H, which stops at the first of them and then at your troops, are in round 167's log. [165]
- **P74.** "Upgrade Troops", then Space. Expect a list of those who are ready: "Imperial Recruit, 3 of 14 ready, 25 Denars, to Imperial Infantryman or Imperial Archer". Left and Right say a path, Space takes one along it, Ctrl plus Space all who are ready. A path that takes a horse: "needs War Horse", or "War Horse missing". To tell me: is a row too long. [165]
- **P75.** "Recruit Prisoners", then Space. Expect "Looter, 3 of 8 ready, -1 Morale"; Space: "Recruited one Looter." The last row, "Recruit All": who came, "Recruited 2 Looter, 2 Sea Raider."; Space there again: "Nobody is left to recruit." [165]
- **P76.** In either of these lists, after an upgrade or a recruit: F1. Expect what has changed since it opened, as in "-150 Denars. -2 Mount. War Horse: 2. Total: 2". Enter: the list closes, and you hear the button's row with its new number. Once with Escape in its place: the game asks whether you are sure, and after "Yes" everything is as it was. Escape with nothing changed closes at once. [165]

## The clan screen

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]
- **P80.** Clan screen, L on the map: Period on the first row, the clan's leader. Expect what the mouse shows over the portrait: their rank, their clan, what they own. Then Period on "Renown". Expect what the next tier asks for, and what it brings. A row over which the mouse shows nothing, such as "Finance", says "No details." [166]
- **P81.** Clan screen: Period on a family member or a companion. Expect their rank, their clan and what they own. Then Right, and Period on "Recall to your party": "Recall this member to your party." On a skill: what it is good for. Ctrl plus Period opens their page from every row, and Escape there brings you back to that row. [166]
- **P82.** Clan screen, Right on your own party: Period on the row of its troops. Expect the troops of each kind by name, as in "Infantry. Imperial Recruit: 5." A kind that you have none of is left out. On a role that nobody holds: "Party leader is default for unassigned roles". [166]
- **P83.** There, with a companion in the party: Space on a role, choose somebody else, Enter. Expect who has the role now, and Up and Down going on from that role. The builds before could read the old state after such an order. [166]
- **P94.** Clan screen, L on the map: Down from the first row. Expect the leader, the tier and the renown, and then "Members, heading". No "Finance" and no money: the game took them off this screen. H from the top goes to "Members". [168]

## The character sheet

- **P15.** Character sheet: spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P41.** Character sheet: Space on a skill that can take no focus, with no points left or at its most. Expect the skill and the game's reason: "Riding. You don't have enough points.", or "Riding. You cannot give anymore focus points to this skill." The same on the first row of its details, behind Right. [154, 155]
- **P42.** Character sheet, in a skill's details: Space on a perk that reads "locked", "active" or "not chosen". Expect its name and that word alone, "Warrior's Diet, not chosen.", where the whole row was read again before. The same on an attribute with no point to give: "Vigor: 4." [155]
- **P61.** Character sheet, with two companions or more, on the first row, the hero's: Right, and Right again. Expect the next hero at each press, "Character sheet." and the name, and Left the way back. Before, the first press left the row, and the second one said nothing. [164]
- **P62.** Character sheet, on a companion: Space on a perk that can be chosen. Expect the perk's line alone, "Arrow Catcher, at 125, active." Then E or Q: "Character sheet." and the other hero. Log: no line "Character sheet." right before the perk's. [164]
- **P66.** Character sheet, Right on Athletics, down to the perk at 275, whose name ends in a space in the game's texts. Expect no gap before the comma. Log: "Mighty Blow, at 275", where a space stood before the comma. [164]

## The encyclopedia

- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P38.** The encyclopedia, opened on a person from another screen with Ctrl plus Period. Expect that person's page: "Encyclopedia, hero." and the name. A list says its own name, as in "Settlements". The pages inside it, without "Encyclopedia", are confirmed in round 150; "Encyclopedia, hero." with a name, as it came up over a scene another way, in round 154's log. [149, 150]
- **P45.** The encyclopedia: each part begins with the page's own title. Expect on a person "Info: Culture: Empire", "Friends:" and "Enemies:", on a clan "Part of:" and "Wars:", on a village "Bound settlement: Poros". On the character sheet H stops at "Party Role", which was "Character". [158]
- **P63.** A clan's page in the encyclopedia, of a clan that has a feud. Expect "Blood Feuds:" with each clan under the wars, before the history, and Enter on it opens that clan's page. [164]
- **P64.** A troop's page in the encyclopedia. Expect "Facts: Tier 3", then its kind, "Infantry", where the mod said the name of a picture's file. A troop without a mark for one of them has no row for it. [164]
- **P65.** A lord's page in the encyclopedia. Expect the rank right behind the name, "Vassal of the Aserai", as the page writes it, and "Pregnant" where the page shows that sign. [164]

## The appearance screen

- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P32.** The appearance screen, V on the map: E and Q, the game's keys for its categories. Expect the new category, said once, and Down to read it from its top. [147]
- **P39.** The appearance screen, V on the map: Space on a slider, such as Height. Expect "Left and Right change it." On the first row: "Left and Right switch the category." Space on Change Clothing: "Change Clothing, selected", and again without "selected". [149]

## The campaign options

- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]
