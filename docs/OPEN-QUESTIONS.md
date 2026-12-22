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
- **Q99.** The game's picture of influence inside its texts says nothing today, so a number stands alone. The owner wants the best way weighed first, since the word may stand in the same text already. What the game's code shows, v1.5.7. [158]
  - Nine sentences in the game's code have the picture. In eight the number stands alone: "This action costs 500 Denars and 100", when a companion is given a fief; "You will pay 200 Denars, 30"; "I want you to join my army. (40)"; "Your army shared their food with your starving soldiers. You spent 5".
  - In the ninth the word came before: "You don't have enough influence for this solution. (30)". In none does it stand right beside the picture, as "denars" often does beside the coin.
  - Not read yet, since they stand in the game's own text files alone: the election's cost line, a party's cost in army management, and a tournament's prize.
  - The proposal: the game's own word where the picture stands, "100 Influence", and the number alone where the text has said the word already, as in the ninth.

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
- **Q100.** An enemy who comes into sight is said on the open map only. While a menu waits, as in the camp of a siege, nothing is said, though the map behind the menu shows them. The proposal: in a siege too, since an army that comes to relieve the town is seen there. The other ways: in every menu that waits, or on the open map only, as built. [158]

## The unattended tour

- **Q71.** A save can be of a campaign in Ironman mode, and a tour stops on one at the map. May the tour's first full run walk such a save? A write past the belt would replace such a campaign's only save. `docs/UNATTENDED-TOUR.md` has what the game does with one. The owner's word in round 140: not now; the tour waits, and this is asked again when it is taken up. [139, 140]
