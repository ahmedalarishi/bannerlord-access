# What awaits the owner's word

Questions only the owner can answer, by area. None of them blocks the present work. Each is put to the owner with the question dialog when its area is next touched, or answered whenever they like. An answer moves into `docs/DECISIONS.md` and leaves this list.

Each item has a short name, and the round whose record holds the details.

## Privacy

- **Q1.** The old record, now frozen under `docs/history/0001-0112`, is worded more loosely than the documents of today. What of it should be reworded before the repository is public? The scrub tool does that in every version; the frozen files' checksums are then renewed. [98, 99]
- **Q2.** The time of day that every commit carries. Keep or remove? [99]
- **Q3.** Quotation marks in the old record. Which of them stay? [113]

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

- **Q127.** The clan screen's panel of a fief names its people and its villages in one row each, "Villages: Ryibelet, Hertogea", and Period does nothing on that screen. The proposal: as on the kingdom screen, "Villages, heading" and a row for each, with Period for its tooltip and Ctrl plus Period for its page. Period would then also read what a fief's numbers are made of. Or the rows alone, without Period. Or as it is. [164, 165]
- **Q128.** Should U say what a slaughter brought? The proposal: "Slaughtered one Hog. Meat: 2." Or as now, "Slaughtered one Hog.", and the meat is heard on its own row. [165]
- **Q129.** A slaughter makes final what was moved on the screen before it, and only the manual says so. Should the first U say it, where something was moved? The proposal: "Slaughter. You will not be able to undo this action. What you moved before becomes final too. U again does it." Or as now, the game's warning alone. [165]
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
- **Q59.** The smithy: should the line after a changed piece also say what the weapon now takes of the materials? F1 says it, and so do the materials' rows. Best answered after field test W3. [122]
- **Q23.** The manual: is one page too long? If so, it is cut into chapters by area. [113]
- **Q86.** In a siege the look said "Imperial Legionary" 35 times, one soldier after another. The proposal: a look with the same words as the last look's, within 1.5 seconds, stays quiet. The owner's word: decided from play. [154, 155]

## The troop deployment mode

What the game has, the reasons and more examples are in `docs/DEPLOYMENT.md`.

- **Q113.** How is a formation moved: taken with Space and moved with the arrows, by two rows that Left and Right change, or on a board of squares? The owner has a design of their own and sends it later. Nothing of the moving is built before that. [162, 165]

## The unattended tour

- **Q71.** A save can be of a campaign in Ironman mode, and a tour stops on one at the map. May the tour's first full run walk such a save? A write past the belt would replace such a campaign's only save. `docs/UNATTENDED-TOUR.md` has what the game does with one. The owner's word in round 140: not now; the tour waits, and this is asked again when it is taken up. [139, 140]
