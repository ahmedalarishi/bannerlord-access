# The plan of the new way through our screens

You approved it on 2027-01-01. Each build says where it stands.

Round 179. "You" is the owner, and "I" is the session that builds it.

## The point

- You want Darkvision's way in full, and our old keys and habits are no reason to keep anything.
- It follows one rule. Where Darkvision has a screen or a key like ours, I take its behavior as it is. Where it has none, I choose what fits its way. A better idea of mine comes to you only after you have heard theirs.
- Scenes, fights, board games and moving over the map are not screens. They stay as they are.

## How the keys are kept from the game

What Darkvision does:

- Its game has one switch that silences all of the game's own keys. The mod takes that switch as the game starts, and keeps it.
- From then on the mod does itself what those keys did, through the game's own functions: it opens and closes the windows, and it saves.
- Every key has one owner. What is in front comes first, and a question lets nothing through to what is behind it.
- While you type into a field, the mod stands back.
- Ctrl plus Shift plus A gives the keys back to the game, and takes them again.

What we do:

- In Bannerlord every key that a screen asks for comes through one place. Our filter has stood there since round 148. Until now it held back single keys. From now on it holds back all of them while a screen, a menu or a question is in front.
- So no key acts twice, and no letter closes a screen any more. What the game has to hear, such as the Escape that closes a screen, the mod lets through.
- If an update of the game ever shuts the filter out, the mod takes the keyboard the way its own options do, with an empty layer in front. I try that in the first build. If that fails too, the mod says so, and you can read the screens but not act on them through it.
- In a scene, in a fight and on the map you walk and ride with the game's own keys. There both have keys, as today. Darkvision's game has no walking by keys.

## What a screen is like then

1. **It has parts.** Tab goes to the next one, Shift plus Tab to the one before, round and round. First comes who it is about, then the tabs, then the lists, then the details of what you chose, and last the screen's own buttons, such as Done.
2. **Each part keeps your row** while the screen is open. If the thing you stood on is gone, you stand on the next one. A screen that was closed begins afresh.
3. **You hear what is new.** As you come into a part, its name. Then the row, always in the same order: its name, its kind, such as "button", its value, "selected" or "disabled", and its place.
4. **No keys are told.** All of them are on the Controls tab and in the guide.
5. **Enter does what the row is there for.** Then you hear the row as it is now, or the one you landed on.
6. **Backspace opens a small list** of everything else that the row offers.
7. **Space opens the details as a page.** You walk it line by line and follow its links. Escape brings you back to your row.
8. **Letters find a row.** Type "gr", and you stand on Grain. Up and Down then go through what fits. Escape says "Search cleared".
9. **A question begins on its text.** Tab goes to Yes, and once more to No. Escape is No.
10. **A conversation is one list**: everything that was said, the line that is being said, and your answers below it.
11. **On the map Tab takes you into its panels**: the notices, your army, your numbers, and a button for each screen. Behind the last one, or with Escape, you are on the map again.
12. **In a town Tab goes from the menu** to the people, the parties, the town's numbers and the map. "Leave" is a row of the menu.
13. **How much is said is yours to choose**, piece by piece, and for each kind of row.

## The keys on a screen

- Up and Down: from row to row. Home and End: the first and the last row of the part. Ctrl with Up and Down: from heading to heading.
- Left and Right: change a value, open and close a group, or go along the numbers of a row.
- Enter: one. Shift plus Enter: five. Ctrl plus Enter: the whole stack. The last two are the game's own, with the mouse.
- Space and F1: the details. While you search, Space belongs to the words, and F1 is left.
- Backspace: what else the row offers. Delete: takes away, such as a save or a notice. Backslash: picks a thing up and puts it down, such as a weapon into the slot you want.
- Escape: one step back, out of the search, the page or the screen.
- Ctrl with a letter: what that letter does in the game. So Ctrl plus I opens the inventory, also from another screen, and Ctrl with Q and E turns the tabs.
- Ctrl plus Shift plus A: gives the keys to the game and takes them again.
- H, U, Period, Slash, Ctrl plus Space and Ctrl plus M have nothing left to do on a screen.

## A trade as an example

1. It opens: "Trade. Goods of Poros, Filters, list, All, radio button, selected, 1 of 6".
2. Down: "Grain, item, 40, 12 denars". Enter buys one: "Grain, 39".
3. Type "horse", and you stand on the first thing with that word. Down goes to the next one.
4. Tab: your items. Tab: what Bryn wears. Tab: the deal.
5. From the first part Shift plus Tab goes straight there: "The deal, list, You will pay 12 denars, 1 of 3". Down: "Done, button". Enter ends the trade. Before that nothing is bought.

## What Bannerlord has and Darkvision does not

My choice, which you can overrule:

- The reason stays right behind "disabled".
- The number of an answer, 1 to 9, still chooses it. In a menu where time runs, 1, 2 and 3 still steer it.
- In a barter you still hear whether they would accept, and you can type the gold.
- Darkvision plays its game's small sound at each step. Bannerlord has one for hardly any row, so there is none.
- In Chinese, Japanese and Korean letters find nothing. All the rest works there.

## The steps: five builds

- I build on a branch of its own. It begins with the build that lies in your game now, so that build's open check of every key (A44) comes with the first one.
- You play with each build, with a short list of what to try. With your changes in it, it then goes into `main`. That makes five sessions. I build the next one meanwhile.
- None of the open field tests on screens has to be done before. 139 of the 301 name a key that changes. Each build rewrites those of its screens.

### Build 1. Every screen at once

State: not begun.

- The keyboard, the engine, the keys, the speech and the parts, on every screen, menu and question.
- Two screens are laid out in full, as the pattern for the others: a trade with the inventory, and the clan. Your four answers of round 168 go in with the trade.
- Inside, it goes in small steps, each tested by itself. First the engine under today's lines, where every line has to stay the same. Then the keyboard, the keys, the speech, the parts.
- It is the largest of the five, so this one takes the longest until you hear it.

### Build 2. Where you move things

State: not begun.

A barter, your party with its popups, recruiting, choosing troops, an army, a vote, a fief to give.

### Build 3. Where you look things up

State: not begun.

The kingdom, your character, the quests, the encyclopedia, the smithy, the saved games, the options, and a new character with its looks.

### Build 4. The map and the talks

State: not begun.

The panels of the map, the menu of a town with all that stands beside it, the notices, events on the road, and conversations with what was said before.

### Build 5. The rest of its ways

State: not begun.

How much is said. A screen that nobody described yet, read as it stands. "Reset" for each tab of the mod's options, and one tab for everything that goes beyond the screen.

After that comes placing the troops, with the model you named: a point that you move over the field, and one key that sends the troops there. `docs/DEPLOYMENT.md` has it.

## What can go wrong, and what holds it

- **The mod stops while it has the keyboard.** The game then has its keys again after three frames, and you hear which part failed.
- **A screen is silent, or you cannot get out.** A test goes over every screen. It has a name, a row and a way out, and whatever the game's keys do there can be done in the new way.
- **Something that you hear today is gone.** The order of every line changes. So the comparison before and after looks for what is in it: every name, every number and every reason has to be there still.
- **You lose your place, or the game is not told where you are.** Each has its test before the engine goes in.
- **A command of your screen reader types into the search.** While Insert or Caps Lock is held, a letter finds nothing.

## Your earlier rulings

- What you ruled on keys, order and wording of the screens gives way wherever Darkvision does it another way. I mark each in the decisions.
- One of these was a safeguard: Escape, Shift and Ctrl were never kept from the game. On a screen Escape and Ctrl now are, where the mod needs it. The three frames above and Ctrl plus Shift plus A are the ways back.
- What you ruled on sounds, scenes, fights and the map itself stays.

## Whose engine it is

- It is in Darkvision and in Grimdark, both under the zlib license. I take it from these two.
- Darkvision has its core from a third mod, Tanglebeep, by permission. That one names no license, in no file and in no commit. Its maker is Grimdark's too, and there the same core stands under its license. The files were held against each other, method by method. What is not in Grimdark, which is little, I write myself.
- Tanglebeep's own files say that they come from Factorio Access. Those files there are by the same maker, under the MIT license.
- Its typed search was written for the Oxygen Not Included mod, by the maker of the Civilization V one. That is under the MIT license too.
- The notices stay, and a changed version says that it was changed. `THIRD-PARTY-NOTICES.md`, a release's license folder and the credits in `README.md` will name them.

## What I tried, and what I did not

In a scratch copy, on the development machine:

- The engine builds inside our mod without a change, and its own 54 tests pass.
- Our cursor ran on its moves and its memory of places, with all of today's screens. 9,399 of 9,406 tests passed. None of the other seven is about a spoken line.
- The clan in five parts worked: Tab went round, and each part kept its row.
- Not tried: the whole keyboard in the mod's hand, the letters, the pages of details, and the engine's own way of speaking. Nothing was tried in the game.

## Where the work lies, and how it is checked

- The engine gets a folder of its own, `Graph`, under `src/BannerlordAccess/Narration`, and takes the place of `ListNavigator.cs` there. What a screen shows stays declared in `KnownScreens.<Family>.cs`. Its parts are declared there too.
- The keyboard: `FilteredInputManager.cs` under `Abstractions/Adapters`, with `KeyClaims.cs` and `KeyModes.cs` under `Services`. The second way is the layer of `Hooks/GameModalHost.cs`. The keys are in the catalog, `Services/KeyActions.cs` and `ScreenActions.cs`.
- Round 169's steps 6 and 7 and the first half of its step 10 are built first, inside build 1: one failing part does not take the others with it, looking changes nothing, and a clash of keys is logged. Its cuts of the clan's and the character page's code come right before these two screens.
- Every rule is seen failing first, and each new one is broken once on purpose. Each commit is built and tested by itself. `tools/dev/compare-speech.py` compares what is said. The three checks run before each push.
- The critical reviewer reads how each build is to be made before I begin it, and the code before it comes to you. How build 1 is to be made it has read already, and `docs/SCREEN-ENGINE.md` answers its points.
- Each build is started once in your game with `tools/deploy-and-start.ps1`. It counts as verified only when you say so or a log of yours shows it.
- The building begins in a fresh session, with all it needs in the repository.
