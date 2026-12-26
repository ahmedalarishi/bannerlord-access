---
paths:
  - "tools/**"
---

# Rules for the tool scripts

`docs/BUILDING.md` and its parts say what each script does and how it is used. These are the rules for changing one, and for running them.

## Writing a script

- A PowerShell script holds nothing outside ASCII: Windows PowerShell reads a script without a byte order mark in the machine's own code page.
- No folder of one machine is written into a script. The game is found through `tools/Find-Bannerlord.ps1`, the way the setup program finds it.
- A script that holds backslashes or quotes is written as a file. Passed through a shell here-document, its backslashes are eaten.
- A script that edits files reads both kinds of line end, and checks every file it will change before it writes the first.
- The developer scripts in `tools/dev` take their paths as arguments and print their usage when started without any.
- A script that can write a file takes named parameters only: `[CmdletBinding(PositionalBinding = $false)]` above its `param`. A word that belongs to no parameter then stops the script. Without that line a plain word goes to the next parameter, perhaps the file to write to, and a misspelled switch is passed over.
- Its first statement is `$ErrorActionPreference = 'Stop'`, or a look that failed can read as a clean one.

## Running them

- Never cut a script's output short while it runs: `Select-Object -First` stops the script as soon as it has its lines. Collect the output first, then pick lines.
- Only two scripts write into the game's folder: `tools/deploy.ps1` puts the mod there, and `tools/run-bannerlord.ps1` keeps the game's copy of Harmony current. The deploy fails while the game runs.
- A check start goes through `tools/smoke-start.ps1`, which closes the game through its window. It names a folder of its own for the mod's log and reads it there, so a player's two logs stay as they are. It fails on a log that names a folder of the user's own or a sound device: `tools/log-privacy.ps1` looks. With `-PlayersLogFolder` the log goes where a player's does: copy the owner's two logs aside before that one.
- A session's tools may run inside a packaged app. Windows gives such an app a private copy of the app data folders, shared by every program it starts, the game of a check start too. A file written there is not where the owner looks, and it hides the owner's file of the same name from the tools. Documents, the program data folder and the temp folder are not copied.
- So nothing the owner also reads is kept under app data. A file of theirs that seems to be missing is looked for behind the copy: it lies in the local app data folder under `Packages`, in the app's own folder, under `LocalCache`.
- `tools/dev/break-on-purpose.py` works only in a scratch clone.

## Private things

- `tools/privacy-scan.ps1` runs before every push, and before a release with `-Built` over each of the release's two files, one run for each. Started with `powershell -File`, a list after a parameter is not read as a list. It reads and reports; it changes nothing. Its last line begins "Result:". Where it stops with an error instead, nothing was examined.
- Git also runs the scan by itself before every push, through `tools/hooks/pre-push`, over what the push sends. A push it refuses has a finding to tell the owner about, or a scan that did not run: never push past it, and never skip the hook.
- A finding is told to the owner before anything is done about it.
- A private value is never written into a file, a commit message, a test or a record. Say what kind of thing it is and where it stands.
- A scrub or any rewrite of the history happens in a scratch copy, with a backup of the original, and reaches the real repository only on the owner's word.

## Downloads

A file from elsewhere needs the owner's permission first, with its name, its source and its size. It is checked before it is loaded: its checksum, and what it needs from Windows.

Check word of this file: trowel.
