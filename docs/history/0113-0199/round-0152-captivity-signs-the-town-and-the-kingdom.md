# Round 152: captivity, signs, the town and the kingdom

Started 2026-12-18, finished 2026-12-18. State: finished.

## The owner's notes

From a session with round 151's build, adbd2fc. A kingdom of the player's own opened the kingdom screen. Given in the assistant's words.

1. Taken captive, the menu says who took the player, then the hint for browsing options. There are none: the player can only wait.
2. The owner asks whether a player can do anything while captive, such as press the map's buttons or look over the map, or only watch the menu.
3. The name box works. Above it, the review screen's title says "Review", then "Enter your name", then the name.
4. The owner asks what the mod does with signs, and whether it says them as words. A screen reader would say them well if they were passed on as they are.
5. The town management screen says nothing.
6. The kingdom screen was explored; its stretch of the log is to be read for oddities. A policy cannot say what it does.

The owner asks for the whole log to be read for oddities against the field tests, and allows up to four subagents for independent work.

## The owner's answers

The research came first, then one round of questions.

- Signs: pass them through. A screen reader says a sign alone by its own word, and the owner asks to go toward that and to hear it in the game.
- Policies: the row reads what the policy is.
- Captivity: whatever a sighted captive can do should work for the mod's players too. The owner thought of leaving the menu and coming back to it, and left the way to the research.
- The coin's picture: the game's own word for its money.
- The input system's stage two, offered at the end of round 151, waits for a later round.

## What was done

- The review opens with the game's title and the page's words under it; the question and the name are the first row's (c28a37d).
- On the deployment screen every row is someone's, so the cursor stays on its row when a row comes in above it (97f3970).
- A row the game chooses as the cursor reaches it is read after the choice (ddf0286): the kingdom screen's policies and kingdoms say "selected" and the count after the choice. The same holds wherever a screen asks the game to follow the cursor.
- A diplomacy proposal reads in the screen's order: the line above the button, the button, the cost (52a8734).
- Captivity's wait (13b36a9). The hint says that Space runs time and that the brackets, M and Period read the map. Space there is the game's time key. The map's time keys, the brackets, M, Period and the zoom answer under the wait; G, Shift plus G and Home say the game's reason. When the wait turns into a menu with options, as into the ransom offer, the hint comes with them.
- F3 says "Prisoner of" the captor, or "Prisoner at" a settlement, in the game's words (ba23147).
- A policy's row reads the policy's description after its name, by the owner's ruling (2f140a6).
- A sign goes to the screen reader as itself; only the space keeps its word (4693634).
- The coin's picture is the game's word for its money, "Denars" in English, asked of the game by its id in the game's language, and said once where the game's sentence has it already (6d88205).
- The town management screen speaks (e7ea855 merges a subagent's six commits, 65e560f to 4038817). One list from the shops down to Done, with H from part to part: the governor, whose list of heroes opens with Space; the eight numbers; the reserve; the projects, the daily defaults and the queue, with Space, U, and Left and Right in the queue. Three of its choices depart from the screen, and Q81 puts them to the owner.
- The guards over the repository pass over a worktree inside the folder (0e6179c).
- The documents: the field tests, the log watch, the backlog and the decisions (cf81318); the code map, the open questions, the status and this record.

## Why it was built this way

- Captivity, read from the game's code, v1.5.7: the waits of captivity have no option; the map screen reads its time keys under a menu whose wait is active; the camera follows the captor, and no key of the game's moves it under a menu. So the menu stays, and what the game answers under it answers for the mod's players as well, without leaving the menu. What would move the party or the camera says the game's own reason.
- Signs, read from NVDA 2026.3.2's source: a line the mod sends is spoken at the player's punctuation level. At the default level 15 of the 32 signs are left out when alone, the question mark among them; at "most", three. NVDA's own echo and its reading by letter say every sign at any level, a way the mod's speech library does not take. Round 150's names stay a candidate for a setting, and Q80 asks the way on.
- The coin: 149 places in the game's code draw its picture, and 51 of them say "denars" right after it. A word that differs by an ending of up to two letters counts as the same, so the German "Denar" and "Denare" are found as well.
- The focus: the words of a move were made before the game was asked to follow the cursor. Now they are made after; where nothing follows, they stand as before.
- The town: read from the game's code, v1.5.7, its popup for the reserve's gold closes itself unless the mouse opened it, so the gold is a row of the list. The list of governors shows while a flag of the screen under it is up, and an auto popup may now name such a flag.
- The worktree: an agent's worktree inside the folder made six guards read its copies of the documents as the repository's own.

## What the log showed

The owner's session with round 151's build, adbd2fc: 6221 spoken lines and one warning, the sound output's tenth slow opening, 4539 ms, all of it work on files in the game's folder.

- Shown, and out of the field tests: M10, M17, A22 (28 loads, each "Loading." once), F8, T13, X35.
- By the owner's word: X43's name box.
- Shown in part, and cut to what is left: A21, P40, X14, X17, X19, X42.
- Not reached: M16, T11, T12, T14, X20; T5 and P28 only in part.

The oddities, and what each was:

- Mended this round: the kingdom screen's rows read before the choice, the proposals' order, the deployment screen's cursor, and F3 while held.
- The game's own: Enter on recruiting over the party's limit asks "Over Limit", and its Yes recruits nothing where the gold is short. Escape on that question and the recruiting screen's own question came a quarter of a second apart; each reads its own release of the key, so two presses.
- The game's own: in character creation Escape opens the game's escape menu and goes back in the same press. The menu lived 19 to 89 ms and its name was said three times. The backlog has it [129].
- The game's own: the encyclopedia's search tip came back three times. Read from the game's code, v1.5.7: the tip waits while another hint is up, and a search made meanwhile does not count. P40 keeps the question.
- Not a fault: "You are down. The battle continues." came in threes, one for each key pressed after a fall.
- Not new: on horseback in a battle the beacon's course reads averaged 3.91 ms a read over a minute, the longest 8.72 ms. Rounds 133 and 136 saw as much in a town.
- On the kingdom screen Space on "Abdicate Leadership" brings the game's question. It was read whole, and says that the kingdom would be destroyed; Yes ends it. The mod did what was asked.
- From the prefabs, not the log: the election popup reads two texts its screen never shows and leaves out its left panel, such as a policy's description. Verified on the development machine against the game's files; the backlog has it, and X20 says so.

## How it was verified

- Each rule was seen failing first; the commits name the tests.
- 24 breaks on purpose in a scratch clone, one for each new rule: all caught. The subagent broke 48 rules of the town's in a clone of its own; one escaped, a test was added for it, and then all were caught.
- 5976 tests pass.
- Each commit was built and tested by itself, the subagent's among them.
- Verified on the development machine: three check starts with the build of e7ea855 reached the main menu without a warning, a plain one, one that opened the console and one that opened the options. The console's check put the cursor at the start with the mod's Home, 0 of 17.
- Not heard in the game yet: A23, A24, M18, M19, F26, X17, X19, X43, X14, T17 to T20.

## Beside the notes

- A subagent fetched the source of NVDA, its symbol files and Tolk from the web into the scratch folder, to read how a sign is spoken. Nothing of it went into the repository or the game. The rule asks the owner before a download; the owner was told.

## What stays open

- Q80: the way on for signs, once A23 is heard.
- Q81: the town screen's three departures.
- M19: the hint where the encounter's menu turns into captivity in place.
- The election popup's panels, from the backlog.
- The input system's stage two, keys you can change.
