# What could be built: the code, its tests and its scripts

The part of `docs/BACKLOG.md` for work that a player does not hear. The smaller findings of two reviews stand here, and what came to them since.

The number in brackets is the round whose record has the details.

## Code, deferred from the review of round 112

- Two extractions from the coordinator: the search session and the popup mechanics.
- Fakes that are written again in many test files.
- A second assembly, so that the compiler keeps pure code and game-facing code apart.
- Grouping the descriptor's options.
- Interfaces and fakes for the adapters that have none.
- A pass through the history for explanations a player would want and that only the record holds.
- The setup program has no log service, and the guard over the catches does not read it. A few of its 29 catches keep silent on purpose, most with the reason beside them; four files, `Speech.cs`, `SteamClient.cs`, `Core/ModuleManifest.cs` and `Core/ReleaseFeed.cs` under `src/BannerlordAccess.Setup`, have some without one. [164]

## Code and tests, deferred from the review of round 169

`docs/CODE-REVIEW-ROUND-169.md` has the findings, and `docs/PLAN-ROUND-169.md` what is built of them. These are the smaller ones that no step of the plan takes up.

Tests:

- 21 types of the game besides the selector have more than one stand-in in the tests. [169]
- Four tests hold exact pieces of the code that chooses a thing's sound and a character's list, in three files. A harmless rename fails them, and a value that is worked out right and then not used passes them. Better, when that code is next touched: the choice in a pure class, with a test. [169]
- The guard for the code that works without the game is a pattern. A check by the runtime over all of that code would be a proof: every type is made ready to run, and none may ask for a library of the game's. Tried once: 1,077 types and 6,521 methods in 3.3 seconds. [169]
- `tools/log-privacy.ps1` asks Windows in three ways for the folders of the person at the computer. Where the folder for documents lies inside the person's own folder, no test notices when it stops asking for the first. [171]
- `tools/compare-commits.ps1` knows a file by the lines that name it in a change. So a binary file, a pure rename and an empty file that two commits change are not listed, and a name with a space is printed with a tab behind it. None of this has happened in this repository. [169]
- `tools/dev/stage-by-hunk.py`, which makes commits, is the one script of the folder without a test. [178]

Code:

- A row that is gone by the time it is asked is passed over at 17 places of `PanelRow.ToSource`, once for each thing that a list asks of a row. One function there would do, with 72 lines fewer. Tried in a scratch clone: it builds, and all tests of the narration and the input pass. It is a change of the source, so it goes through a branch of its own. [178]
- A sound that moves, stops or loops stands on the sound device's seam, and nothing in the mod calls it. Whether the warnings in a fight need a sound that moves is asked when step 5 of the sound plan is designed. If not, the three leave the seam and its stand-in, and stay on the device for the listening files. [169]
- 16 small members that nobody uses, or tests alone, among them the speech controller's `IsReady`, the quiz score's `Replays`, the registry's `overwrite`, and a log field that is written and never read. One more stands on a seam, `IsHeld` of the modal host, and only tests ask for it. [169]
- The five settings of the tabbed options' description keep their first value everywhere. They can be constants. [169]
- The clan screen's table of labels has one row since the money rows left, and a column that is always true. [169]
- The order panel's name stands as a text at one place of `src/BannerlordAccess/Hooks/SceneOrders.cs`, where the same file elsewhere uses the catalog's name for it. [169]
- The sound device borrows the speech library's class to load a library, against that class's own comment. [169]
- Four public names of the game stand as text where `nameof` would let the compiler hold them: two in `src/BannerlordAccess/Hooks/HarmonyPatches/GauntletLayerMoviePatches.cs` and two in `src/BannerlordAccess/Hooks/ClickRecord.cs`. [178]
- Five summaries stand above another member than the one they describe, all in the source. [169]
- F11 gets no answer while the sound output is opening for another part of the mod. The pins of step 3 found it, and no test holds it. The mend is a spoken line, which the owner hears first. [169]
- A line is cut off by another of the same frame in six places, which the pins of step 3 hold as the code has them: the map's first line by a time key's answer; the name of the screen that is back by a status key's answer; in the hearing quiz, "Left, then right." and a direction's name by a key's answer; and a screen's name by "Options closed." or by the notices' closing line, where Escape falls into the frame in which that screen comes. Each needs a key in the very frame of the other line. [169]
- A menu over the map is asked nine times a frame whether it shows a row. The pins of step 3 found it. [169]
- The check of a declaration at registration does not look into the declaration of its search, as it does into the others inside it. [169]
- The guard for the engine's sentences reads the files of the engine's central class. The navigator of grids holds one sentence of its own, "Nothing to do here." [169]
- Both checks at a check start write into the log whether the engine was paused, and nothing judges those lines. [169]

The check start and the developer scripts:

- Six ways a check start can fail are held by no test: no new session begins in the log; the game ends before the main menu, or the time runs out; the question about safe mode; a game that runs already; the wait for a tour's end; and a sound device's name found through the sound library's own log. And nobody reads how the game's own process ended. [169]
- A check start does not look whether Steam runs. Without Steam the game stood still before it loaded a module, and the script ended it by force after its wait. A refusal before the start would spare that. Whether a start by hand also stands still without Steam is not known. [169]
- A check start closes the first program that bears the game's name. It refuses to begin while one runs, so that program is its own, unless a second game is started while the check runs. Holding the process that the start saw come up would close that gap. Not built: no test without the game can hold it. [169]
- The check start's script looks for NOT outside double quotes, and so leans on the mod writing that word before a line's first quote. Every such line of the three checks does, by reading, and no test ties the two. [169]
- The tests that read logs run the whole of `tools/smoke-start.ps1`. Only its own conditions and the stand-ins beside it keep a process command of a later hand from running in a test. A look through the script's commands before it runs, as `CloseBannerlordScriptTests` has for its file, would hold that. [169]
- The guard for comments reads `src` alone. The tests and the tools have comments that tell history as well, and no list holds them. [169]
- A silent helper that sets `EnterPressesMainRow` is refused with `HasMainRow` named as well: the refusal asks the getter, and not what was written. Only a developer reads it, and a test pins it. [169]
- `Hooks/OrderPanelNarrator.cs` speaks the one word "Back." where it is written. The count of sentences in the code that needs the game does not see a single word. [169]
- The tests have three readers of C# code, and the pattern for the log's calls stands twice: `EveryCatchLogsTests`, `FoldersInOrderTests` and `GameFacingText`. One would do. [169]
