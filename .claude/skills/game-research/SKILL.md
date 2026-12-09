---
name: game-research
description: Find out what Bannerlord itself does, from its own decompiled code and its data files, and where they leave a question from a look at its screen, before any code of the mod relies on it. Use before using a member, a method, a key or a rule of the game, when a field report points at the game, and after a game update.
---

# Researching the game's own code

Never assume what the game does. Comparisons with other games give a shape, not this game's names. A fact about the game is read from the game, and written down with the version it was read on.

## Where things are

- The game's folder is named in PowerShell by `. tools\Find-Bannerlord.ps1; Find-BannerlordFolder`. Started by itself, `tools/Find-Bannerlord.ps1` prints nothing. Its managed libraries are in `bin\Win64_Shipping_Client` and in each module's `bin` folder under `Modules`.
- Screens are described twice. The view model says what could be shown. The prefab, an XML file under a module's `GUI\Prefabs`, says what is shown, and which commands a widget is wired to. Read both.
- Texts are in each module's `ModuleData` as XML, and translated under `ModuleData\Languages`.
- Scenes and their spots are XML too: `scene.xscene` files and the prefab files under `Modules`.

## How to read the code

1. Decompile with `ilspycmd` into the session's scratch folder, never into the repository: `ilspycmd -p -o <scratch folder> <library>`. Where only a newer .NET runtime is installed, set `DOTNET_ROLL_FORWARD=LatestMajor` first.
2. Search the output for the type or the text. To find who reads a key or a text, search the libraries themselves as two-byte text: a compiled text literal is UTF-16, and a plain search finds only declarations.
3. Read the whole method, and the ones that call it. A method's name does not say what it does, and a flag means what the code that sets it means.
4. Private members count: reflection reaches them, and a subclass does not inherit a base class's private field through a plain lookup.

## What to bring back

- The exact names, with their types, and whether each is a property, a field or a method.
- The order in which the game does things, where the order matters: who sets a flag, and when.
- The game's version. A fact about the game's keys goes into `docs/KEYS.md` with it.
- What could not be verified, said plainly.

## Looking at the game itself

Computer use, through the desktop app, is an accepted way to look at the game where it is needed: where the code and the log leave a question about what the screen shows. The owner's example: screenshots of a fight while the combat design is improved, to see what goes on and to find ideas. Others: what a screen shows against what the mod says; a dialog that stops a check start.

- Use it where it is needed, not by habit.
- The owner approves each application through the tool's own request.
- A screenshot never goes into the repository. What it showed is written in words.
- It cannot hear. What a screen reader says is asked, or read in the log.
- A save of the owner's is loaded only by their word.

## Traps

- A checker has to find a planted hit before its clean result is trusted.
- What lies in a folder is not what runs: a library in the game's folder may never be loaded. Ask the running code where it matters.
- The decompiled output is the game's code. It stays in the scratch folder, and none of it is copied into the repository beyond the names the mod has to use.
