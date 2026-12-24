# Round 166: what a slaughter tells, and the names on the clan screen

Started 2026-12-24. State: open. The owner has said that building goes on.

## What the owner answered

These are the answers to the three questions that round 165 ended with.

1. A slaughter says what it brought. That was Q128.
2. What a slaughter makes final, Q129. The question was asked again with an example: grain on the discard pile, then a hog slaughtered, then Escape.
   - They want to be warned of it.
   - They find it wrong that it works this way at all.
3. The clan screen's panel of a town or castle reads its names as the kingdom screen does, a heading and a row for each, with Period and Ctrl plus Period. That was Q127.
4. Nothing is built for now.

## What the game does at a slaughter

Read from the game's code, v1.5.7. Nobody has tried it in the game.

- What is moved on the inventory screen is only tried until Enter. Escape brings back the state that the game keeps as the start (`InventoryLogic.ResetLogic`).
- A slaughter makes the screen as it stands the new start (`InventoryLogic.SlaughterItem` calls `SetCurrentStateAsInitial`). Both sides are in it, and what the party wears. So what lies on the discard pile by then is lost, with Escape too.
- A click on the game's button does the same for a sighted player, and nothing on the screen says so.
- In a trade the game allows no slaughter once anything was moved (`InventoryLogic.CanSlaughterItem`). In the party's own inventory it does.

## What is asked before the building

Q129 stays open for its other half: whether the warning is enough, or whether U refuses while something is moved and not confirmed. The second would keep the order that the owner finds wrong from ever happening, and takes from the player something that the game allows.

What a slaughter brings, for the answer to come: 2 meat for a hog, 4 meat and 2 hides for a cow. The game works it out from the animal's speed (`HorseComponent.MeatCount`, `HideCount`).

## What came to light on the way

The privacy scan once ended after a second with "exit 0" and without a word, while its program ran on behind it, unheard. It was noticed because a scan always says something. Before the push of round 165 the scan was run again by itself, to its end, and it found nothing in what was sent.

- The likely cause: two scans had been started at once. After a commit each of them builds the scan's program anew, and the file was written in the very second in which the first scan started it. When a program's file is held at that moment, Windows PowerShell can start it in the background, does not wait for it, and keeps the exit code of the step before, the build's 0.
- Shown on the development machine, with a small program whose file something else held now and then. Of 120 starts 110 were waited for, 4 failed with an error, and 6 were not waited for, without a word.
- With whole scans in a scratch copy, two or three at once, it did not come again: of 54 scans 51 ran to their end, and 3 could not be built and said so.
- Until it is repaired, there is one scan at a time, and only its last line, "Result:", says that it ran. `.claude/rules/tools.md` says so now, and the repair is in `docs/BACKLOG.md`. It waits like everything else.

## Progress

- Built: slaughtering is switched off, by the owner's newer word. The warning was never the trouble, the process is. How it should go is Q129.
- Built: the privacy scan fails, and says so, where its program did not run to its end.
- Under way: the names on the clan screen, and Period there. A helper builds it, and it is not on `main` yet.
- Next: the clan screen joined, the whole tested, and the build for the game's folder.
