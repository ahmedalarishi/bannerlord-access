# What awaits the owner's word

Questions only the owner can answer, by area. None of them blocks the present work. Each is put to the owner with the question dialog when its area is next touched, or answered whenever they like. An answer moves into `docs/DECISIONS.md` and leaves this list.

Each item has a short name, and the round whose record holds the details.

## Privacy

- **Q1.** The old record, now frozen under `docs/history/0001-0112`, is worded more loosely than the documents of today. What of it should be reworded before the repository is public? The scrub tool does that in every version; the frozen files' checksums are then renewed. [98, 99]
- **Q2.** The time of day that every commit carries. Keep or remove? [99]
- **Q3.** Quotation marks in the old record. Which of them stay? [113]
- **Q136.** The scan before a push sorts what it finds into classes, and one class, "worth a look", does not refuse a push: a folder on a machine's drive, a cloud folder, a network share, a network address, a network card's address, an editor's state file. The hook lets such a push through and prints the count, and so does the script for the three checks. The proposal: both start the scan so that this class refuses too, and what is harmless is entered as accepted, with its reason, as the other classes are. [169]
- **Q137.** Checks on GitHub, and the move to a new repository. The plan of round 170, `docs/PLAN-ROUND-170.md`, puts nine things to the owner under "What the owner is asked", each with its proposal: what the public repository is for; a trial; a second net in the private repository; the public repository's name; the history's times, which is Q2; what the documents say beside Q1 and Q3; one library in the history; issues and pull requests; and two downloads. Each is asked when its step is due. [170]

## Departures from what sighted players see

The rule is that narration mirrors the screen. These go beyond it or differ from it. They were shipped with a note and no ruling.

- **Q6.** The first stage of the campaign start screen is announced as "Campaign start". The screen shows no title there. [88]
- **Q7.** A distant point on the map reads "Slows travel by up to N percent". A sighted player sees the terrain, and no number. [85]
- **Q8.** The map's zoom is spoken as "Camera height N percent". The game shows no zoom level. [85]
- **Q11.** A prisoner's upgrade paths: the sighted party card hides them for prisoners. Should the row still say them, with a note to recruit first? [87]
- **Q116.** On a keyboard that is not a US one, a row of the game's own keys: whose word? The game's options often show another sign than the key has. With Drop Weapon on the key Ü of a German keyboard they show ";". The mod says the game's, "Drop Weapon: semicolon". Would the keyboard's word help, as on the mod's own rows, "Drop Weapon: Ü", or both? The owner leaves it as it is, until somebody who plays on such a keyboard can say. [164, 165]
- **Q117.** The encyclopedia says what its pages do not draw: "Mentor", "Companions", "Settlements" and "Clan: Independent" on a person's page, and a word such as "Minor Faction" behind the name of a clan or a kingdom. Should it go on? The proposal: no, as on every other screen. Most of it is one page further, on the clan's. The owner's word: they judge it in the game first, and are asked again. [158, 164, 165]
- **Q118.** On the appearance screen Randomize, Randomize All, Undo and Redo answer with a click. The screen shows the figure, and the sliders move. Should the mod say what changed? The proposal: the rows of the open category that changed, as they read then. The owner's word: it waits for the look at that screen that `docs/BACKLOG-SCREENS.md` tells of. [149, 164, 165]

## What the mouse can do, and no key yet

- **Q123.** Sorting the lists of the party screen, by type, name, count or tier. The proposal: leave it. H goes from list to list, and the lists are short. Or a row at the head of each side, "Sort: Tier, ascending". [158, 164]

## Wording that came from an either-or question

- **Q12.** The interaction prompt reads "Chair, Sit". The question was put as "this or that"; the other form was "Chair, F to sit". [92]

## Defaults and additions that were not asked for

- **Q13.** The mod's Enter acts when the key comes up, on every screen. It was changed to stop the event log from opening by itself. [96]

## Sound

- **Q17.** Warning sounds were planned to follow sight: nothing for a foe straight behind. In the recorded fights blows came from behind too. Keep the rule, or warn for those too? [104]
- **Q18.** A balance setting for left and right: wanted? Windows has one for the whole device; one for the cues alone would go through the mod's own ear data. [102]
- **Q19.** While riding in third person, the camera stays where it was while the horse turns, and the game hears from the camera. Should the view follow the horse? [109]
- **Q75.** The sound output can open at the main menu, and stays off until the slow opening is understood. Once it is on for good: a row on the options screen, or no row, and on whenever a sound cue is on? [145]
- **Q76.** The townspeople's sound seemed wide to the owner, as if it ran into the others. Round 145 changed how often it sounds, not the sound. If it still seems wide after the files of round 145: a shorter sound, a softer one, or another one? New files would offer them. [145]

## Screens and scenes

- **Q20.** Names in a text: Ctrl plus Period would open a short list of the links in that text. Proposed details: the list is called "Links"; each row reads the name and its kind; Enter opens the page; a text with one link opens it at once. What finds the links in a text is there since round 165, `src/BannerlordAccess/Services/TextLinks.cs`. [98, 165]
- **Q21.** Comma on a chair turns to the floor under it. Turn to the seat? [107]
- **Q135.** U on a worn thing says "Unequipped" also where the game leaves it on, as it does with a companion's equipment in a warehouse (read from the game's code, v1.5.7; not checked in the game). The proposal: where the thing stayed, the mod says that it was not unequipped, as putting on says "was not equipped" since round 165. [169]
- **Q59.** The smithy: should the line after a changed piece also say what the weapon now takes of the materials? F1 says it, and so do the materials' rows. Best answered after field test W3. [122]
- **Q23.** The manual: is one page too long? If so, it is cut into chapters by area. [113]
- **Q86.** In a siege the look said "Imperial Legionary" 35 times, one soldier after another. The proposal: a look with the same words as the last look's, within 1.5 seconds, stays quiet. The owner's word: decided from play. [154, 155]

## The troop deployment mode

What the game has, the reasons and more examples are in `docs/DEPLOYMENT.md`.

- **Q113.** How is a formation moved: taken with Space and moved with the arrows, by two rows that Left and Right change, or on a board of squares? The owner has a design of their own and sends it later. Nothing of the moving is built before that. [162, 165]

## The unattended tour

- **Q71.** A save can be of a campaign in Ironman mode, and a tour stops on one at the map. May the tour's first full run walk such a save? A write past the belt would replace such a campaign's only save. `docs/UNATTENDED-TOUR.md` has what the game does with one. The owner's word in round 140: not now; the tour waits, and this is asked again when it is taken up. [139, 140]

## The documents

- **Q134.** Eight items of the field tests are named as a key is: F1, F2, F5, F6, F7, F9, F10 and F12. The item and the key have the same name, and the status reads these names as keys, so it cannot name the eight. The proposal: they take their family's next free numbers, F30 to F37, and the field tests' first file says once which was which. Or they keep their names, and a document says "the item F1" each time. [169]
