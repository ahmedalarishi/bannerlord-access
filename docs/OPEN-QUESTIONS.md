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

- **Q20.** Names in a text: Ctrl plus Period would open a short list of the links in that text. Proposed details: the list is called "Links"; each row reads the name and its kind; Enter opens the page; a text with one link opens it at once. [98]
- **Q21.** Comma on a chair turns to the floor under it. Turn to the seat? [107]
- **Q59.** The smithy: should the line after a changed piece also say what the weapon now takes of the materials? F1 says it, and so do the materials' rows. Best answered after field test W3. [122]
- **Q23.** The manual: is one page too long? If so, it is cut into chapters by area. [113]
- **Q86.** In a siege the look said "Imperial Legionary" 35 times, one soldier after another. The proposal: a look with the same words as the last look's, within 1.5 seconds, stays quiet. The owner's word: decided from play. [154, 155]
- **Q108.** Enter on the quests screen and on the town management screen closes them, as Escape does, with nothing left to confirm (read from the game's code, v1.5.7). On the kingdom screen and the clan screen it presses the row since round 162. The same on these two? [162]

## The troop deployment mode and the siege engines

What the game has, the reasons and more examples are in `docs/DEPLOYMENT.md` and `docs/SIEGE-ENGINES.md`. The first four are needed before the first step, the last three before a formation is moved.

- **Q109.** What is built first: the siege engines on the campaign map, the engines at the start of an assault, or moving the troops before a battle? The proposal: the engines on the map. While the player commands a siege the game builds none by itself. [162]
- **Q110.** Where do the engines on the map stand: in a list of their own behind Slash, with the encounter panel one more Slash away, as a part of that panel, or as a row of the siege's menu? The proposal: the list of their own. [162]
- **Q111.** Should the mod say once, with "Siege camp ready.", that no siege engine is chosen? The screen shows only circles that pulse. The proposal: yes. [162]
- **Q112.** "Cancel" throws an unfinished engine away with all the work in it, and the game does not ask. Should the mod ask first? The proposal: yes. [162]
- **Q113.** How is a formation moved: taken with Space and moved with the arrows, by two rows that Left and Right change, or on a board of squares? The proposal: the arrows. Escape would be kept from the game while a formation is in hand. [162]
- **Q114.** From where is a formation's place measured: the front border, the player, or the infantry? The screen shows no number. The proposal: the front border. [162]
- **Q115.** The order "Move to Position" sends the troops before a battle to where the mouse points. Should it begin the moving with the arrows, stay as it is with the new place said, or be kept back? The proposal: it begins the moving. [162]

## The unattended tour

- **Q71.** A save can be of a campaign in Ironman mode, and a tour stops on one at the map. May the tour's first full run walk such a save? A write past the belt would replace such a campaign's only save. `docs/UNATTENDED-TOUR.md` has what the game does with one. The owner's word in round 140: not now; the tour waits, and this is asked again when it is taken up. [139, 140]
