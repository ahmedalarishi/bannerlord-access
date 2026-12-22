# Round 155: the answers of rounds 153 and 154

Started 2026-12-20, finished 2026-12-22. State: finished.

## The owner's notes

The owner's answers to Q82 to Q96, put at the end of round 153, given in the assistant's words.

- Q82: asked first what O and Ctrl plus O do. With that told, the mod is to keep Ctrl plus O from the game in a scene; a plain O stays the game's taunt wheel.
- Q84: asked for an example first. A menu that changes in place says, after its text, only the keys that changed, such as "Tab chooses Back to town center." in a keep.
- Q85: Escape calls a barter off in a scene too, as on the map.
- Q86: to be decided from play.
- Q87: a warehouse row that the game cannot move says the game's words on its grey arrow as its reason.
- Q88: such a row leaves out the count and the price, as the screen does.
- Q89: Space on a perk that cannot be chosen, or on an attribute with no point to give, says the short name and the state.
- Q92: an idea of the owner's: where moving to a row selects it, the list might better be a slider.
- Q93, Q94, Q95 and Q96: kept as built.
- Q83, Q90 and Q91: to be gone through one by one. That was done in round 158's dialogs:
  - Q83, the election popup: five of its seven choices stay as they are. The opening also says your influence, and Period on an option reads the option again.
  - Q90: Space on a skill whose focus cannot rise says the skill and the reason.
  - Q91: a held arrow that empties a row says all that the hold moved.
- The building waits for a new round, by the owner's word.

## What was done

- Q82: Ctrl plus O is the mod's alone in a scene, and a plain O stays the game's. The manual said that O makes the character cheer and that Ctrl plus O fires the cheer too; the game's code of v1.5.7 does neither, and the manual's line is right now. 647dcfb.
- Q85: why Escape failed was read from the game's code and seen five times in an older log. In a scene the talk's layer is switched off under the barter and still counts as the one with the keyboard, so the scene hears Escape first and opens the pause menu, before the barter looks at the key. The scene's Escape is held back while a barter is open, and the barter's own one acts in the same frame. 17dc13d.
- Q84: a menu's hint is made of one sentence for each key, and after a change in place only the sentences the player has not heard follow the new text. 73a146a.
- Q87 and Q88: a trade row that cannot move is the item's name and the game's reason. The game's file shows that such a row has no arrow at all: the words are the hint the game keeps for it, and shows on a worn item. 1759b17.
- Q89: Space on a perk that cannot be chosen says its name and its state, and on an attribute with no point to give its name and its value. 81edc1d.
- Q91: a row can declare how many it holds. The engine reads that before and after each step and adds up while the key is down. The one list that declares it serves the trade, the loot, the stash, the warehouse and the inventory with its discard pile. b4af228.
- Q90: one function answers for all that Space cannot do on the character sheet, for a skill, a perk and an attribute: the short name first, then the reason or the state. bb5b1ec.
- Q83 and Q92 are built with round 158, in the election popup and as the kingdom screen's selectors. Its record has their commits.

## What was verified, and how

Verified on the development machine:

- Each new test failed before the code, and the whole suite ran before each commit.
- Breaks on purpose in scratch copies, each rule broken alone: 44, each caught. Three of them are round 158's, on the deployment screen's shares.

Not verified:

- Nothing of it has been heard in the game: S40, S41, T9, T21, T22, P41 and P42 await the owner.
