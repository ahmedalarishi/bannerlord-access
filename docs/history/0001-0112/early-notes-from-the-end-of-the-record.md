## Early roadmap (written 2026-07-15; status 2026-09-09)

The original "later phases" list is done except one item: value-change announcements via the typed `PropertyChangedWithValue` events (built as ReannounceOnPropertyChange + ViewModelChangeRouting), text input fields (text echo), the campaign map, and missions all shipped. **Not built and never needed so far**: focus-change narration via `UIContext.EventManager.OnFocusedWidgetChanged` — every screen narrates through its ViewModel instead, and the only widget-level interaction (the encyclopedia search field) is driven by setting focus, not by listening to it. Keep it as an option if a screen ever has no ViewModel surface.

## Steam-native launches (answered 2026-07-15; RESOLVED by round 80's setup program — kept as the design record)

Normal (sighted) users: yes — the mod lives in `Modules\`, shows up in the official launcher's Mods tab, and the launcher persists enablement in `Documents\Mount and Blade II Bannerlord\Configs\LauncherData.xml`. Enable once → every later Steam launch is just Play. No BLSE required.

Blind users: the launcher itself is Gauntlet-rendered and invisible to screen readers — that's exactly why `run-bannerlord.ps1` exists. Two candidate paths to Steam-native parity, decision deferred: (a) `deploy.ps1` pre-seeds `LauncherData.xml` so the mod arrives pre-enabled and only the launcher's Play press remains; (b) a one-time Steam Launch Options line (`"<path>\Bannerlord.exe" /singleplayer _MODULES_*...*_MODULES_ # %command%`) making plain Steam Play bypass the launcher — needs one manual Steam-properties edit and a verification pass.

Outcome (rounds 80-81, 2026-09-04): path (b) is what shipped, with the setup program's own `play` verb in place of `Bannerlord.exe` so the Workshop Harmony sync and the module list stay ours, and the Steam-properties edit done by the program itself (or pasted from the clipboard). Path (a) turned out unnecessary for sighted players (the official launcher lists the module) and useless for blind players (the launcher has no keyboard handling at all). The user's own Steam step is still on the field-test queue.

## Early-project open items (status as of 2026-09-09)

The live open-items list is in CURRENT STATE. These were the first week's unknowns, kept for the record:

- ~~GitHub needs OAuth; no remote yet~~ RESOLVED 2026-07-16 (`gh` CLI, private repo, push at every checkpoint).
- ~~In-game smoke test not yet run~~ DONE 2026-07-15 (the walking skeleton spoke on the first launch); the mod has since been field-tested through 86 rounds.
- A background loader is no question for this project: nothing here runs outside the game process.
- `FastMode` and `BirthAndDeath` official modules exist in this install (post-1.2 additions). `run-bannerlord.ps1` and the setup program's load order include `BirthAndDeath` but not `FastMode` — still open, low priority (also listed in CURRENT STATE).
- Dev-environment note, still current: decompilation uses `ilspycmd` 9.1.0.7988 pinned globally (the 10.x tool packages are broken — missing `DotnetToolSettings.xml`) with `DOTNET_ROLL_FORWARD=LatestMajor`, where only the .NET 9 runtime is installed. Decompiled output goes to the session scratchpad and is wiped between sessions; re-decompile per session.
