# Round 166: what a slaughter tells, and the names on the clan screen

Started and finished 2026-12-24. State: finished.

## What the owner answered

These are the answers to the three questions that round 165 ended with, and what followed them.

1. A slaughter says what it brought. That was Q128.
2. What a slaughter makes final, Q129. The question was asked again with an example: grain on the discard pile, then a hog slaughtered, then Escape. They wanted a warning, and found it wrong that it works this way at all.
   - Asked once more in the dialog of round 167, whether a warning is enough: the warning was never their trouble, the process is. Slaughtering is switched off until it is clear how it should go.
3. The clan screen's panel of a town or castle reads its names as the kingdom screen does, a heading and a row for each, with Period and Ctrl plus Period. That was Q127.
4. Nothing was to be built before they had tested. The dialog of round 167 lifted that: all that waited is built now.

## What the game does at a slaughter

Read from the game's code, v1.5.7. Nobody has tried it in the game.

- What is moved on the inventory screen is only tried until Enter. Escape brings back the state that the game keeps as the start (`InventoryLogic.ResetLogic`).
- A slaughter makes the screen as it stands the new start (`InventoryLogic.SlaughterItem` calls `SetCurrentStateAsInitial`). Both sides are in it, and what the party wears. So what lies on the discard pile by then is lost, with Escape too.
- A click on the game's button does the same for a sighted player, and nothing on the screen says so.
- In a trade the game allows no slaughter once anything was moved (`InventoryLogic.CanSlaughterItem`). In the party's own inventory it does.
- What a slaughter brings the game works out from the animal's speed: 2 meat for a hog, 4 meat and 2 hides for a cow (`HorseComponent.MeatCount`, `HideCount`).

What follows for Q129: Enter makes everything final in any case. A slaughter that waits for Enter would make nothing final too early.

## What was done

1. Slaughtering is off. U on an animal answers as on goods, "Hog cannot be equipped.", and nothing is slaughtered: 7b875650. The code stays, with its tests. A line in settings.txt switches it on by hand, for the day when the way is found. What a slaughter brings was not built: it waits with the rest.
2. The clan screen, built by a helper:
   - The names of a fief's people and villages are a heading and a row for each: ec251188.
   - Period reads on every row what the mouse shows there, and Ctrl plus Period opens the page where there is one: 8e2a1401. The fief that a member governs has a row of its own, since its link opens another page than the member's: 5869aae1.
   - A fault of the mod's own came to light. After an order, such as a new governor, the game makes all entries of that screen anew, and an open panel went on reading the entry that was thrown away. It stays with its entry now: ec0fffb0.
3. The privacy scan can no longer end unheard: 1135526c.

## What the scan's silence was

It once ended after a second with "exit 0" and without a word, while its program ran on behind it. It was noticed because a scan always says something. Before the push of round 165 it was run again by itself, to its end, and found nothing in what was sent.

- The likely cause: two scans had been started at once. After a commit each of them builds the scan's program anew, and the file was written in the very second in which the first scan started it. When a program's file is held at that moment, Windows PowerShell can start it in the background, does not wait for it, and keeps the exit code of the step before, the build's 0.
- Shown on the development machine, with a small program whose file something else held now and then. Of 120 starts 110 were waited for, 4 failed with an error, and 6 were not waited for, without a word.
- The repair: the scripts build and start the program one at a time, across every scan on the machine, and forget the build's exit code first. A program that left none behind did not run to its end as far as the script can tell. The script then fails and says so.
- With whole scans in a scratch copy, two or three at once: before the repair 3 of 54 could not be built, and said so. After it 24 of 24 ran to their end, three at a time.

## What was verified, and how

Verified on the development machine:

- The whole suite, 8475 tests, none failed, together with round 167. Each commit was built and tested by itself, and passed.
- Each change was seen failing first. Then the rules were broken on purpose in scratch copies: 69 for the clan screen, 3 for the slaughter and 5 for the scan. Three of them no test noticed at first, and each has a test now.
- The commits compared with each other: 20 files were changed by more than one of them, as the work grew, and no run of lines stands twice. The check starts and the privacy scan are in round 167's record: both rounds were joined and checked together.

Not verified: none of it has been heard in the game. The tests run over stand-ins for the game's screens, which are held to the game's types by name.

- No log shows an order on the clan screen that went through. That an open panel read the entry which the game had thrown away is read from the game's code, v1.5.7, and held by tests.
- What the layout of War Sails adds to a party's panel was not read.

## What is left open

- Q129: how a slaughter should go. It is put to the owner as this round and the next one end, with the example of the grain and the hog.
- Q133 is new. No layout of the clan screen draws the rows under "Finance", which the mod has read there since its first rounds. They stay as they are until the owner has said.
- What was seen on the clan screen and not built is in `docs/BACKLOG-SCREENS.md`.
