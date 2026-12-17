# What awaits a test in the game

Everything here is built and passes the offline tests, but has not had its first check in the game. Nothing counts as verified by silence: an item leaves this list when the owner confirms it or a log shows it, and the round's record says so. What the manual describes and this list does not name has been confirmed in the game.

The list is ordered by where you are in the game, so that one sitting in one place clears what can be cleared there. It has three files: this one for the menus, the map and the screens you reach from them, `docs/FIELD-TESTS-SCENES.md` for the places you walk in, and `docs/FIELD-TESTS-SPECIAL.md` for what needs something special first. Each item has a short name you can say, such as "S4". The number in brackets is the round that built it; its record under `docs/history` has the details.

## Sound files that await your ear

None at the moment. When there are some, they lie in `dist\sound-auditions\listen next`, with `questions.txt` beside them. That folder is in the working folder only, never in git.

## Anywhere, and at the main menu

- **A2.** On the options screen, on the Sound tab, set "Sound rendering" to the mod's own head model. Restart the game and press F11. Expect: "binaural with the mod's own head model". Log: a "Sound rendering:" line at startup names it. [111]
- **A3.** The hearing quiz again, with the tick or the knock chosen in its Sound row. Optional. [106]
- **A8.** At the main menu, open the hearing quiz with Ctrl plus Shift plus F11. Expect: the same keys close it. Shift plus F11 alone says nothing. [120]
- **A9.** On the options screen, on the Sound tab, the four rows from "Hostile in a sweep" to "Things in a sweep". Expect to hear each sound as you choose it. [121]
- **A13.** With "Pulses", "Friendly in pulses" and "Neutral in pulses" left on, start the game again. Expect pulses in the first scene with people in it, without touching the options. On the options screen, Period on "Pulses": people on your side and on no side keep a calm pace however near they are, "each by themselves". Log: at the start "Pulses are on (Pulses in settings.txt)." and no "Pulses for neutral: off." Round 147's log has the first line, with the two kinds still off. [144, 145, 146]
- **A15.** On the options screen, on the Sound tab, set "Calm pace in pulses" to 1.5 seconds or to 1 second, and close the screen in a scene where friendly or neutral people pulse. Expect the new pace at once. Period explains the row. Log: at the next start "Pulses keep a calm pace of 1.5 seconds (PulsesCalmSeconds in settings.txt)." The row itself, from 2 seconds to 1.5 and back, is in round 147's log. [146]
- **A16.** Ctrl plus F11, then Space on a heading, there and in any other list. Expect "No action here." Close the screen on another tab than Sound and open it again: it opens on that tab. The four tabs and H through the headings are in round 147's log. [146]
- **A17.** The keys that round 147's log does not show. Since round 146 each reads its name from the catalog, and each should do what it always did: the hearing quiz (A8); in a scene Slash and Shift plus Slash; in a fight the numpad, and J, L, I, K and H in the combat mode (F16); in a battle Backspace, Ctrl plus O and the digits; the smithy; letters in the encyclopedia's search. The owner confirmed the others in round 147. [146, 147]
- **A18.** The game's own options screen: E and Q, the game's keys for its tabs. Expect each new tab to be named, as on Tab, and Down to read that tab's first row. [147]
- **A10.** To tell me: does the one line `shell:Personal\Mount and Blade II Bannerlord\BannerlordAccess\Logs`, typed after Windows plus R, open the log's folder. [126]

## The campaign map

- **M13.** At the closest view, one tap of PageDown. Expect the height with one decimal, such as "Camera height 0.2 percent.", and never "0 percent". [130]
- **M10.** An encounter on the map. Expect its menu to start straight with its description, without the word "Menu". [94]
- **M14.** Choose a destination with a bracket, load a game from the pause menu, then press G on the map. Expect "No destination selected." [147]
- **M15.** Let the camera come to rest on a town's walls, with W, A, S and D. Expect "No open ground", then its direction and its way, where it said "Off the map." before. Period adds the nearest settlement. [147]
- **M16.** A random event while you travel: Enter before you chose an option. Expect the game's reason, "You must select an option". Before, Enter did nothing and said nothing. [147]

## A town or village menu

- **T3.** A town's settlement panel, Slash from the menu. A person with a quest names it, as in "quest available: Army of Poachers". Space on a number: "No action here." [117]
- **T4.** A village's settlement panel. Expect its name, then "Militia", then "Hearth" with its number. [117]
- **T5.** On the panel, Space on a lord's party. Expect its name and lines, then its first action, as in "Derthert's Party. Food: 12. Speed: 4.50. View Distance: 9. Donate Troops, 5 of 7". Up reads the lines again; a greyed-out Talk to Party Leader says the game's reason. Leave the popup once by an action, once by Slash and once by Escape. Log: each ends in "Portrait popup closed, open balance 0.", never in "Clearing a stuck portrait time lock". [118]
- **T8.** A trade: the Armors filter. Expect under it the helmets, capes and body armor, as the screen shows them. Left and Right on the Filter row, in the game's order, are in round 138's log. [130, 138]
- **T9.** A trade: take the last one of an item with Right, or give your last one with Left, then press Left, Right and Space on its place, and Down. Expect Left and Right to do nothing, Space to say "Nothing focused", and Down to read the row that took its place. Its line with "you have 0", and the item on the other side, are in round 138's log, from the inventory with its discard pile. [130, 138]
- **T10.** A trade, since round 137 moved Period's reading behind a seam: Period on a trade good, such as grain, once you have seen other markets; and U on an item of yours with the Equipment set row on civilian. Expect after the stats "Trade rumors:" and the game's lines, where it has any; and "Equipped" with the item's name, or that it "cannot go in the civilian set". [137, 138]

- **T11.** Recruiting, in a village: Space on a volunteer, then Space again. Expect the second press to say "Nothing focused" and to choose nobody; Down goes on to the next one. Before, the second press chose the next one unheard. [147]
- **T12.** Recruiting: Space on a volunteer. Expect "Chose one Imperial Recruit.", and after the volunteers the heading "Chosen" with the same one under it. Space there: "Gave back one Imperial Recruit." The numbers below follow each press, as in "Total Cost: 40", "Party size: 49 of 60" and "Wages: 120 (+4)". Then A, the game's key for everybody: "5 volunteers chosen. Total Cost: 140." Escape leaves without them, after the game's question. [147]
- **T13.** Recruiting: choose volunteers who cost more than you have, then Enter. Expect the game's reason, "You don't have enough money." [147]
- **T14.** A trade: Space on a row of the merchant's, then on one of yours. Expect "Bought one Grain." and "Sold one Grain."; with Shift held, "Bought 5 Grain.", and with Ctrl held the whole stack, "Bought 40 Grain." Space on a thing you wear: "U unequips it." Then A with a filter on: "All items bought. Filter: Mounts.", or both numbers where some are left, as in "12 items bought, 3 left." D the same with yours. Escape puts everything back. [147]

## In the smithy

- **W4.** Period on the Blade row, and on a weapon of the Smelt tab. Expect the blade's own numbers, and the weapon's, as the mouse would show them. Since round 139 both come through a seam that has not run in the game yet. [122, 139]

The smithy's other items need materials. They stand in `docs/FIELD-TESTS-SPECIAL.md`.

## Screens you reach from the map

- **P1.** Clan screen, Right on a family member. Expect a panel with Talk, Recall, Show on map, Change name, traits and skills. [90]
- **P3.** Clan screen, a party's panel: Space on a switch, such as "Allow raiding villages: on"; Left, Right and Space on the wage limit. [90]
- **P6.** Clan screen, Space on a family member who is not selected. Expect: the talk goes to that person. [88]
- **P8.** On the party screen, H lands on the first entry of each roster. On the character sheet, H between its headings is in round 141's log. [95, 141]
- **P9.** Party screen, Ctrl plus Space on a troop of which there are several, also one that can be upgraded. Expect the whole stack to go, "Moved 23 Imperial Archer.", and nobody to be upgraded: that is on U alone since round 147. Escape drops it all. Log: a "Space pressed: ctrl=" line says whether the game saw the Control key. [86, 147]
- **P10.** Party screen, Ctrl plus Period on a prisoner. Expect the troop's page, or a spoken reason why not. Log: an "Encyclopedia link" line names the cause when no page opens. [87]
- **P11.** A troop's encyclopedia page. Expect rows "Upgrades to" and "Upgrades from"; Enter opens them. [87]
- **P13.** An encyclopedia page's bookmark row; a list entry that reads ", bookmarked". [68]
- **P15.** Character sheet: spend a point, then press R. Expect: the point stays spent, as R is not the game's reset. [116]
- **P29.** Character sheet, the row below the hero. Expect the level beside the hero's name, the one F4 and the saved game name, then the bar's numbers, as in "Level: 5, XP 18592/19650". Before round 141 it said the next level. [141]
- **P30.** The encyclopedia, opened over another screen: Enter on a person's clan, then Left. Expect each page at once, and nothing of the screen beneath between two pages. Escape then names the screen you come back to. [147]
- **P31.** Party screen: Space on a prisoner or a troop of which there is one, then Space again. Expect the second press to say "Nothing focused" and to move nobody; Up and Down go on from there. [147]
- **P33.** The inventory, I on the map: Space on a thing of yours. Expect "Discarded one Grain."; Space on it on the other side, "Took one Grain." Leave with Escape, which puts everything back. [147]
- **P34.** Party screen, its numbers. Expect on the first row of each list how many are in it, as in "Your troops, 47 of 60, 2 wounded: Polmarc, 1"; an empty list that has room as a heading, "Your prisoners, 0 of 10"; on a troop's row its wounded, "Imperial Archer, 5, 2 wounded"; on a wounded hero's, "wounded". [147]
- **P35.** Party screen: Space on a troop, "Moved one Imperial Archer."; with Shift held, "Moved 5 Imperial Archer."; on a companion the name alone. U on a troop that is ready: "Upgraded one.", or "Upgraded one to Imperial Archer." where it had two paths. U on a prisoner who is recruitable now: "Recruited one Looter." Escape drops it all. [147]
- **P36.** Party screen from the map, with prisoners: D, then A. Expect "All prisoners given. Yours: 0.", then "All prisoners taken. Yours: 5." E and Q do the same with your troops. Leave with Escape: Enter after E lets them go for good, without asking. Log: at the start "The game's moves of everything: 7 of 7 are watched." [147]
- **P37.** Party screen: upgrade for more gold than you have, then Enter. Expect the game's reason, "Insufficient funds!" Escape drops it all. [147]
- **P18.** The appearance screen, V on the map: Space on Reset. Expect it to ask first, with Yes and No. [117]
- **P19.** The appearance screen, V on the map, the Hair category. Expect its color first, then the styles, and no "Flip Hair". [117]
- **P32.** The appearance screen, V on the map: E and Q, the game's keys for its categories. Expect the new category, said once, and Down to read it from its top. [147]
- **P28.** On the map, Escape, then Campaign Options. Right on a difficulty row: its new value, then "Difficulty Presets: Custom" where the rows no longer fit a preset. Space switches Auto Allocate Clan Member Perks. Period reads a row's description. Space on Reset Tutorial: the game's question, with Yes and No. Close and open again: the changes stay. [133]

## In a scene, at a board, on a horse, in a fight

Those items have a file of their own, `docs/FIELD-TESTS-SCENES.md`.

## What needs something special first

Those items have a file of their own, `docs/FIELD-TESTS-SPECIAL.md`: a new campaign, a kingdom, a fief or a workshop of your clan's, a tournament, a siege, a release, the materials for a smithy and the like. What every log is read for needs no test: it stands in `docs/LOG-WATCH.md`.
