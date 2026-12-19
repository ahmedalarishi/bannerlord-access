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

## Keys

- **Q56.** Enter on the settlement panel and the encounter panel acts on the row, and the game opens its event log with it. Space does the panels' actions alone. The owner's word: leave it for now. The mod may take over a key of the game by now where that fits, as it does in the smithy. [119, 122]
- **Q82.** Ctrl plus O reads the objectives everywhere. In a scene the game's taunt wheel reads O whatever is held, so the wheel opens while Ctrl plus O is down and closes as the keys come up. It taunts only if the mouse chose a taunt meanwhile. Read from the game's code, v1.5.7; no log shows it yet. The proposal: the mod takes Ctrl plus O from the game, as it takes Ctrl plus tilde, so a plain O stays the game's taunt. [153]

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
- **Q83.** The election popup: seven choices of round 153, each built the way that is easiest to undo. The proposal: keep all seven. [153]
  - Its opening leaves out the decision's description and your influence, which the popup never shows.
  - A number beside a picture is named by the picture's tooltip, as in "Loyalty: 60".
  - The bars are read by the kingdoms' names; the banners have no hover.
  - The icon of the other kingdom's other wars has no hover there, and is read "At War", the kingdom screen's word for it.
  - The notables, pictures that only a hover names, are read by name.
  - "Details" is read as a heading.
  - Period on an option says "No details.", where it said nothing.

## Speech

- **Q80.** A sign alone in a text box goes to the screen reader as itself since round 152. Read from NVDA 2026.3.2's source: NVDA says it at the player's punctuation level, so at the default level 15 signs stay silent alone, such as the question mark, and at "most" three. If A23 finds one silent: the mod asks NVDA for its character level, as NVDA's own echo does, which needs NVDA's newer controller library, a download; or a setting brings back the mod's names; or it stays with the level. [152]

## The unattended tour

- **Q71.** A save can be of a campaign in Ironman mode, and a tour stops on one at the map. May the tour's first full run walk such a save? A write past the belt would replace such a campaign's only save. `docs/UNATTENDED-TOUR.md` has what the game does with one. The owner's word in round 140: not now; the tour waits, and this is asked again when it is taken up. [139, 140]
