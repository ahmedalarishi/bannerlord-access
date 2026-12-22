# Round 160: the four silent screens of the campaign

Started 2026-12-22, finished 2026-12-23. State: finished.

## The owner's notes

Three answers to the questions that closed round 159, given in the assistant's words. They came after its record was finished, so they open this round.

1. What is built next: the four screens of the campaign that say nothing. An offer of marriage, a child's education, the choice of an heir after the death of the player's character, and the end of a campaign.
2. On the party screen a troop's upgrade path is forgotten when the cursor leaves its row, as a choice on a hero's row is (Q102).
3. In the brackets' row of the place where the party stands, "your party is here" takes the place of the direction and the way there (Q103).

Before the building, four more answers:

4. An offer of marriage has its two buttons as rows, reached with the arrows. Escape asks before it declines.
5. The two people of the offer are read one after the other, and H jumps between them. Not chosen: pairs of values side by side, as the screen has them.
6. Escape on a child's education goes back a page. On the first page it leaves without a choice, and the notice stays. Not chosen: the game's menu, as the game has it.
7. The army's panel on the map is built in this round. In an army Slash offers the notices and the army; in none it opens the notices, as before.

While it was built, a word that takes the place of the second half of the fourth:

8. Escape on an offer of marriage opens the pause menu and nothing else. Who wants to decline goes to the button "Decline". The question was whole and tested by then; it was taken out again.

## What the game does (read from its code and its screens' files, v1.5.7)

An offer of marriage:

- Its notice is gone as soon as the window opens, and nothing but an answer closes the window. The game's Enter accepts at once and its Escape declines at once, through two ways of their own in the window's view. The game says nothing of a refusal.
- An offer left unopened lapses after two days. After "Accept" the wedding comes as a story notice, or, where the two cannot marry yet, the game says that the ceremony is being prepared.
- A game saved from the pause menu over the window does not keep the offer: its notice left the list as it was opened, and a save holds no open window. The manual says so.
- The pause menu lies over the window and takes the keyboard. It closes at an Escape of its own, and the window has the keyboard again. Over a menu of the map the game asks a window for Escape twice in one frame, so the mod keeps the key from it until the next press.

A child's education:

- One view model shows the three pages and the summary. At the next page it clears its texts and sets them anew within one call, so the mod says the page as that frame ends.
- The third page always has one option. The game chooses it by itself and hides the list.
- An arrow marks what the choice of the page has raised, and on the summary what all of them have.
- Nothing is given to the child before "Done". An education that is left open is not lost: at the child's next age the game makes its choices by chance.

The choice of an heir:

- It comes only when the player's character dies and someone else of the clan is grown. Companions are no heirs. At a retirement the talk with the hermit asks for the heir instead. Without an heir the campaign ends.
- The heir chosen is marked at once, and the window follows in the game's next frame. So the mod goes by the mark.
- At a death at sea, of old age, in battle or by execution a story notice comes over the window, two frames after it.

The end of a campaign:

- It has three ways in: the character retires, the character dies without an heir, or the main story is won. The first two lead to the main menu, the third back to the map.
- 38 numbers in five categories, which the screen shows as pictures without a word.
- The place where a character can retire, the Retreat, is in no list of the brackets, and steering there with the arrow keys does not open it. So nobody can retire without the mouse.

The army's panel:

- It is on the screen whenever the player's party is in an army, beside the open map and under every menu of it. It takes no focus and has no key of the game's.
- Its numbers and its button are pictures; what each is stands in the tooltip. A click on a party opens a popup, and time stands still until that closes.
- A click on the bar of the cohesion opens the army's management, as the panel's button does, for the army's leader alone.

The keys:

- One press of Escape can be heard in two places of the game: in the screen's own view, and by the map that asks its views. A screen that gives Escape a meaning of its own names every place where the game hears it, and each is held by a patch.
- A press of Space that takes a window away does not also reach the map's time key. The order of a frame's steps cannot be read from the game's code, but the logs of rounds 156 and 157 show it: of the presses of Space that left a menu, four can be checked by a later line about time, and none of the four had started it.

## What was decided

The owner's answers stand in `docs/DECISIONS-KEYS.md` and `docs/DECISIONS.md`, each with [160]. The assistant's choices within them, all easy to undo:

- What came of a press is said by the row where the game says nothing: "Offer accepted.", "Offer declined.", "Left for later. Its notice stays on the map."
- On a child's education Enter before a choice says what the page asks for. F1 reads what the child has, and says "increased" where the screen shows an arrow.
- F1 on an offer of marriage names the two with their ages, and what the marriage brings.
- The heirs are one selector, under a word of the mod's own, "Heir". At the end of a campaign the category is one too, as the kingdom screen's lists are.
- In an army a menu's Slash opens the same short list as on the open map. What opens something from the army's panel closes the panel first; a dismissal from the army leaves it open.
- Where the mod's own work fails in every frame, the keys that it keeps from the game are not given back, since what they do there cannot be taken back. The backlog has it: the player should hear of it once.

Asked for later: four questions, Q104 to Q107.

## What was done

Four agents built the screens, each on a branch of its own, and a fifth reviewed the part beneath them. Their work was read whole before it was put together.

- A screen can declare what Escape does there: c38065bc. The review found nine things in it. Five are mended in 5fd72a99 and d881fa9b or went away with the question, three need no change, since the game does the same or a test and the log hold it, and one is in the backlog.
- Escape can open the game's menu over a screen, and the question is gone again: 5fd72a99. An Escape of the mod's is noted first in its frame, so nothing else pressed with it can lose it: d881fa9b.
- A row's answer is heard also where its screen goes with the press: 86317c93. The log has such an answer on one line: 9033555f.
- The brackets' row of the place where the party stands: d9382d41. The end of a campaign: 4cd8f335.
- A child's education: af002521, and its Escape a0eea083. The panel that F1 reads there and in character creation has one reader for both.
- A troop's upgrade path: 0ff6db99. An offer of marriage: 74fdd720. The choice of an heir: 4def40ab.
- On the way a fault was found: in three places the mod made the name of a skill or a trait out of the picture's id. So a hero's page, a troop's page and the clan's member panel said "Crafting 40" where the game says "Smithing", in English in every language. The name is the game's now, from one home: 13b4d830.
- The army's panel: 1168c264 makes a party's popup a class of its own, for the settlement's panel and this one, 098061f6 is the panel, eb43a7a5 what Slash opens in an army, and dd4454ca lets a party's page wait until the panel has closed.
- The code map had outgrown its limit. Its part for keys is a document of its own now, `docs/CODE-MAP-KEYS.md`: 4db0b0b8.

## What was verified, and how

Verified on the development machine:

- The whole suite, 7579 tests, none failed. The round began with 7344. Each of the round's commits was built and tested by itself, and passed.
- One of these runs failed at first, on one test that makes a git repository of its own: git saw none there. A program that clears empty folders out of the temp folder can do that: a new repository has only empty ones for its objects and its branches. Tried by hand it gives the same words, and the commit passed when it was checked again. It fits the failure of round 158 whose cause was not found, and the backlog says so: 31d70a22.
- Each new rule was seen failing first. 267 of them were then broken once on purpose, in scratch copies, and a test catches every one. Where a break went unseen at first, it showed a test that was missing, and that test is in now.
- When the parts were put together, five tests of two screens failed. Their helper noted Escape as an older line of the key table does, and no longer as the frame's first step. The helpers were mended in the commits that brought them; the mod's code was right.
- The three check starts of the build from 31d70a22 passed: the main menu, no warning, and the game closed by itself each time. The log says "The game's screens with an Escape of the mod's: 3 of 3 places are held."
- `tools/dev/unknown-screens.py`, which holds the mod's catalog against the game's own screens, no longer names any of the four screens or the army's panel. It counts 160 screens and marks, 60 of them unknown to the mod.
- The commits compared with each other: 15 runs of repeated lines, nearly all of them the set-up of test classes, and none that wants to become one.
- The privacy scan found nothing in what is pushed.

Not verified:

- Nothing of it has been heard in the game. No log at hand holds one of the four screens, or a session with an army. The field tests that ask for it are in the status.
- The console's command that ends the character's life, by which two field tests reach their screens, is read from the game's code and was not tried.
