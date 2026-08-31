# Bannerlord Access — Project Instructions

Working title: **Bannerlord Access**. A screen-reader accessibility mod for Mount & Blade II: Bannerlord (Windows/Steam first), aiming for full playability for blind and low-vision players.

This file is the ground truth for the project: the user's own operating principles, everything verified from research so far, the architecture decisions made, and what's next. Read this in full before doing any work on the project — it exists specifically so context carries over between sessions and surfaces (Cowork, Claude Code, future contributors).

## Who's building this and how they want to work

The user wants Claude to operate with rigorous, modern engineering practice, not quick hacks. Stated principles, verbatim intent preserved:

- **Red-green TDD.** Write a failing test first, then make it pass.
- **Don't cheat, just fix.** No papering over a problem to make a test or symptom go away — find and fix the actual cause.
- **Test before.** Prove behavior with a test before considering something done.
- **Scan all, then judge.** Look at the whole picture (existing code, docs, prior art) before making a call, not just the nearest fragment.
- **Fix the core, not the symptoms.** Root-cause fixes over local patches.
- **Never assume — verify.** Don't guess API behavior, file locations, or product features; check the real source (decompiled game code, official docs, the actual install) before relying on it.
- **DRY and SOLID.** Standard software engineering discipline applies throughout.

The user has explicitly flagged that screen-reader-accessibility game modding is a niche with little pre-2026 prior art to lean on, so solutions here won't always be obvious by analogy to mainstream modding guides — extra diligence in verifying rather than assuming is warranted specifically for this project.

Working style: the user will move through **task, context, reference, evaluation, and iteration** steps across the conversation. Treat each new message as potentially advancing that cycle, not as a one-off request.

Communication preference: concise and direct, minimal unnecessary explanation.

## What the goal actually is

Full screen-reader accessibility for Mount & Blade II: Bannerlord, starting on Windows through Steam. The user wants the mod's architecture to be dynamic, easily adaptable, scalable, and maintainable — explicitly *not* a pile of per-screen special cases. This requirement drove the single biggest architectural decision in the project so far (see "The core architectural bet" below).

## Research: what the two closest reference projects taught us

Two existing accessibility mods for other games were studied in depth before any design work started, at the user's request, because one of them was cited by the user as direct inspiration.

### Civ V Access (github.com/rashadnaqeeb/Civ-V-Access)

Lua-based accessibility mod for Civilization V, injected into the game's engine via a custom Tolk proxy DLL. The user specifically asked us to look at how it handles supporting multiple game variants (vanilla, Vox Populi "VP", "LekMod"), because they wanted to avoid repeating that pattern.

**Confirmed finding:** Civ V Access's own `CLAUDE.md` documents that each variant needs a **separately compiled, forked engine DLL** — different toolchains even (VC9 for vanilla/LekMod, clang for VP) — plus its own deploy script, re-sync script, and modpack-bake step. They mitigated duplication at the *logic* layer with an "EngineData seam": every engine-divergent read routes through one module (`CivVAccess_EngineData.lua`) as a named intent, gated by runtime capability probes (`Game.IsCustomModOption("BALANCE_VP")`, `forkPresent()`) rather than hardcoded per-variant branches. But they could not avoid duplicating the *binaries*, because Civ V's engine is native C++ and each variant really is a different compiled DLL.

**Code-style rules worth adopting wholesale** (documented in their `CLAUDE.md` under "Project Rules" and "Code Style"):
- All speech goes through one central announcement pipeline — never call the TTS output function directly from feature code.
- All logging goes through one central log wrapper — never bare `print`/`Debug`.
- All user-facing text goes through a central text/localization lookup — never call the raw localization API directly, and never inline inline string literals for anything that gets spoken.
- **Never cache game state.** Always re-query the game live. For a blind player who trusts speech absolutely, stale data is worse than no data.
- **No silent failures.** Every error-handling branch (`pcall`-equivalent, catch block) must log with enough context to locate the failure. A logged failure is actionable; a silent one is invisible.
- Concise announcements: strip fluff, never strip information; put the distinguishing word first ("grass"/"desert", not "plot grass"/"plot desert"); no positional counts, no redundant "you are now in..." framing, no type suffixes when obvious; avoid em dash (screen readers announce it as "dash," breaking speech flow).

### Terraria Access (github.com/ChipsAhoiMcCoy/TerrariaAccess)

C#/.NET tModLoader mod — the closer analog to our own stack (same language, same "hook into someone else's game loop and narrate it" problem). Also Tolk-based.

**Architecture** (from their own `Claude.md`): a **Services** layer (`ScreenReaderService`, `SpeechController`, `TolkSpeechProvider`, `SpatialAudioPanner` — no game-screen knowledge), a **Systems** layer (one narrator class per screen/feature, but built on shared `NarrationScheduler`, `TextSanitizer`, and a centralized `ReflectionCache` rather than reimplementing rate-limiting/formatting/reflection per narrator), and an **Abstractions/Adapters** layer specifically so game APIs can be swapped for test doubles (e.g. `ITerrariaLocalization`/`TerrariaLocalizationAdapter`). Large systems are split into partial classes by concern. They use a handler/registry pattern (`IMenuNarrationHandler` + `MenuNarrationHandlerRegistry`) for extensible menu-state handling, and a state-machine pattern for things like the mod-config narrator.

**The background loader question the user raised, resolved:** the user asked whether it is avoidable that something runs in the background while navigating menus, with Terraria Access as the example and Civ V Access as the contrast. We checked Terraria Access's own bundled documentation and `Claude.md` directly rather than guessing. What they call "Virtual Controller Keyboard Controls" is **in-process C# code inside the mod itself** (`DpadVirtualizationSystem`, `VirtualStickService`, `VirtualTriggerService`) — there is no ViGEm/vJoy dependency, no separate `.exe` staying resident, documented anywhere in their install instructions or architecture notes. It exists because Terraria's assisted interactions (Smart Cursor, several menu flows) were originally built gamepad-only, so the mod has to simulate gamepad signals from keystrokes, in-process, to reach those code paths.

**Why this shouldn't recur for us:** Bannerlord's menus were built keyboard/mouse-first, with controller support added later (the opposite history from Terraria). Combined with Gauntlet's MVVM layer (see below), we should not need any gamepad-emulation layer — in-process or external — to reach Bannerlord's own UI focus system. This needs confirming once we're actually inspecting decompiled ViewModel/Widget navigation code, per "never assume."

### Tolk (github.com/dkager/tolk)

Screen-reader abstraction library (NVDA, JAWS, Window-Eyes, SuperNova, System Access, ZoomText, SAPI fallback), used by both reference projects. A C# wrapper already exists, so unlike Civ V Access (which had to inject Tolk into a sandboxed Lua state via a custom C proxy DLL), a native .NET Bannerlord mod can call Tolk directly — no proxy layer needed.

## The core architectural bet

Bannerlord's Gauntlet UI framework is **MVVM**: every screen's `ViewModel` exposes `[DataSourceProperty]` members and fires `PropertyChanged`. Neither reference project had this — Terraria has no ViewModel layer and has to hook raw `Main.DrawMenu` calls; Civ V Access hooks raw `ContextPtr`/`Events` callbacks per screen. Because Bannerlord already has structured, semantic state-change events, we can build **one generic `ViewModelNarrationAdapter`** that subscribes to `PropertyChanged` and is driven by a declarative per-screen `ScreenDescriptor` (property → announcement template, ordering, verbosity rules), registered in a `ScreenDescriptorRegistry`. New screens become a small data-driven registration, not a new hand-written hook per screen.

This is the direct answer to the user's requirement that everything be dynamic, the UI above all, and it's the single biggest lever the project has for avoiding Civ V Access's per-variant duplication problem — a bug in how, say, sliders announce gets fixed once, in the adapter, not once per screen.

**The variant/mod-compatibility seam, adapted for our stack:** Bannerlord mods are managed .NET assemblies loaded and patched at runtime via Harmony, not separately compiled engine forks — there is no VC9-vs-clang toolchain split waiting for us. So we can adopt Civ V Access's "one named-intent seam, gated by runtime capability probes" idea via a single `IGameDataProvider` interface — the only place in the codebase that ever asks "is this total-conversion mod / DLC feature present" (via reflection/type checks) — **without** the binary-fork cost that made it only a partial win for them. One assembly, one build, runtime feature-detection.

## Proposed project structure

```
BannerlordAccess/
  SubModule.cs                     — entry point (MBSubModuleBase), wires services on load
  SubModule.xml                    — module manifest; DependedModules: Bannerlord.Harmony, Bannerlord.UIExtenderEx

  Services/                        — singletons, no game-screen knowledge
    ScreenReaderService.cs         — central speech API; all narration goes through here, never Tolk directly
    SpeechController.cs            — queuing, interrupt/priority rules
    TolkSpeechProvider.cs          — thin wrapper around Tolk.dll
    SpatialAudioService.cs         — optional stereo/pitch cues (battlefield awareness)
    LogService.cs                  — central log wrapper; every catch logs through this, never bare Debug output

  Narration/                       — the generic engine, not per-screen code
    ViewModelNarrationAdapter.cs   — subscribes to any ViewModel's PropertyChanged, driven by a registered ScreenDescriptor
    ScreenDescriptor.cs            — declarative: property -> announcement template, ordering, verbosity rules
    ScreenDescriptorRegistry.cs    — ViewModel type -> ScreenDescriptor (new screens = new registration, not new hook)
    NarrationScheduler.cs          — rate limiting, dedup, category priority
    TextSanitizer.cs               — strips markup/formatting before speech

  Hooks/                           — the only place Harmony patches live
    CampaignEventHooks.cs          — thin CampaignBehaviorBase subclass(es), routes CampaignEvents.On* into Services
    MissionEventHooks.cs           — thin MissionBehavior subclass(es) for battle-mode events
    HarmonyPatches/                — narrowly scoped patches only where MVVM/event hooks don't reach

  Abstractions/                    — interfaces over anything read from the game or a variant/mod
    IGameDataProvider.cs           — the "seam": engine-divergent or mod-divergent reads go through here
    Adapters/                      — concrete adapters; runtime capability probes live here, not scattered through narrators

  Input/
    HotkeyBindings.cs              — our keybinds, documented collisions with engine-bound keys

  Config/
    AccessConfig.cs                — settings, MCM-integrated if we take the MCM dependency

  Localization/
    en-US strings                  — all user-facing/mod-authored text via TextObject/GameTexts, no inline literals

BannerlordAccess.Tests/            — offline, no game process required
  ...                              — pure-logic tests: ScreenDescriptor resolution, TextSanitizer, NarrationScheduler rate-limiting, IGameDataProvider fakes
```

### Design rules mapped to the stated principles

- **DRY/SOLID, fix the core not the symptom:** `ViewModelNarrationAdapter` + `ScreenDescriptorRegistry` is the one fix point, so that nothing is rewritten for each screen.
- **The seam, not per-variant forks:** `IGameDataProvider` is the only place that ever asks "is this variant/mod present." Everywhere else calls the interface and doesn't know or care what's loaded.
- **Never assume:** verify Bannerlord's actual lifecycle/event-timing traps (ViewModel lifecycle, `CampaignEvents` registration timing across new-game vs. loaded-save) against decompiled/official sources before relying on them — Civ V Access's documented gotchas (`Controls`-null-during-early-show, load-transition context kills) are the kind of trap to expect an equivalent of here, not assume away.
- **No silent failures:** every Harmony patch and every event handler logs through `LogService` on failure.
- **Red-green TDD:** the `Abstractions` layer exists specifically so `NarrationScheduler`, `ScreenDescriptor` resolution, `TextSanitizer`, and the seam's capability-detection logic are unit-testable without launching Bannerlord — write the failing test against the interface first. UI-hook wiring and Harmony patches themselves aren't unit-testable (same limitation both reference projects have) and stay manual-test territory against a real install.
- **Scan all, then judge:** check Bannerlord's decompiled source / `docs.bannerlordmodding.com` / `moddocs.bannerlord.com` for the actual event surface before writing any hook, rather than guessing from the Civ V/Terraria analogies alone — those tell us *shape*, not Bannerlord's actual API names.

## Toolchain

- **Harmony** (via `Bannerlord.Harmony` module dependency) — method patching where MVVM/`CampaignEvents` don't give a hook.
- **Bannerlord.UIExtenderEx** (BUTR) — safe UI extension/injection alongside other UI mods, including Harmony-injected `[DataSourceProperty]` mixins if extra bindable ViewModel state is needed for narration.
- **BLSE (Bannerlord Software Extender)** — required only for Game Pass installs; optional for Steam/GOG/Epic. Not needed for v1 (Steam-only scope, see below).
- **Tolk** (`Tolk.dll` + screen-reader-specific DLLs, e.g. `nvdaControllerClient64.dll`, `SAAPI64.dll`) — same library Terraria Access uses; C# wrapper already exists.
- **Mod Configuration Menu (MCM)** — optional, for a settings UI users already know; still needs a narration adapter since MCM's own UI is Gauntlet-based.
- **Bannerlord.ReferenceAssemblies (BUTR, NuGet)** — stripped metadata-only assemblies per module (`.SandBox`, `.StoryMode`, etc.), pinned by game version. Build against this NuGet package **instead of** pointing the `.csproj` at DLLs inside the Steam folder — the project then builds even on a machine without Bannerlord installed, reinforcing the "source doesn't depend on the game install surviving" rule below.

## Verified against the actual installed game

Checked directly against the installed game's folder rather than relying on secondhand docs:
- Installed version: **Native `v1.4.7`**, compile changeset **117484** (`Version.xml`, `package_info.txt`).
- **Correction (2026-07-15): the game hosts managed code on Mono, not .NET 6/CoreCLR.** An earlier session recorded ".NET 6 / CoreCLR" here; direct inspection of `bin\Win64_Shipping_Client` shows `mono-2.0-sgen.dll`/`MonoPosixHelper.dll` and zero CoreCLR markers (no coreclr/hostfxr/runtimeconfig anywhere in the install). The mod therefore targets **net472** (.NET Framework API surface), the Bannerlord ecosystem standard. Steam-only, no-BLSE scope still holds.
- `Modules\Native\SubModule.xml` confirms the current manifest schema (`<Module>` root, `<Id>`, `<DependedModules>`, `<SubModules><SubModule><SubModuleClassType>...`) — our own `SubModule.xml`/`SubModule.cs` should be written against this real schema, not a guessed/older one.

### v1.4.7 API surface verified from decompiled binaries (2026-07-15, ilspycmd against the install)

The load-bearing facts the architecture rests on, all confirmed from the real assemblies:
- `TaleWorlds.Library.ViewModel : INotifyPropertyChanged` — but **TW property setters fire only the typed `OnPropertyChangedWithValue` overloads, never plain `PropertyChanged`**. Any future PropertyChanged-based adapter must subscribe to `PropertyChangedWithValue` + the typed bool/int/float/etc. variants too, or it will hear nothing.
- `ViewModel.ExecuteCommand(string, object[])` and public `RefreshValues()` exist; `MBBindingList<T>` implements non-generic `IList` and `IMBBindingList` exposes `ListChanged` (future: narrate live list mutations).
- **`GauntletLayer.LoadMovie(string movieName, ViewModel dataSource)`** (public, `TaleWorlds.Engine.GauntletUI`) is the universal screen→ViewModel bind point; `ReleaseMovie(GauntletMovieIdentifier)` the unbind. `GauntletMovieIdentifier.DataSource`/`MovieName` are public. Caveat: `GauntletLayer.OnFinalize`/`ClearContext` releases movies **without** calling `ReleaseMovie`, so a release postfix alone can leave a stale context — mitigated by gating navigation on the owning layer's public `ScreenLayer.IsActive`.
- `GauntletInitialScreen.OnInitialize` does exactly `new InitialMenuVM(_state)` + `LoadMovie("InitialScreen", vm)`; menu options populate via `RefreshMenuOptions()` shortly after (live re-query makes the gap harmless).
- `InitialMenuVM.MenuOptions : MBBindingList<InitialMenuOptionVM>`; option exposes `NameText`, `IsDisabled`, `IsHidden`, public `ExecuteAction()` — keyboard activation needs no input simulation at all.
- `ScreenManager` (TaleWorlds.ScreenSystem) has **public static events** `OnPushScreen`/`OnPopScreen` — screen tracking without Harmony when needed.
- `MBSubModuleBase` lifecycle: `OnSubModuleLoad` (wire + patch), `OnBeforeInitialModuleScreenSetAsRoot` (fires right before the initial menu — speech init point; fires again on every return to main menu), `OnApplicationTick(float)` (input polling), `OnSubModuleUnloaded`.
- Input: static `TaleWorlds.InputSystem.Input.IsKeyPressed(InputKey)` (edge) / `IsKeyDown`; `InputKey.Up/Down/Left/Right/Enter/NumpadEnter/Home/End` confirmed.
- Manifest parser (`TaleWorlds.ModuleManager.ModuleInfo`): `ModuleType` enum is `Community|Official|OfficialOptional`, `ModuleCategory` is `Singleplayer|Multiplayer|MultiplayerOptional|Server`; `DependedModule` attributes `Id`/`DependentVersion`/`Optional`.
- Launcher (decompiled `TaleWorlds.MountAndBlade.Launcher.Library`): passes `/singleplayer` + `_MODULES_*Id1*Id2*_MODULES_` straight to `Bannerlord.exe` — **the launcher UI can be bypassed entirely** (`tools/run-bannerlord.ps1`), which matters because the launcher itself is not screen-reader accessible.
- **Steam Workshop modules are invisible to direct launches (2026-07-15).** Workshop discovery lives only in the launcher's Steam plugin (`TaleWorlds.MountAndBlade.Launcher.Steam` implements `IPlatformModuleExtension` via `SteamUGC.GetSubscribedItems`/`GetItemInstallInfo`); the game's own `ModuleHelper.GetPhysicalModules` scans just `<game>\Modules\`. Therefore `run-bannerlord.ps1` mirrors the Workshop Harmony into `Modules\Bannerlord.Harmony` (version-compared on every run, re-synced when the Workshop copy updates) — byte-identical to a manual Nexus install. Any future Workshop-sourced dependency needs the same treatment.

## Repository strategy — source lives outside the game install

**This was an explicit, deliberate decision from the user, not a default.** Nothing that originates from scratch (C# source, tests, docs) lives inside the Bannerlord Steam install directory. Rationale: if the game ever gets corrupted or needs reinstalling, the project shouldn't need to be rewritten from scratch. A Steam verify/reinstall wipes the install directory; anything living there is disposable by definition, so the canonical copy must live elsewhere. This mirrors how both reference projects work (`deploy.ps1` in Civ V Access, `Tools/build.ps1` in Terraria Access copy build artifacts into the game's mod folder — the source never lives there).

Concretely:
1. **This folder** — `<the repository's folder>` — is the canonical project folder: git repo, source, tests, build scripts.
2. The Bannerlord Steam install (the game's folder in a Steam library) is a **deploy target only** — it receives compiled build output (the mod DLL, `SubModule.xml`, assets) via a build/deploy script, and nothing else.
3. GitHub is the durable backup/canonical history on top of this folder — protects against local disk loss too, not just game reinstalls.

### GitHub status: RESOLVED (2026-07-16)

**The repo lives at <https://github.com/ahmedalarishi/bannerlord-access> (private), `origin` wired, full history pushed.** Path taken (user's choice): the `gh` CLI. **Push to origin at every meaningful checkpoint from now on** (durable-backup rationale: survive disk loss, not just game reinstalls).

## Desktop app surfaces — Cowork vs. Code tab

The user asked how to move this project from the Cowork "Projects" surface into the Code tab. Per official Anthropic docs, Cowork's "Projects" feature is explicitly Cowork-only for now: *"Projects are only available in Cowork, not in Claude Code. Support for Claude Code is planned for a future update."* However, a Cowork project lives locally on disk as a real folder — nothing is trapped. The practical path: open the Code tab in Claude Desktop, "Select folder," and point it at this same folder. This `CLAUDE.md` is written specifically so that a Code-tab session opened on this folder picks up full context immediately, without needing the Cowork-specific project wrapper (instructions/scheduled tasks/memory) that doesn't carry over.

## Scope decisions locked in

- **Platform:** Steam first. Other launchers (Epic, GOG, Game Pass) later — confirm before taking on BLSE as a dependency.
- **First feature target:** main UI / navigation. Moving throughout the game with a screen reader is the foundational capability, and the user wants the dynamic-registration approach proven out on UI before anything else.
- **Multiplayer:** out of scope for v1 unless the user says otherwise. Civ V Access's multiplayer story (hash-list exclusion via DLC packaging, sighted-partner profile) is a whole additional subsystem not worth taking on until singleplayer narration is solid.
- **Screen readers (2026-07-15):** **NVDA**, plus **SAPI voice** as the no-reader fallback (`Tolk_TrySAPI(true)`). JAWS/SAPI need no client DLLs (COM); we ship `nvdaControllerClient64.dll` and `SAAPI64.dll`.
- **Walking-skeleton screen (2026-07-15):** the **initial main menu** (`InitialMenuVM`) — the first thing a blind player hits at launch.
- **Harmony (2026-07-15):** via Steam Workshop, specifically **"Harmony Updated [v1.4.6]"** (id `3740878109`, ships Harmony 2.4.2.0, rebuilt for the 1.4.x "War Sails" line). The original BUTR item (`2859188632`) only declares support through game v1.3.9 — do not point users at it for 1.4.x. Compile-time `Lib.Harmony` pinned to 2.4.2 to match.
- **Tolk binaries (2026-07-15):** upstream `dkager/tolk` publishes **no release binaries**. Vendored the stock x64 builds (`libs/tolk/x64`, byte-identical set that Tolk-based games redistribute — sourced from a stock build of Tolk; a publisher-modified one was deliberately avoided). Export table verified against the full `Tolk_*` API. Licenses + provenance in `libs/tolk/`.

## State as of 2026-07-15 (walking skeleton deployed, awaiting first in-game test)

Everything below is committed to the local git repo (`main`):

1. **Repo scaffolded**: `.sln`, `src/BannerlordAccess` (net472, `PlatformTarget x64`, `LangVersion 10`, nullable, warnings-as-errors), `tests/BannerlordAccess.Tests` (xunit, runs offline), `Directory.Build.props` pins `GameVersion 1.4.7.117484` for `Bannerlord.ReferenceAssemblies` (exact NuGet match for the installed changeset exists and restores).
2. **Offline core, red-green TDD, 64 tests green**: `TextSanitizer` (tags, `{=id}` tokens, em/en dash→comma, whitespace), `NarrationScheduler` (500 ms dedup vs last utterance only — alternating items always re-announce; Interrupt bypasses; suppression doesn't extend the window), `SpeechController` (interrupt mapping, repeat-last, provider failure containment, init logging), `ScreenReaderService` facade (sanitize→dedup→speak, compares sanitized text), `ScreenDescriptor`/`ScreenDescriptorRegistry` (string type-name keys, base-type-walk resolution so mod subclasses still narrate, explicit-overwrite semantics), `ListNavigator` (hidden-skip, "text, N of M" with distinguishing word first, ", disabled" suffix, edge clamp without wrap, live re-query — the never-cache rule is load-bearing here), `ViewModelListSourceFactory` (reflection accessors, per-call list re-read, guarded reads that log and default rather than crash), `NarrationCoordinator` (movie bind/unbind → descriptor resolve → announce + own the navigation context; navigation gated on a live `Func<bool>`).
3. **Speech layer**: `TolkSpeechProvider` with own P/Invoke binding (`TolkNative`), absolute-path `LoadLibraryW` preload of the three DLLs from the module bin (they are not on the default search path), SAPI fallback on, `HasSpeech` treated as init failure if false (honest failure per no-silent-failures).
4. **Game-facing layer** (thin, manual-test territory): `SubModule` (wires services in `OnSubModuleLoad`, Harmony `PatchAll` id `dev.bannerlordaccess`, speech init + "Bannerlord Access ready." in `OnBeforeInitialModuleScreenSetAsRoot`, hotkey polling in `OnApplicationTick` with log-once guard), Harmony postfixes on `GauntletLayer.LoadMovie(string, ViewModel)` and `ReleaseMovie` (the whole per-screen story is one patch pair + registry entries), `NavigationHotkeys` (Up/Down/Enter/NumpadEnter), `KnownScreens` (single registration: `InitialMenuVM` → "Main menu"), `FileLogSink` → `Modules\BannerlordAccess\Logs\BannerlordAccess.log` (fresh per session, flush per line).
5. **Deploy/run**: `tools/deploy.ps1` (build + copy DLL/pdb/manifest/Tolk into the game; the only writer into the Steam install), `tools/run-bannerlord.ps1` (direct `Bannerlord.exe /singleplayer _MODULES_*...*_MODULES_` launch bypassing the inaccessible launcher; checks Modules\ and the Workshop content folder for Harmony and warns rather than blocks).
6. **Docs**: README (build/deploy/run/troubleshoot, expected first-run speech), this file updated.

## First in-game test results (2026-07-15)

**The pipeline works end to end**: "Bannerlord Access ready." spoke at the trailer, "Main menu" announced, Up/Down navigation with positions and ", disabled" suffixes all correct, Enter activated Options (log-confirmed: `OptionsVM` movie loaded — the silence was just "no descriptor yet").

**What the test surfaced — the one-time IAP/War Sails notice** (fixed same session, commit `6dc7e8d`):
- `GauntletFullScreenNoticeView.Initialize()` (called from `GauntletInitialScreen.OnInitialize`) shows `FullScreenNoticeVM` ("Notice" / War Sails expansion + ESRB in-game-purchases text, Confirm button) on a **GlobalLayer** (order 15010, focus-stealing per tick) until `BannerlordConfig.IAPNoticeConfirmed` is persisted true by `ExecuteCloseNotice()`. One-time per config, but it sat unreadable and un-dismissable over the menu (user had to Alt+F4; game's own Confirm hotkey empirically did not dismiss it across two sessions).
- **GlobalLayer teardown never calls `ReleaseMovie`** (`RemoveGlobalLayer` + `OnFinalize` path) — the release postfix cannot free such a context. This confirmed the earlier caveat and drove a real design change:
- **`NarrationCoordinator` now holds a context stack** (Gauntlet layers stack). Descriptors support a popup shape: `AnnounceProperties` (VM string properties read live and spoken after the screen name), `AttachHint`, VM-level `ActivateMethod` (Enter when no list), `PopContextOnActivate` (for layers that never fire ReleaseMovie). Closing/releasing the top context re-announces the screen underneath. Arrows on a list-less popup re-read it live. 73 tests green.
- `FullScreenNoticeVM` registered: announces "Notice. \<content\>. Press Enter to confirm."; Enter runs `ExecuteCloseNotice` (idempotent even if the game's own hotkey also fires) and restores "Main menu".

## Second in-game test results (2026-07-16)

**Confirmed working**: Notice announced in full and Enter dismissed it (log: "Context popped after activation"); restored "Main menu" announcement; Options/Credits/Custom Battle all activate via Enter (movies logged) and Escape returns to a re-announced, navigable main menu — the layer-gate + context-stack design verified in the field. (Log line 28 also shows a brief entry into campaign character creation — culture stage loaded, no save created.)

**Root cause found — the game's own configs are not being persisted.** The notice AND a new "Exposure Adjustment" popup returned every session because `BannerlordConfig.Save()` → native `Utilities.SaveConfigFile` (and `NativeOptions.SaveConfig()` for engine_config) have been silently failing: both config files' LastWriteTime froze at the pre-fix session's exit and `IAPNoticeConfirmed=False` remained in the file even after successful in-memory confirmation. Prime suspect: the game's native writer, since a plain PowerShell write succeeded immediately. **Repaired directly (2026-07-16): `IAPNoticeConfirmed=True` (BannerlordConfig.txt, UTF-8 BOM + bare-LF preserved) and `brightness_calibrated = 4` (engine_config.txt, no-BOM CRLF preserved) — byte-for-byte the values the game's own confirm paths write.** **Watch the config timestamps after the next clean exit** — if they still don't update, investigate further. Until this is confirmed healthy, changes of the game's settings are being lost between sessions.

**The Exposure popup explained**: first-run display calibration chain at the main menu, shown while `engine_config brightness_calibrated < 4`: `BrightnessOptionVM` ("BrightnessOption" movie, was loading invisibly under the notice), whose close (`OnCloseBrightness`) opens `ExposureOptionVM`. The user's single Enter on the notice did double duty — our `ExecuteCloseNotice` plus the game's own Confirm hotkey accepting the brightness popup (the click sound), which then spawned the exposure popup. Both VMs: `TitleText`/`ExplanationText`/`ExecuteConfirm`/`ExecuteCancel`; the initial screen's tick maps Enter/Escape to confirm/cancel natively, and **both close paths call `ReleaseMovie`** — so these are registered as **announce-only descriptors** (AnnounceProperties + hint, no ActivateMethod; the game handles the keys, the release pops our context). This is the third descriptor shape proven: list screen, self-managed popup (notice), announce-only popup (calibration).

## Walking skeleton verified complete (2026-07-16)

Third test round: **no popups appeared** (log shows the game never even created the notice/brightness movies — flags respected), menu narration and navigation clean, user exited normally. **Config persistence confirmed healthy again**: the game itself rewrote `BannerlordConfig.txt` at session exit (file length changed 1382→1381 — the game's own serializer, not our repair), `IAPNoticeConfirmed=True` and `brightness_calibrated = 4` both survived the game-managed rewrite. Note: the game appears to skip the exit write when nothing changed in-session (timestamps didn't budge after a later no-op session) — normal, not a regression.

**Skipping the calibration popups costs nothing**: they are purely visual display tuning (brightness sliders + one exposure slider, Cancel/Accept). Our repair produces the same result as clicking Accept without touching the sliders (engine defaults + calibrated flag). The same values remain adjustable later under Options → Video — relevant for low-vision users once the Options screen narrates.

## Phase 2 registrations (2026-07-16, deployed, awaiting in-game exercise)

- **Pause menu** (`EscapeMenu.EscapeMenuVM`, verified: `MenuItems : MBBindingList<EscapeMenuItemVM>`, items expose `ActionText`/`IsDisabled`/`ExecuteAction()`, no hidden concept, optional `Title`): registered as a list screen, ScreenName "Pause menu". Reachable only inside an active game session (ESC in campaign/mission) — full user test deferred until a game mode is enterable.
- **Standard inquiry dialogs**: `InformationManager.ShowInquiry` → `GauntletQueryManager` (TaleWorlds.MountAndBlade.GauntletUI, decompiled) → movies `SingleQueryPopup`/`TextQueryPopup`/`MultiSelectionQueryPopup` with VMs in `TaleWorlds.MountAndBlade.ViewModelCollection.Inquiries`, all deriving from **`PopUpBaseVM`** (`TitleText`, `PopUpLabel`, `ButtonOkLabel`/`ButtonCancelLabel`, `IsButtonOkShown/Enabled`, abstract `ExecuteAffirmativeAction`/`ExecuteNegativeAction`). Registered **once at the base type** — the registry's base-type walk covers all three subtypes (the mod-subclass scenario the resolver was designed for, now load-bearing in vanilla). Announce-only ("Dialog. <title>. <message>." + Enter/Escape hint): the query manager's own tick maps Confirm→OK (only when shown+enabled) and Exit→Cancel on its properly-focused layer, and `CloseQuery` calls `ReleaseMovie` (verified) so the context pops naturally. Deliberately NOT wiring our own Enter here — double-invoking an inquiry's affirmative callback on a cleared VM is a real risk, and unlike the notice, this layer manages focus correctly. If the in-game test shows native keys failing anyway (the notice precedent), wire `ActivateMethod` then.
- Known gaps, deliberate: text-input inquiries (save name) announce but their text field isn't editable-by-speech yet; multi-selection inquiries announce but their element list isn't navigable yet. Both future work; the dialogs at least identify themselves and native buttons work.

## Options screen implemented (2026-07-16, milestone A — user's choice; deployed, 104 tests green)

User decisions: milestone **A (Options)** first; tab switching on **Tab / Shift+Tab** (user's explicit keybind choice, mirroring Civ V Access for cross-mod consistency — replaced the PageUp/PageDown proposal).

**Everything verified from decompiled v1.4.7 before coding**: `GroupedOptionCategoryVM` (`Name`, `BaseOptions`, `Groups[].{Name, Options}`), item VMs (`BooleanOptionDataVM.OptionValueAsBoolean` — setters auto-commit through the game's own path; `NumericOptionDataVM.OptionValue/Min/Max/IsDiscrete/DiscreteIncrementInterval/OptionValueAsString` — the game's own display string, includes cases like AutoSave "Disabled"; `StringOptionDataVM.Selector` → `SelectorVM<SelectorItemVM>` with `ExecuteSelectNext/PreviousItem` + `SelectorItemVM.StringItem`; `ActionOptionDataVM.ActionName` + private `ExecuteAction`), `OptionsVM` tab API (`GetActiveCategory()`, `SelectNextCategory()`, `SelectPreviousCategory()`, category order Video/Performance/Audio/Gameplay/GameKeys/Gamepad).

**Shipped** (all offline-tested):
- `OptionItemReader`: type-name-dispatched read/adjust/activate ("toggle on/off", "slider" + game's value string, "selector" + "choice, i of n", "button"); adjustments write the VMs' own committing setters; selectors driven by the game's next/prev methods.
- `OptionCategorySourceFactory`: live flatten of BaseOptions + groups (never cached), group name announced on each group's first item, `IsEnabled=false` → ", disabled".
- `TabbedOptionsDescriptor` (defaults = OptionsVM's verified API, overridable per screen) + coordinator tab mechanics: Tab/Shift+Tab invoke the game's own category methods (availability + wrap = game logic), rebuild the navigable list, announce "{Category} tab"; GameKeys/Gamepad tabs announce "Not narrated yet".
- `AdjustCurrent` (Left/Right) announces the new value; Space (`ActivateCurrentItem`) toggles/presses the focused item and re-reads its line.
- **Enter/Escape are deliberately native on tabbed screens**: `GauntletOptionsScreen`'s own tick maps Confirm→`ExecuteDone` (save+close) and Exit→`ExecuteCancel` (discard+close) — verified from decompile — so our Enter would have double-acted (toggle + close in one press). That collision is why item activation lives on Space there; coordinator suppresses Enter for tabbed contexts. Space also works as secondary activation on ordinary menus.

**Options keymap**: Up/Down move (group announced at boundaries), Left/Right adjust, Space toggles/presses, Tab/Shift+Tab categories, Enter saves and closes, Escape discards and closes.

**Known gaps (deliberate)**: GameKeys/Gamepad tabs not narrated yet (key-capture milestone); the game's own Q/E tab keys bypass our rebuild (our context re-syncs on the next Tab press — proper fix is the `CategoryIndex` `PropertyChangedWithValue` subscription, part of the value-events work); Brightness/Exposure popups re-opened from the Video tab are already-registered announce-only popups.

**Next**: user in-game test of Options, then milestone B (campaign character creation — the gateway to actually playing).

## Config-persistence root cause CORRECTED: another program can hold a file (2026-07-16)

The real blocker was **another program holding the game's files** (the earlier theory is withdrawn). Smoking gun: the process held was **`Watchdog.exe`**, trying to modify `engine_config.txt`. Verified: `Watchdog.exe` is the game's own crash-watchdog (`bin\Win64_Shipping_Client\Watchdog\`, Authenticode signer "CN=TaleWorlds Entertainment") and is evidently the process flushing engine configs. A program that holds a write until it is decided on explains the intermittent write failures across sessions, and the in-game "Dialog. Error. Cannot create config data." (our dialog narration working, ironically) was the block manifesting. **Config saves verified working since** (two changed settings both persisted across sessions). Reminder for milestone B: campaign saves live under the same folder — if save writes ever fail silently, check first whether another program holds the files.

## Options in-game test results (2026-07-16) + the dead-context deadlock fix

**Verified working by the user**: Tab/Shift+Tab category switching; typed value narration and adjustment; the "requires restart" confirm dialog announced via the PopUpBaseVM registration; the video-settings "keep changes?" confirm flow.

**Bug found (user hit Alt+F4 three times): closing Options deadlocked narration.** The Options screen tears down its layer **without calling ReleaseMovie** (same class of teardown as the GlobalLayer notice), so the Options narration context died on top of the stack and gated all input while the live main menu sat underneath. Pre-registration this never showed (no context was pushed for Options). Fix, all offline-tested (109 green):
- Contexts carry an **IsAlive probe**: the owning `GauntletLayer.UIContext` is nulled by `ClearContext` on finalize (decompile-verified) — `() => layer.UIContext != null`.
- **Dead contexts are purged** at the head of every coordinator action (lazy, cheap, no per-frame cost).
- **`ScreenManager.OnPopScreen`** (public static event) → SubModule sets a flag → **next tick** (after the popped screen's layers actually finalize) the coordinator purges and **re-announces the restored screen** — closing Options now immediately says "Main menu" instead of silence.

**Dialog hints are now live-computed** (`DynamicAttachHint` on ScreenDescriptor): the inquiry registration reads `IsButtonOkShown`/`IsButtonCancelShown` + button labels, so a confirm-only dialog (the restart notice) says "Press Enter for Ok." and never promises a dead Escape — user-reported paper cut, fixed.

## Options close fix verified + embedded-popup gap identified (2026-07-16, session 6)

**User-confirmed**: entering/leaving Options (with or without changes) restores a spoken, navigable main menu — the dead-context deadlock is gone. User also praised that *unplanned* dialogs (config error, restart confirm) were readable — the PopUpBaseVM base-type registration doing exactly what the dynamic architecture promised.

**Known gap, deliberately deferred to the property-events milestone**: the exposure/brightness popups opened from Options → Video are **embedded widgets inside the "Options" movie** (bound to `OptionsVM.ExposurePopUp`/`BrightnessPopUp` — verified in OptionsVM), not separate LoadMovie calls — so the universal hook never sees them and they open silently (seen on the screen, no speech). NOT related to the startup auto-accept repair (that only set the calibrated flag). Their `Visible` property fires `OnPropertyChangedWithValue(bool)` — the typed-events subscription work is the proper fix; no hack now. Interim behavior: while visible, the game's own Enter=accept / Escape=cancel work natively (options tick prioritizes visible popups — decompile-verified).

**Benchmark button** (Performance tab): launches a small benchmark mission scene — missions are unnarrated until the mission milestone; expected silence, not a bug.

## Milestone B started: culture stage shipped (2026-07-16, deployed; 113 tests green)

**Appearance scoping answered first** (user question): face-gen sliders have real localized names (`FaceGenPropertyVM.Name`) + values; hairstyle/beard grids have NO names in game data (`FacegenListItemVM` = ImagePath/Index/IsSelected only → honest "style N of M"); hair/skin/tattoo colors have no names BUT the VM exposes the actual palettes as `List<uint>` ARGB (+ `SelectorVM` selectors) → **planned color classifier**: RGB → spoken name ("black", "blonde", "auburn"...), works live across cultures/mods. Face-gen gets two passes: defaults-first (reach a playable campaign), then the full appearance pass with the classifier.

**Culture stage (verified from decompile, then registered)**: `CharacterCreationCultureStageVM` (`Cultures : MBBindingList<CharacterCreationCultureVM>`, `OnNextStage/OnPreviousStage`, base `Title/Description/CurrentStageIndex/TotalStageCount/CanAdvance`), item VM `NameText/IsSelected/DescriptionText/ExecuteSelectCulture()`. **The stage view's own tick maps Enter→OnNextStage (gated on CanAdvance) and Escape→OnPreviousStage** — so the established keymap carries over: arrows browse, **Space selects** (announces the line plus the culture's description), Enter continues, Escape goes back.

**New generic descriptor mechanics** (all stages/screens can use them): `ItemSelectedProperty` (", selected" suffix, read live), `ItemActivateAnnounceProperty` (item detail text spoken after activation), `SuppressEnterActivation` (generalizes the tabbed-options Enter suppression), `ListSource.ItemAt` (item-level reads). `ComposeParts` no longer adds a period after parts ending in ':', '?', etc. (game strings end in colons).

**Culture stage user-verified in game**: announcement, six cultures, Space descriptions, Enter/Escape stage flow, all correct.

**All remaining stages registered same day (114 tests, deployed)**:
- **Narrative stages**: literally the culture pattern with different property names (`SelectionList`/`ActionText`/`IsSelected`/`DescriptionText`/`ExecuteSelect`) — pure registration.
- **Face-gen (`FaceGenVM`)**: announce-only v1 ("not narrated yet, current settings used, Enter continues"). The dedicated appearance pass adds: gender/voice (identity — prioritize), named sliders, style grids as N-of-M, the ARGB→name color classifier. Note: the face-gen view wraps a shared view; its movie/key wiring differs from the stage views — verify when building the appearance pass.
- **Clan naming**: announce-props include live `ClanName` — arrows re-read the stage, so the typed name is hearable today (list-less contexts re-compose live on Up/Down; the never-cache rule again).
- **Review stage**: `ReviewList` rows as "label: value" via new `ItemTextSecondaryProperty` ("Culture: Vlandia"); Space reads row `Description`. `Name` + `NameTextQuestion` announced live.
- **Campaign options stage**: VM carries no narratable data (only camera keys) — announce-only; investigate its actual option panel when it matters.
- Escape menu inside character creation loads the standard `EscapeMenu` movie — the existing Pause menu registration covers it.

## FIRST CAMPAIGN LAUNCHED (2026-07-16) + property-change narration built

**User completed the entire character creation and started a campaign**: culture → (facegen, announce-only) → all story stages (options + descriptions read perfectly) → review (categorized correctly) → campaign. In-mission escape menu was readable; returning to main menu and exiting were clean. This was the project's founding goal — reached nine days after the first line of code. Findings fixed same session:

1. **Story-stage questions weren't announced** — root cause: ONE `CharacterCreationNarrativeStageVM` hosts every story step, swapping `Title`/`Description`/`SelectionList` in place via `RefreshMenu()` (movie loads once; options kept working only because of live re-query). This was the third gap needing property events (embedded popups, toasts, in-place refreshes), so the mechanism was built properly:
   - **`ReannounceOnPropertyChange` on ScreenDescriptor** + `NarrationCoordinator.OnViewModelPropertyChanged` (top-context-only, declared-properties-only, live re-compose; the 500 ms dedup absorbs multi-property refresh storms since the composed text is identical).
   - **Game side**: `ViewModelChangeRouting` in the movie patches — subscribes `PropertyChangedWithValue` (a STRUCT event args — no null-conditional) + plain `PropertyChanged`, only when the descriptor declares interest (`Coordinator.WantsPropertyChanges`), tracked in a `ConditionalWeakTable`, unsubscribed on ReleaseMovie.
   - Narrative stage declares `["Title", "Description"]` → each story step announces itself as it swaps in.
2. **Choice skill effects weren't read** — `ItemActivateAnnounceProperty` generalized to **`ItemActivateAnnounceProperties` array**; narrative choices now announce description + `PositiveEffectText` + `NegativeEffectText` on selection.
3. Explained, no code: review's "type your name" was our attach announcement (NameTextQuestion + default culture-name) being interrupted by the user's next keypress; **tutorial mission has no save option by game design** (saving unlocks on the campaign map); the "achievements disabled due to unofficial modules" toast is the GameNotification host (loads once at boot, content swaps via properties — future registration now that the mechanism exists, but toasts are transient and low-priority).

## User verification round 2 (2026-07-16) — story questions + effects confirmed; polish shipped

User confirmed: story-step questions now announce (property-change narration working in the field) and choice effects read ("10 Skill Levels and 1 Focus Point to Riding and Polearm..."). Two follow-ups from that round:

- **Selected-option details on browse (user's design suggestion, shipped, 120 tests)**: a selected option keeps its description visible on screen, so browsing back onto it now re-reads its details too — new `ItemDetailProperties` on ScreenDescriptor (read whenever the focused item is announced while selected; requires `ItemSelectedProperty`). Culture + narrative stages migrated from `ItemActivateAnnounceProperties` (which remains for activate-only details, e.g. the review stage's Space-to-read-description).
- **Cumulative attribute totals (Vigor/Control/Cunning/... values in the side panel) DEFERRED with a plan**: the `CharacterCreationGainedPropertiesVM` tree exposes attribute NAMES and increased-flags but **no numeric totals** — the values seen on the screen come from game state, not the UI VMs. Proper fix = the first real `IGameDataProvider` use: a "read character stats" hotkey querying `Hero.MainHero` attributes/skills directly — design it alongside the campaign-map milestone (same mechanism serves both). Also note: each choice's own gains ARE already read via `PositiveEffectText`.

## Campaign map, first pass: status hotkeys (2026-07-16, deployed, 127 tests; awaiting in-game test)

The `IGameDataProvider` seam materialized as **`ICampaignStatusProvider`** + `CampaignStatusAdapter` (the only code that asks the campaign anything; every call re-queries live, guarded, null when no campaign). Pure `CampaignStatusComposer` formats announcements (offline-tested). All campaign APIs verified from decompile first: `Campaign.Current`/`TimeControlMode`, `CampaignTime.Now` (+`GetDayOfSeason` is 0-based — we +1), `Hero.MainHero` (`Gold`/`Level`/`GetAttributeValue`/`GetSkillValue`), `MobileParty.MainParty` (`MemberRoster.TotalManCount/TotalHealthyCount`, `Party.PartySizeLimit`, `CurrentSettlement`, `IsMoving`), `Clan.PlayerClan.Influence`, catalogs `Extensions.Attributes.All`/`Extensions.Skills.All`.

**Map status keys** (`MapStatusHotkeys`, active only when `ScreenManager.TopScreen` is `SandBox.View.Map.MapScreen` — type-NAME check, no SandBox assembly reference): **F6** date/time + pause state, **F7** gold/influence/party (with wounded), **F8** location (settlement / traveling / holding), **F9** character stats (attributes + top 6 skills — the deferred stats reader, delivered). **F5 is bound by the map** (verified from `TaleWorlds.MountAndBlade.MapHotKeyCategory`: WASD/arrows camera, Q/E, 1-3 time speeds, Space pause, F5, mouse) — F6-F9 confirmed free. Map arrival announces "Campaign map" + the key list via `ScreenManager.OnPushScreen` (one-tick deferred).

**Next map work**: movement design — command-based travel (settlement list + the game's own SetMoveGoToSettlement-style API) instead of cursor simulation; map notification narration (the MapNotificationTypes VM inventory is catalogued); nearest-settlement in ReadLocation; panels (inventory/party/clan...) as tabbed/list registrations.

## Map test round + conversations & game menus shipped (2026-07-16, 128 tests, deployed)

**User-verified on the map**: arrival announcement + all four status keys (F6-F9) work on the actual campaign map; escape-menu save worked (game sound); "Continue" loads the latest save from the main menu. **F6-F9 deliberately don't work inside missions** (the training field is a mission screen; F1-F8 are battle-order keys there — enabling mission-safe status keys is future work with the mission milestone).

**Log-driven findings → registrations shipped same session**:
- **Conversations** (`Conversation.MissionConversationVM`, movie 'SPConversation'): announces speaker (`CurrentCharacterNameLbl`) + line (`DialogText`); `ReannounceOnPropertyChange=["DialogText"]` re-reads each line as the dialog advances; `AnswerList` browsable (`ItemText`, `IsEnabled` for persuasion-locks, `ExecuteAction`); Enter native (game's continue), Space selects.
- **Game menus** (`GameMenu.GameMenuVM`, movie 'GameMenu') — the settlement/encounter text-menu backbone: `TitleText` + `ContextText` announced, re-announced on in-place menu swaps; `ItemList` items (text property literally named `Item`, verified) browsable with Space activation, Enter native.
- **New generic mechanic**: `ItemEnabledProperty` (positive-sense enabled flag → ", disabled" when false) — conversation answers and menu options use `IsEnabled`, not `IsDisabled`.
- **Note 10 resolved**: escape menu's "Campaign options" DID open (log: `CampaignOptionsVM`, movie 'CampaignOptions') — just unregistered. Registration deferred with SaveLoad.

**User keybind convention adopted**: future added keys prefer modifier combos (Ctrl/Alt/Shift + letter) over burning free bare keys; bare F6-F9 stay as-is for now.

**Known next registrations (named in log, deferred)**: `SaveLoadVM` (movie 'SaveLoadScreen'; grouped saves — SavedGameGroupVM/SavedGameVM; needed to load non-latest saves), `CampaignOptionsVM`, map bar VMs, `TutorialVM`/`TrainingFieldObjectivesVM` (tutorial objective narration), map notifications, nameplates. **Movement design remains the big next conversation.**

## Conversation UX round + campaign options + creation stats (2026-07-17, 132 tests, deployed)

User feedback round on conversations (brother dialog + story choices confirmed working in the field):
- **Choice-count-aware hint**: conversation attach hint now reads "Press Enter to continue." when `AnswerList` is empty, full browse hint otherwise (DynamicAttachHint reading the live list).
- **Empty-answer lines**: arrows re-read the dialog (speaker + line + hint) instead of "Menu is empty".
- **Up past the top re-reads the screen context** (user-suggested review gesture, generic): conversation question, menu title/description — hint excluded there.
- **Property-change re-announcements no longer repeat the attach hint** — the duplication the user perceived was two real DialogText changes (reply, then the game's hub-loop repeating the hub prompt — normal Bannerlord dialog structure) made heavy by the hint repeating each time.
- **`CampaignOptionsVM` registered** (the mystery of it not opening: it opened silently every time — log-proven). New generic mechanic: **dotted `ListPropertyName` paths** ("OptionsController.Options") for nested lists. Items read as "Name: ValueAsString", read-only v1.
- **F6–F9 status keys now also work during character creation** (`GameStateManager.Current.ActiveState` name check) — F9 reads cumulative attributes/skills while making story choices, answering the earlier attribute-totals gap.

**Next major block (user priority): tutorial/training-field accessibility** — register `StoryMode.ViewModelCollection.Missions.TrainingFieldObjectivesVM` (movie 'TrainingFieldObjectives'; objective texts) and `SandBox.ViewModelCollection.Tutorial.TutorialVM` (movie 'TutorialScreen'; the hint panels on the screen — content swaps via properties, so ReannounceOnPropertyChange applies). Mouse-instruction hints get read verbatim first; keyboard translations documented per hint as discovered. Mission-safe status keys + the 3D-navigation design (spatial audio / waypoint announcements) are the deep parts of the mission milestone. Map movement design (settlement-list travel via the game's own SetMoveGoToSettlement-style API) remains the other big design conversation.

## Conversation Space-skip root cause + digit selection (2026-07-17, 135 tests, deployed)

User field-diagnosis (via mouse comparison) confirmed by decompile: **`ConversationHotKeyCategory` binds ContinueKey = Space AND Enter AND NumpadEnter** — our Space-selects collided, choosing the answer and instantly continuing past the NPC's voiced reply in one press. Modifier combos can't fix it (TW hotkeys fire on the base key regardless of modifiers). Fix shipped: **conversation answers are chosen by number keys 1-9** (unbound in conversations — verified), bare Space/Enter stay the game's continue. New generic descriptor mechanics: `SuppressBareSpaceActivation`, `DigitItemActivation` + `NarrationCoordinator.ActivateItemAtPosition(oneBased)` + `ListNavigator.TryFocusVisiblePosition`. Conversation hint now says "press the answer's number to choose it."

**F9-during-creation verified truthful-but-static**: `CharacterCreationManager.ApplyFinalEffects()` applies all story-choice gains **only at creation finalize** (decompile-verified, line ~309) — during creation the hero's attributes genuinely stay at base values, so no code change; per-choice effect texts + the review stage + F9 on the map after creation cover the need. The UI's side panel shows highlight pips (no numeric totals in its VMs), which is what was seen there.

## Overlay narration: tutorial hints + training objectives (2026-07-17, 141 tests, deployed)

**New architectural concept: overlay descriptors** (`IsOverlay` + `OverlayComposer` + `OverlayAttachComposer` on ScreenDescriptor). Overlays (tutorial hints, objectives, future toasts) float over gameplay: they never enter the context stack (navigation undisturbed), **announce their initial state on attach when they arrive with content** (`OverlayAttachComposer`, falling back to `OverlayComposer`; boot-time empty hosts stay silent — 2026-07-17 refinement for the objectives panel's static leave-instruction), and announce at **Normal priority** (never interrupting navigation speech) when a declared property changes, speaking whatever their composer builds from live state (null/empty → silent). Tracked in a separate coordinator list with the same IsAlive purge + release handling.

Registered:
- **`TrainingFieldObjectivesVM`** (StoryMode): "Objective. \<CurrentObjectiveExplanationText\>" on each instruction swap — the training field's sword/bow/spear/riding instructions narrate as the player progresses.
- **`TutorialVM`** (SandBox): host with nine positional `TutorialItemVM` slots (Center/Left/Right/Top/Bottom/corners; items carry `TitleText`/`DescriptionText`/`StepCountText`/`IsEnabled`); composer announces the first enabled slot as "Hint. \<title\>. \<description\>. \<step\>" on slot/visibility changes. Mouse-phrased hints read verbatim (player knows what the game expects); keyboard translations documented as discovered.

**Mission milestone remaining (the deep parts)**: mission-safe status keys (modifier combos per user convention), 3D navigation on the training field (direction/distance to objectives — needs agent position + objective positions from mission behaviors via the game-data seam), combat narration. Map movement design (settlement-list travel) still queued.

## Tutorial silence root-caused + multi-selection dialogs navigable (2026-07-17, 142 tests, deployed)

- **Why the map tutorial panel stayed silent**: `TutorialVM`'s nine slot items are created once and mutated in place — their change events fire on the CHILD items, not the host we subscribed. Fix: **`ChildViewModelProperties` on ScreenDescriptor** — the routing layer also subscribes those child VMs and reports their events as the host's (`ViewModelChangeRouting`), so the host descriptor's declared list + composer decide. Tutorial registration now declares the child text/enabled properties too.
- **Multi-selection dialogs are now fully usable** (first real case: the pause menu's exit warning with "Save and Exit" / "Exit to Main Menu"): registered at the derived `MultiSelectionQueryPopUpVM` (beats the PopUpBaseVM base registration per resolver design). Elements browse with arrows (`Text`/`IsEnabled`/`IsFilteredOut` respected), **Space toggles selection via the `IsSelected` setter** (no execute method exists — the setter fires the game's own callback; new generic `ItemActivateToggleProperty` mechanic), Enter confirms natively.
- **Training field status (user round)**: first objective announced ✓; progressing requires physically walking to a weapon rack — the 3D-navigation frontier, as expected. The `ObjectiveItems` list (per-discipline training progress) is a future composer refinement.
- **Missions vs map, architecture answer (user question)**: fundamentally different engines — campaign map = `MapScreen` (party simulation, GameMenus, time control; our status keys + menu narration live here) vs missions = `MissionScreen`/`Mission`/`Agent` (real-time 3D scenes with their own HUD VMs and hotkey categories; F1-F8 are battle orders). The mod already splits on screen type; mission narration is its own toolkit (MissionBehavior hooks per the original architecture) — position/direction/interaction narration is designed there, not shared with the map.

## The typed-events caveat bit us exactly as documented (2026-07-17, fixed, 142 tests, deployed)

Tutorial hints stayed silent through two fix rounds; the diagnostic logging pinned it: string events (TitleText/DescriptionText) arrived, **bool events (IsEnabled/IsVisible) never did** — because `ViewModelChangeRouting` subscribed only the generic class-typed `PropertyChangedWithValue` + plain `PropertyChanged`, and TW bool setters fire ONLY `PropertyChangedWithBoolValue` (the exact caveat recorded in this file's verified-API section since day one). `TutorialItemVM.Init` sets `IsEnabled = true` (decompile-verified) — that gate event was in the unsubscribed channel, so the composer always saw disabled items. Fix: the routing now attaches **all nine event variants** (generic, plain, bool, int, float, uint, double, color, Vec2) via a `Subscription.Attach/Detach` encapsulation. The composer-silence + child-subscription Debug diagnostics stay in as permanent visibility.

## Ctrl+O objective review + hint key names (2026-07-17, 149 tests, deployed)

- **Ctrl+O** (user request; first modifier-combo key per the convention): re-announces every live overlay's full state on demand — the training field speaks its leave instruction + current objective; "No objectives." when nothing composes. Works everywhere including missions (checked before the context gate in NavigationHotkeys).
- Keycap-icon speech (`General\Keys\X` img tags → spoken key names, camel-case split) + the StepCountText "DISABLED" sentinel filter + overlay attach announcements all user-verified this round.
- **Current keymap summary**: arrows move/browse (the screen's text is a header POSITION above item 1 — Up lands on it, Down re-enters at "1 of X"), Home = header text, End = last item, Space activates (suppressed where the game owns it), digits choose conversation answers, Enter/Escape native per screen, Tab/Shift+Tab option categories (focus resets to top on panel switches), F6-F9 status (map + character creation), Ctrl+O objectives.

## Mission 3D navigation shipped (2026-07-17, 193 tests, deployed; awaiting in-game test)

The standing frontier, designed with the user and built. **User's design decisions**: directions as *word + exact degrees* ("slightly right, 12 degrees" — bands: ≤2° straight ahead, 3–30 slightly left/right, 31–120 left/right, 121–165 behind you to the left/right, ≥166 behind you; future task: make style customizable); on-demand + arrival-announcement cadence (no auto chatter); turn-assist approved as experiment; **keys `]` `[` M N bare** — the user *revised* the modifier-combo convention: constantly-pressed actions get bare free keys, rare status keys keep combos. All four verified unbound in missions.

**Verified before coding (decompile)**: `MBSubModuleBase.OnMissionBehaviorInitialize(Mission)` is a public hook the Mission itself invokes + `Mission.AddMissionBehavior` public → **our mission presence needs zero Harmony**. `Agent.Main/Position/LookDirection` (LookDirection has a public *setter* — the turn-assist lever; follows mouse for the player). `TutorialArea`/`TrainingIcon` live in **core TaleWorlds.MountAndBlade** (not StoryMode!) — area names via `GameTexts.FindText("str_tutorial_" + TypeOfTraining)` (verified in StoryMode module_strings.xml: "Ranged Training" etc.), icon names via `GetDescriptionText(default)` (impl ignores the arg), positions via `entity.GetGlobalFrame().origin`, membership via `IsPositionInsideTutorialArea(Agent.Main.Position, out _)`. `IFocusable.GetDescriptionText` is on the interface → `MissionBehavior.OnFocusGained` narrates any focused interactable. `MissionBehaviorType` = {Logic, Other}. **Full mission key map**: bound bases W/A/S/D, F(action), Space, E(kick), X, Z, G, R, U, V, CapsLock, Tab, Tilde, BackSlash, **O = Cheer** (so Ctrl+O in missions also cheers — known, accepted for now), F1–**F9** + digits 0–8 (orders); **free letters N M J K L I P Y** (+ B C H Q T outside photo mode), brackets free.

**Lifecycle trap found by the first field test (fixed same day)**: the mod's behavior attached but stayed dead — no navigator, silent keys. Decompiled `Mission.AfterStart()` order: submodule `OnBeforeMissionBehaviorInitialize` → `OnBehaviorInitialize()` loop over behaviors *already in the list* → submodule `OnMissionBehaviorInitialize` → EarlyStart/AfterStart. **`AddMissionBehavior` only calls `OnCreated`, so a behavior added in `OnMissionBehaviorInitialize` never receives `OnBehaviorInitialize`.** Rule: add mission behaviors in **`OnBeforeMissionBehaviorInitialize`**. Belt-and-braces: the behavior's tick now lazily initializes with a logged warning if the phase is ever skipped again (no silent failure).

**Shipped**: `NavBearingComposer` (pure: signed ground-plane angle, degree bands, whole meters, "above/below you" only when |dz|>3 m); `MissionNavigator` (nearest-first cycle, **selection tracked by target Id so it survives re-sort**, live re-query every announce, vanished-target fallback, arrival at ≤2 m with 4 m re-arm hysteresis, turn-assist via facing applier, honest "No navigation targets."/"Navigation unavailable."); seam `IMissionNavTargetSource` + `NavTarget`/`NavPlayerState`; `TrainingFieldNavTargetSource` (progressive disclosure: area centers always, that area's rack icons + bow shooting position only while inside — core types only, silently inapplicable elsewhere); `AccessMissionBehavior` (per-mission lifecycle so selection resets naturally, keys gated on `Coordinator.HasActiveNavigation`, arrival checked every 0.5 s, one-time key hint within a 5 s window only when targets exist, focus narration, log-once guards). SubModule override wires it; no patches.

## Mission nav field round 2: camera turn-assist, item focus names, practice targets (2026-07-17, deployed)

**User-verified working**: target cycling with direction+degrees, live dynamic re-reads (M), elevation mentions, arrival announcements. Three findings, all root-caused and fixed same day:

- **Turn-assist didn't turn (N announced but facing unchanged)**: `Agent.LookDirection` is overwritten by the look input every frame — the CAMERA is the source of truth for player facing. Decompiled `MissionScreen` (namespace `TaleWorlds.MountAndBlade.View.Screens`, assembly `TaleWorlds.MountAndBlade.View.dll` in **Modules/Native/bin**, shipped by `bannerlord.referenceassemblies.native` so it's compile-referenceable): `public float CameraBearing { get; set; }`, camera frame rebuilt from it every tick, mouse input **additive** (`CameraBearing += delta`) — so a set persists. Fix: `((MissionScreen)ScreenManager.TopScreen).CameraBearing = new Vec3(dx, dy, 0).RotationZ` — the game's own direction→bearing conversion (same call MissionScreen uses).
- **Focused weapons were silent / F could pick up a javelin instead of a bow (F grabs whatever the center-view raycast focuses)**: `SpawnedItemEntity.GetDescriptionText` returns **null unconditionally** (decompile). Focus narration now falls back: `SpawnedItemEntity` → `WeaponCopy.Item.Name`; other `UsableMissionObject`s → public `DescriptionMessage`/`ActionMessage` TextObject fields. The player now hears the item name before pressing F.
- **Ranged objective's 11 targets were unnavigable**: practice targets are `DestructableComponent` entities (public `HitPoint`, `MaxHitPoint` field default 100, `IsDestroyed => HitPoint <= 0`). Idle targets are parked at 1,000,000 HP and hidden; starting a session drops the active set to real MaxHitPoint. Source now adds, while the player is inside an area, every entity whose tags intersect `area.GetSubTrainingTags()` with `!IsDestroyed && HitPoint < 999999` as target "Target" — aiming = cycle to a target, turn until "straight ahead" (or press N). Works for archery butts and melee dummies alike.

**Free-key inventory for future mission features** (verified against every mission-active hotkey category; enum names confirmed): letters **J K L I P Y** fully free; **H B C T Q** bound only inside photo mode; digit **9**; **F10 F11** (F12 = Steam screenshot); **arrow keys are free in missions** (movement is WASD-only); Home/End/Insert/Delete/PageUp/PageDown; Numpad 5-9, Numpad0, NumpadPeriod; Period, Slash, SemiColon, Apostrophe, Minus, Equals (**Comma taken by us, round 47: face target directly**). In use by us: `]` `[` M Comma Period (missions), digits 1-9 (conversations), F6-F9 (map/creation), Ctrl+O (overlays; bare O = Cheer in missions). A browse/scroll mechanism for nearby interactables is a pending user design idea against this inventory.

## Field round 3 → categories, keyboard look, pickup feedback (2026-07-17, 199 tests, deployed) + combat design researched

User-confirmed: camera turn-assist (N) works; practice targets appear at the shooting position. New findings shipped same day:

- **Pickup/drop feedback (finding: nothing told whether an item was picked up)**: `MissionBehavior` has NO item virtuals — but **`Mission.OnItemPickUp` / `Mission.OnItemDrop` are public events** (`Action<Agent, SpawnedItemEntity>`). Subscribed in the behavior (unsubscribed in `OnRemoveBehavior`): "Picked up Hunting Bow." / "Dropped ...".
- **Target categories (user's design)**: NavTarget gained `Category`; **Shift+`]`/`[` cycles categories** ("Items: 12 targets."), bare brackets cycle within the active category, selection resets to nearest on switch. Category order is fixed-rank (Points of interest → Items → Characters), NOT first-appearance (the target list is distance-sorted, order would shuffle with movement). New sources: `ItemNavTargetSource` (SpawnedItemEntity ≤50 m, named via WeaponCopy.Item.Name) and `CharacterNavTargetSource` (`Mission.Agents`, `IsHuman && IsActive && != Main`, ≤75 m, `Agent.Name`/`Agent.Index` — all verified public). Note: Shift is the game's sprint/zoom — holding it for the combo can blip those; Ctrl is the clean alternative if it annoys.
- **Keyboard look (user's design)**: arrows turn the camera in fixed steps (15° horizontal, 5° vertical), **Ctrl+any arrow levels the view** ("View leveled."). Vertical announces pitch ("Up 10 degrees.") — archery arcs by ear. `CameraBearing` public setter; **`CameraElevation` setter is PRIVATE** → reflection via `PropertyInfo.SetMethod` (logged honest failure if it vanishes); clamped to the game's own limits (−1.3659 to +1.122 rad, decompile line-verified). Pitch SIGN (positive=up) is an assumption — flip one constant if field test says inverted.

**Combat design (researched, decompile-verified, NOT yet built — awaiting user green-light)**: melee attacks are exactly 4 directions as the user said. `Agent.MovementFlags` (`Agent.MovementControlFlag : uint`) is the whole combat input surface: AttackLeft=0x40, AttackRight=0x80, AttackUp=0x100 (overhead), AttackDown=0x200 (thrust), DefendLeft/Right/Up/Down=0x400–0x2000, DefendAuto=0x4000, DefendBlock=0x8000, Action=0x10000. `MissionMainAgentController.ControlTick()` (private, called from its public `OnPreMissionTick`) **clears and rebuilds the flags from input every tick** — so injected flags must be OR'd in a **Harmony postfix on `MissionMainAgentController.OnPreMissionTick`** (the input path has no event/MVVM surface; narrow patch justified per project rules). The controller already honors a native auto-block model (`ManagedOptions` ControlBlockDirection=auto + `MissionGameModels.Current.AutoBlockModel`). Proposed keys (user's): J=left swing, L=right swing, I=overhead, K=thrust — hold-to-keep-attacking; for ranged the SAME keys draw while held and fire on release. Single block key proposed (H, hold, ORs `Agent.GetDefendMovementFlag()` — the game's own current/auto direction; directional blocks later if wanted).

## Field round 4: N now pitches at the target (2026-07-17, 201 tests, deployed)

User-confirmed working: categories, arrow look + Ctrl-level, pickup announcements, focus item names — and the field insight that **item interaction requires precise aim** (they tilted down until the item name announced, then F). Their 5.1 note (N sets direction but not elevation) is fixed: **`TurnToTarget` now also computes pitch** — `atan2(targetZ − eyeZ, horizontalDistance)` from **`Agent.GetEyeGlobalPosition()`** (public; MissionScreen itself uses it for camera follow) — and the applier sets `CameraElevation` (clamped to game limits) alongside `CameraBearing`. Pressing N on an Items-category target now aims the camera at it precisely enough for the focus raycast → name announces → F picks it up: the user's manual workaround, automated. Pitch sign convention (positive = up) was field-confirmed via the arrow keys. `NavPlayerState` gained optional `EyeZ` (NaN → falls back to Z); facing applier signature is now (dirX, dirY, pitchRadians).

## Combat keys + ranged aim readout shipped (2026-07-17, 204 tests, deployed; awaiting field test)

User green-lit the combat design after field round 5 (N+pitch confirmed working for items; the physical mouse likely jostles aim during fire, which keyboard fire removes).

- **`CombatInputPatches`** — the mod's second Harmony patch (justified: the input path has no event/MVVM surface): postfix on `MissionMainAgentController.OnPreMissionTick` ORs flags into `Agent.Main.MovementFlags` AFTER the controller's per-tick clear+rebuild. **J/L/I/K = AttackLeft/AttackRight/AttackUp(overhead)/AttackDown(thrust), H = `GetDefendMovementFlag()`** (the game's current/auto block direction — pairs with the native auto-block option). Hold = keep attacking / keep drawing ranged; release = fire. Gated on live agent + no narration context; log-once guard.
- **Ranged aim readout (user's request)**: `ComposeTarget` gained optional `eyeZ`/`aimPitchRadians` — appends **"aim N degrees up/down"** (the tilt needed to put the aim on the target line) when the aim is known and ≥2° off. `NavPlayerState.AimPitch` = asin(LookDirection.z), supplied by the behavior. Cycling/M announcements now teach arrow-drop compensation per distance (at 30 m, 2 degrees up).
- **Shift+arrows = fine look steps** (5° horizontal, 1° vertical; bare arrows stay 15°/5°); pitch readout now exact ("Up 1 degree." instead of "Level." under 3°).
- **Wield announcements**: `Agent.OnMainAgentWieldedItemChange` (public delegate field, subscribed via `OnAgentControllerSetToPlayer`, unsubscribed on remove) → "Wielding Hunting Bow." / "Hands empty." — answers whether the weapon switched, for scroll/Numpad switching too.

## Field round 6: bow training COMPLETED; reach-pickup, equipment readout, hold-to-turn (2026-07-17, 209 tests, deployed)

**Milestone: the user finished the entire bow target section** (trial-and-error arc learning — the "aim N degrees up/down" readout plus 1-2 degrees extra for ballistic drop), plus partial crossbow. Round 6 findings → shipped:

- **P = pick up nearest item within 3 m** — uses the game's own equip path `Agent.OnItemPickup(SpawnedItemEntity, EquipmentIndex.None, out _)` (the very call TutorialArea.EquipWeaponsToPlayer makes); success announces via the existing pickup event; "Nothing in reach." otherwise. Answers the friction of aiming precisely at items wholesale.
- **Y = equipment readout on demand**: `Agent.WieldedWeapon` / `WieldedOffhandWeapon` (both public MissionWeapon) → "Wielding X, N remaining. Offhand: Y." (`Amount : short` spoken when >1 — thrown stacks/loaded bolts).
- **Hold-to-turn (user request)**: new pure `HoldRepeatTracker` (TDD): press = one step, holding past 0.35 s = continuous rate (60°/s turn, 20°/s tilt; Shift = 20°/s / 5°/s fine), release after a hold announces final pitch once. Ctrl+arrow still levels.
- **Item/wield events now Debug-logged** — the user's question whether the melee weapon was actually picked up is answerable from the log next round.
- **Melee hold semantics explained (not a bug)**: holding an attack key = the game's windup-hold (release strikes); tap = immediate swing. Matches native mouse behavior; auto-repeat pulsing deliberately not added unless requested.

## Field round 7: the sheathed-weapon mystery + the Y-chat trap (2026-07-18, 209 tests, deployed)

The new item-event Debug logging paid off immediately — the session log answered directly whether the user's pickups worked: P pickups DID work; the weapon wielded for a split second, then went to the **sheath** ("Wield change: hands empty" right after pickup). Y's "Hands empty" was truthful. Two root causes, two corrections:

- **KEY-INVENTORY CORRECTION: T and Y are BOUND — `ChatLogHotKeyCategory` (T = all chat, Y = team chat) — and the SP chat input box captures the whole keyboard** (the character does not move after Y; Escape closes it). The earlier free-key scan missed this category. Free letters are now: J K L I P N M (ours), H (block), **B Q** (ours now), C (photo-mode caveat, still free).
- **B = wield next weapon** — `Agent.WieldNextWeapon(HandIndex.MainHand)` (public, the scroll-wheel cycle; default WithAnimation); "No weapons carried." when slots 0-3 empty (verified `Equipment[EquipmentIndex]` indexer). **CORRECTION (2026-07-18): NVDA intercepts the numpad only with NumLock OFF** — with NumLock on, the game's Numpad 1-4 work normally; B remains the convenience path. **Q = equipment readout** (was Y, moved off the chat key).
- **Silent-key feedback (user request: all buttons announced)**: F with nothing focused → "Nothing to interact." (focus tracked via OnFocusGained/OnFocusLost); X/G with empty hands → "Hands empty."; Z/CapsLock → stance announced next tick from `Agent.CrouchMode`/`WalkMode` (public getters, state settles after the controller's tick) → "Crouching, walking."; R → "Camera switched."
- **Melee objective not advancing, explained**: sub-trainings start at the rack's `TrainingIcon` (a UsableMachine with a pickup-animation standing point) — navigate to the "…training" POI target and press **F** on it; P-grabbing the display weapons directly never activates the session. The bow section worked because the user F-selected the rack there.

## Field round 8: the training field CONFISCATES weapons — Q/B were always right (2026-07-18, 209 tests, deployed)

**Decompile-proven root cause of the entire "hands empty" saga**: `TrainingFieldMissionController.CheckMainAgentEquipment()` → **`if (_trainingSubTypeIndex == -1) RemoveAllWeaponsFromMainAgent();`** — while no rack training is active, the field strips every weapon, every check. The log showed each P-pickup succeeding then "hands empty" 2 ms later. On this mission the ONLY way to stay armed is **F on a rack's TrainingIcon** (activates the session; the game then equips and protects the allowed set). P/B/Q behave normally in ordinary missions. Shipped this round:

- **Per-key empty-hand wordings** (user 1.1): G → "Nothing to drop.", X → "No weapon in hand." (was a shared "Hands empty.").
- **Q now reads hands AND carried slots**: "Wielding X, N remaining. Offhand: Y. Carrying: Z." / "Hands empty. Carrying nothing." — sheathed state is never invisible again (and the field's confiscation is audible truth).
- **F1–F9 labeled** (user 3): "Battle orders, not narrated yet." — the honest placeholder until the order-system milestone.
- Remaining unlabeled mission keys, deliberate: Space/E (physical, audible in-game), Tab (scoreboard hold — future registration), U (EquipmentSwitch — function unverified), digits 0–8 (order groups, only meaningful inside the order UI).

## Field round 9: melee training progressing; H upgraded to TRUE auto-block (2026-07-18, 209 tests; deploy pending game close)

User completed one- and two-handed rack trainings (the F-on-rack-icon flow clicked) and reached the trainer's "defend from the left" objective — which exposed that our H key only mirrored the controller's MANUAL defend path (`GetDefendMovementFlag`), while the auto-matching lives in a separate branch keyed to the real defend button. Fixed: `ComputeDefendFlag` now mirrors the controller's auto branch verbatim — when **"Control Block Direction" = Auto (config value 2)** and `MissionGameModels.Current.AutoBlockModel` exists, `GetBlockDirection(Mission)` picks the direction (UsageDirection 2→DefendRight 0x800, 3→DefendLeft 0x400, 0→DefendUp 0x1000, 1→DefendDown 0x2000; no direction = no block, like the game); other settings fall back to `GetDefendMovementFlag`. **`ManagedOptions` lives in TaleWorlds.MountAndBlade (NOT Core/Engine.Options)** — enum nested `ManagedOptions.ManagedOptionsType`.

**Settings decoded for the user**: "Attack Direction Control: By Look Direction" governs mouse attacks only (irrelevant — J/L/I/K set direction explicitly); "Control Block Direction: Auto (Only in SP)" (3 of 3) = the official SP assist our H now leverages — **recommended setting for blind play**; the defense objectives = hold block while the trainer's announced-direction attack lands (directional blocking, not a parry system).

Deploy note: the game was running during deploy (Tolk DLLs + mod DLL locked) — a background watcher redeploys automatically when the game exits.

## Field round 10: MELEE TRAINING COMPLETED; player guide written (2026-07-18)

**User completed the one-handed and two-handed melee tutorials** — the full loop (rack selection, wielding, directional attacks, auto-block defense) works. Advanced melee (moving opponents) needs more than speech; **user's design idea recorded as a future milestone: audio beacons on enemies when they attack** — fits the original architecture's `SpatialAudioService` concept (stereo pan + pitch cues; Tolk speech is mono, so this needs an audio backend — design when tackled, much later per user).

**`PLAYING.md` created (user request): the canonical player-facing guide** — setup, recommended Auto-block setting, all keys, combat system, the training-field walkthrough (including the confiscation rule and the archery arc technique), keys-to-avoid (T/Y chat, O cheer, NVDA-owned numpad), troubleshooting, known gaps. Written screen-reader-first (heading navigation, no em dashes — they announce as "dash"). README's keymap table replaced with a pointer to PLAYING.md (single source of truth). **Keep PLAYING.md updated whenever keys or behaviors change** — it is the mod's user manual for an eventual release.

## MAP TRAVEL SHIPPED (2026-07-18, 235 tests, deployed; awaiting in-game test) + the panels plan

The standing design conversation, resolved and built. **Keyboard travel on the campaign map**, mirroring the proven mission pattern: `]`/`[` cycle destinations nearest-first ("Poros, southeast, about 2 hours away, 3 of 12" — absolute 8-way compass since the map has fixed north, ETA from live `MobileParty.Speed`), Shift+brackets categories (fixed rank Towns/Castles/Villages), M repeats, **G travels, Shift+G stops** (announce "Holding position."). Travel-start announcement appends "Time is paused, press Space to start." when stopped.

**Verified before building (decompile)**: the game's own settlement click (SandBox.View `SettlementVisual.OnMapClick`) does exactly `Helpers.NavigationHelper.GetInteractionDataForMainParty(settlement, out canNavigate, out MobileParty.NavigationType, out isTargetingPort)` → `MobileParty.MainParty.SetMoveGoToSettlement(settlement, navType, targetPort)` — our adapter mirrors it verbatim (naval-aware for the War Sails line). `SetMoveModeHold()` = stop. Positions are **`CampaignVec2`** (naval rework; public `X`/`Y`/`ToVec2`), party `Position`/`Speed` public, `Settlement.All`/`Find(stringId)`/`IsTown/IsCastle/IsVillage`/`GatePosition` all public. Keys `]` `[` M G verified absent from MapHotKeyCategory (map binds: WASD/arrows camera, Q/E rotate, 1-3 speeds, Space, F5, mouse).

**Pieces**: pure `MapTravelComposer` (8-way compass from atan2(east,north), ETA hours<48/days, travel-started with pause hint) + `MapTravelNavigator` (identity-tracked selection, live re-query, honest empty/unavailable/refusal lines) — both offline-tested; seam `IMapTravelProvider` + `MapTravelAdapter`; `MapTravelHotkeys` gated on MapScreen + no narration context. SubModule map-arrival announcement now mentions travel keys.

**The map panels plan (the many menus the user named — next rounds, priority = tutorial quest chain)**: 1. **Inventory/trade** (`SPInventoryVM` — needed to buy grain), 2. **Recruitment** (recruit troops popup), 3. **Party screen**, 4. **SaveLoadVM** (load non-latest saves), then clan/kingdom/quests/character sheet/encyclopedia. Each is a Gauntlet screen → descriptor registrations; expect tabbed/list shapes similar to Options.

## Field round 11: story screens speak, town doors navigable, log rotation (2026-07-18, 238 tests, deployed)

Round findings: travel + unpause worked in the field (split-brother route); the artifact notification dialog read perfectly; but the **"Click to continue" full-screen story screen was silent and blocked time control** (user had to mouse-click), and **town location scenes offered no navigation targets**. Also: the non-split route's "Interactions are limited during tutorial phase" menu line is the game's own quest gating read correctly (not a bug); the family-name dialog is the known text-input gap (typed with no echo — future work). Shipped:

- **`SceneNotificationVM` registered** (movie 'SceneNotification', loads once at boot, content swaps via `ActiveData`; `IsShown` gates visibility; `ExecuteAffirmativeProcess/ExecuteNegativeProcess/ExecuteClose` public — decompile-verified). New **generic modal-overlay mechanic**: `OverlayModalProperty` + `OverlayActivateMethod` on ScreenDescriptor + `NarrationCoordinator.TryActivateModalOverlay()`; NavigationHotkeys routes **Enter with no active context** to it. The story screen now announces "Notice. <title>. Press Enter to continue." on show and Enter dismisses it — no mouse.
- **`PassageNavTargetSource`**: settlement-scene doors ("Door to the tavern", gates) as POI targets — `SandBox.Objects.Usables.Passage : UsableMachine` matched by TYPE NAME on the core base (zero SandBox references), name via `GetDescriptionText` (forwards the standing point's `DescriptionMessage`, decompile-verified). Characters were already sourced; if the user still reports empty towns, read the (now-rotated) log.
- **Log rotation**: `FileLogSink` keeps `BannerlordAccess.prev.log` — field findings span two sessions and the fresh-per-session policy was destroying the first session's evidence.

## Field round 12: the buried-menu gate + the wrong dismisser (2026-07-18, 239 tests, deployed)

Round 11 retest: story screen ANNOUNCED but Enter didn't dismiss; towns still targetless. Both root-caused from the (now-rotated) log:

- **Enter fired — three "Modal overlay dismissed via Enter" log lines — but the screen stayed**: decompile shows `SceneNotificationVM.ExecuteAffirmativeProcess` only fires the positive callback and **never calls `_closeNotification`**; **`ExecuteClose` is the real closer** (it runs `_closeNotification()` + `OnCloseAction`). Registration switched to `ExecuteClose`. If a future button'd scene notification needs affirmative semantics on Enter, revisit (the affirmative path relies on a view trigger we can't reach).
- **Towns: the town `GameMenu` context stays ALIVE at depth 1 underneath location scenes** (log: Menu attached → two missions attach → pause menu stacks at depth 2 → Menu purged only afterwards). `HasActiveNavigation` (count > 0) therefore gated ALL mission keys silent in towns — the sources were never even queried. Fix: **`NarrationCoordinator.HasFocusedNavigation`** — true only when a context's `IsAvailable` layer gate passes (the same `ScreenLayer.IsActive` probe navigation itself uses). Mission behavior, combat patch, and map-travel hotkeys now gate on the focused probe; regular navigation still refuses buried contexts on its own. Also: NavigationHotkeys checks the modal overlay FIRST on Enter (a showing story screen beats any stack state), and the behavior logs a Debug line when the hint window expires with zero targets (with gate state) so an empty town next round is diagnosable at a glance.

## Field round 13: doors named by destination (2026-07-18, 239 tests, deployed)

User confirmed: Enter now dismisses story screens; town/tavern targets and categories navigable (the focused-gate fix held). Their ask — doors should say where they lead — landed as: `PassageUsePoint` sets DescriptionMessage to the generic "Door" (`str_ui_door`), but the sighted player's prompt shows **`ToLocation.DoorName`** ("To the tavern" style) — decompile-verified. `PassageNavTargetSource.DescribePassage` now reads `machine.PilotStandingPoint` (public on core UsableMachine) → type-name check "PassageUsePoint" → reflection `ToLocation` → typed **`TaleWorlds.CampaignSystem.Settlements.Locations.Location.DoorName`** (Location is CampaignSystem — direct cast, only the SandBox passage classes stay reflection/name-matched). DoorName used alone as the target name (distinguishing word first); generic description is the fallback. The user also asked about the Enter-dismiss methodology — answer recorded: generic declarative mechanism (modal property + dismiss method per registration), deliberately NOT a heuristic method scan (guessed invokes could ACT wrongly, e.g. decline a proposal).

## Field round 14: the time-lock mystery made audible (2026-07-18, 241 tests, deployed)

User suspected Space wasn't unpausing (a click was needed before travel worked; F6 kept saying Paused). Root cause, decompile-verified: **`Campaign.TimeControlMode`'s setter is gated — `if (!TimeControlModeLock && ...)` — so while `TimeControlModeLock` (public getter) is up, the game silently swallows Space.** Story screens/forced moments hold that lock; in pre-fix sessions the INVISIBLE SceneNotification held it, and the user's mouse click was dismissing it — the ritual should be gone now that Enter dismisses story screens. Made the whole thing audible (our polling can never eat keys — passive `IsKeyPressed` — so silence always means the game refused):

- **Space/1/2/3 on the map announce the RESULTING state one tick later**: "Paused." / "Time flowing." / **"Time is locked by the game."** (`MapTravelHotkeys` pending-tick pattern; `MapTravelNavigator.AnnounceTimeState`; `MapPartyState.IsTimeLocked` from the adapter).
- **Travel-start hint is lock-aware**: "Time is locked by the game." replaces the now-dishonest "press Space to start" when locked.

## Field round 15: the "StoppablePlay" substring trap — everything said Paused (2026-07-22, 252 tests, deployed)

Horses moved while every announcement insisted "Paused" — the user's report was right. Root cause: **`CampaignTimeControlMode`'s NORMAL play mode is named `StoppablePlay`, and fast-forward is `StoppableFastForward` — both CONTAIN "Stop"**, so the substring paused-check reported Paused during normal play (this, not the lock, was also behind F6's eternal "Paused" — round 14's lock story was real but secondary). Log also showed every G press succeeded ("Travel command issued" ×10) — the game accepted them all; the lying announcements made travel feel refused. Fixes:

- **Pure, tested mode mapping** (`CampaignStatusComposer.DescribeTimeMode`/`IsPausedMode`): only `Stop` and `FastForwardStop` are Paused; `*FastForward*` → Fast forward; else Playing. All seven decompile-verified enum names covered by tests. Both adapters (F6 + map travel) now use it.
- **Space feedback moved behind the context gate** (user 3: escape menu Space said "Paused") — a focused menu owns the keyboard; Space there is not a time command.

## Panels milestone opened: trade screen v1 (2026-07-22, 253 tests, deployed; awaiting field test)

Time-state fix user-confirmed ("works perfectly"). **User directive on keys**: their playthrough found the game's own campaign-panel keys colliding with our mission-cluster letters — decompile-verified the full map: `GenericCampaignPanelsGameKeyCategory` = **B banner, C character, I inventory, N encyclopedia, K kingdom, L clan, J quests, P party, V facegen, U fleet** (campaign map context; our identical letters are mission-gated so they coexist by design). **Per the user: leave our key assignments as-is (pending), build the panel screens first, and only rearrange keys once real conflicts are field-proven — tutorial and main game appear to differ.**

**`SPInventoryVM` registered (movie 'Inventory'), v1 = buying** (the tutorial's buy-grain gateway): left list = other side (merchant/loot/stash), `ItemDescription` + new generic **`ItemTextExtraParts`** mechanic — labeled live value parts `("cost", ItemCost)`, `("stock", ItemCount)`, `("in cart", TransactionCount, skipWhenZero)` → "Grain, cost 12, stock 40[, in cart 1]". Space stages one purchase (`ExecuteBuySingle`); Enter suppressed (the game's native Confirm completes the transaction, `ExecuteCompleteTranstactions`); DynamicAttachHint reads live `RightInventoryOwnerGold` ("Your gold: N"). All members decompile-verified (`SPItemVM : ItemVM` — name/cost live on the base). **Next iterations**: side switch (sell), category filters (`ExecuteFilter*` exist), per-item detail (Space? conflicts with buy — design), then Party/SaveLoad/quests/encyclopedia registrations.

## Field round 16: recruitment popup registered + the quest-order revelation (2026-07-22, 253 tests; deploy pending game close)

The user hit the tutorial's recruit-and-buy step: the recruitment button opened a SILENT screen (log: `RecruitmentVM`, movie 'RecruitmentPopup') while the tutorial hint overlay narrated — and "Buy products" sat disabled. **Decompile of `TutorialPhaseCampaignBehavior.buy_products_village_menu_option_condition` settles the order: the option is enabled only when NOT both tutorial quests are active — RECRUIT FIRST, then buying unlocks.** Not a bug; game design read correctly.

**`RecruitmentVM` registered** via a new generic mechanic: **`ScreenDescriptor.CustomListSource`** (`Func<object, LogService, ListSource?>`) — replaces the reflection factory for shapes it can't express (nested lists). The recruitment source flattens `VolunteerList` (one entry per notable) × `Troops` (skipping `IsTroopEmpty`) into "From <notable.TitleText>: <NameText>, level <Level>, cost <Cost>[, in cart][, needs more relation]"; **Space toggles cart** (troop's own `ExecuteRecruit`/`ExecuteRemoveFromCart`; in-cart troops stay actionable while `CanBeRecruited` false marks others ", disabled"); Enter/Escape native (view maps Confirm→`ExecuteDone`, Exit→`ForceQuit` — decompile-verified); DynamicAttachHint reads live `TotalWealth`. Also logged for later: `SettlementMenuOverlayVM` (movie 'SettlementOverlay') unregistered.

## Field round 17: people panel + focus cycling; trade cart myth corrected (2026-07-22, 256 tests, deployed)

User field notes on the recruit/trade round, all root-caused:

- **"level Level: 21" duplication**: `RecruitVolunteerTroopVM.Level` is a pre-formatted display string — our "level " prefix removed.
- **Trade "in cart 22" mirrored stock**: `SPItemVM.TransactionCount` is the transfer-amount SPINNER (defaults to the full stack), NOT a pending cart — and purchases via `ExecuteBuySingle` are IMMEDIATE (the transaction log's Reset exists for undo, Done just closes). Part removed; hint now says "Space buys one at once. Enter or Escape closes." Stock dropping on the re-read is the receipt.
- **Recruit cart-state doubt (user 1.2)**: composition already appends ", in cart" from live `IsInCart`; a Debug log now records each toggle (`Recruit toggle: <method> on <name>; IsInCart now <bool>`) so the next session's log settles whether the flag flips.
- **NEW GENERIC MECHANIC — auxiliary contexts + Tab focus cycling**: `ScreenDescriptor.IsAuxiliary` attaches a context BELOW the current top, silently (the primary keeps the arrows); `NarrationCoordinator._focusOffset` + `CycleContextFocus` make **Tab cycle focus across stacked available contexts** (falls back from the tabbed-options path when the focused context has no tabs; any stack mutation resets focus to top). On focusing an auxiliary panel its AttachHint speaks (quiet attach). First user: **`SettlementMenuOverlayVM` ("People here", movie 'SettlementOverlay')** — CharacterList browse ("NameText, DescriptionText"), **Space talks**: `ExecuteSetAsContextMenuItem` (public on GameMenuPartyItemVM) populates the overlay's public `ContextList`; index 0 is the Conversation action (decompile-verified population order, `StringItemWithEnabledAndHintVM.ExecuteAction`) — invoked when enabled, logged when not. This is the tutorial's "click the headman's portrait" path — village scene entry is locked (`LockTutorialVillageEnter`), so the panel is the only talk route.

## Field round 18: parties on the map, M=face, trade Enter/Escape truth (2026-07-22, 257 tests, deployed)

People panel + trade numbers user-confirmed. Four items:

- **Trade/recruit completion methodology reconfirmed (user 1), decompile-verbatim**: trade Enter→`ExecuteCompleteTranstactions` (KEEPS purchases), **Escape→`ExecuteResetAndCompleteTranstactions(true)` (REVERTS them)** — they are NOT equivalent; the hint now says "Enter completes the trade, Escape cancels it." Recruit: Enter→`ExecuteDone` (pays), Escape→`ForceQuit` (abandons) — hint already truthful. Space paths are the game's own per-item commands (`ExecuteBuySingle`, `ExecuteRecruit`/`ExecuteRemoveFromCart`) — nothing bypassed anywhere.
- **Empty people panel stranded Tab (user 2)**: `CycleContextFocus` now skips contexts whose source has zero items (and stays silent on a full circle back to itself).
- **Parties category on map travel (user 3 — the raider hunt)**: visible mobile parties (`Campaign.Current.MobileParties`, `IsVisible` = the game's own spotting state, so no fog-of-war leak) join as category "Parties" (rank 4); ids "party:StringId"; G engages via the verbatim party-click mirror: same-sea check + `NavigationHelper.CanPlayerNavigateToPosition(out NavigationType)` + `SetMoveEngageParty` (decompile: MobilePartyVisual.OnMapClick). Chasing raiders = Shift+brackets to Parties, brackets to the raider, G.
- **Mission keys (user 4): M = face target (was N), Period = repeat bearing (was M), N freed to the game** (encyclopedia in settlement scenes). The wider J/L/I/K/P panel-key overlap in settlement scenes stays PENDING per the user's earlier directive.

## BATTLE ORDERS NARRATED (2026-08-11, 257 tests, deployed; awaiting field test)

User's ask after the raider hunt worked. The whole system rides on the game's own keys plus **two public STATIC events and one instance event** (all decompile-verified):

- **`OrderItemVM.OnExecuteOrder`** (static `Action<OrderItemVM>`) → "Ordered: {Name}." on every executed order.
- **`OrderSetVM.OnSelectionStateChanged`** (static, (set, isSelected)) → opening a set reads its orders with computed keys "F{i+1} {Name}" (single-order sets skip — they execute directly). `OrderSetVM : OrderItemBaseVM` so sets have `Name`/`IsSelected`; items too (`OrderItemBaseVM.Name/IsActive/IsSelected`).
- **`OrderController.OnSelectedFormationsChanged`** (instance, on `Mission.PlayerTeam.PlayerOrderController` — lazily subscribed in the behavior tick since the team forms after init) → next-tick readout "Commanding: {FormationIndex spelled} {CountOfUnits}, ..." / "No formation selected." (`SelectedFormations : MBReadOnlyList<Formation>`, `Formation.FormationIndex/CountOfUnits` public).
- **`MissionOrderVM` registered as overlay** (BOTH movies 'OrderBar' and 'OrderRadial' bind it — same registration; overlay list dedups by VM instance): attach + Ctrl+O compose "Battle orders. F1 {set}, ... F9 goes back. Digits select formations." from live `OrderSets`.
- All subscriptions unsubscribed in `OnRemoveBehavior` (static handlers would leak across missions). The old F1-F9 placeholder now only speaks ("No battle orders here.") when no 'Orders' overlay is live (`NarrationCoordinator.HasLiveOverlayNamed`).
- Battle-adjacent screens logged and QUEUED: `SPScoreboardVM` (movie 'SPScoreboard'), `SPOrderOfBattleVM` ('OrderOfBattle' deployment), `MissionSpectatorControlVM` ('SpectatorControl').

## Field round 20: scoreboard, death narration, dead-action feedback (2026-08-11, 257 tests, deployed; awaiting field test)

Battle orders user-verified ("works magnificently"). This round, their three asks:

- **`SPScoreboardVM` registered as overlay** (movie 'SPScoreboard', loads at battle start): composer speaks only when `ShowScoreboard` (Tab hold → live snapshot) or `IsOver` ("Battle over. {BattleResult}" + both sides). Sides labeled via `IsPlayerSide`; numbers from `Side.Score` (`SPScoreboardStatsVM.Remaining/Dead/Wounded` — decompile-verified). ReannounceOnPropertyChange: IsOver/ShowScoreboard/BattleResult.
- **Death narration**: `MissionBehavior.OnAgentRemoved` — player detected via `Agent.IsMainAgent` (`=> this == Main`) OR reference-equality with our tracked agent (belt-and-braces if Main nulls first). "You are struck down."/"You are knocked unconscious." + " By {affector.Name}." when known.
- **Dead-action feedback**: the OnMissionTick dead/absent-agent early-return now announces "You are down. The battle continues." on our personal-action key edges (brackets/M/Period/P/B/Q/F/G/X) — gated on having HAD an agent (`_wieldSubscribedAgent != null`) so mission loading stays silent, and on no narration context. Orders (F1-F9, digits) and arrows deliberately keep working — the game allows commanding after death.

## Field round 21: party screen, announce logging, travel diagnostics (2026-08-11, 257 tests, deployed)

Scoreboard + death narration user-confirmed. Round findings and the two reported bugs:

- **`PartyVM` registered (movie 'PartyScreen')** — the post-battle prisoners/rescue flow (user 3): four rosters (`OtherPartyTroops/OtherPartyPrisoners/MainPartyTroops/MainPartyPrisoners`, items `PartyCharacterVM.Name/Number`) flattened with section labels ("Their prisoners: ..."), **Space = `ExecuteTransferSingle`** (one across, decompile-verified), Enter/Escape native, the leave-behind inquiry already narrated. Loot screen (user 4) confirmed = SPInventoryVM (same registration; "Trade" wording noted as polish).
- **Every spoken line now Debug-logged** (`ScreenReaderService`: "Spoke [priority]: text") — field reports of what was (or wasn't) said become evidence; with log rotation this covers two sessions.
- **Bug 2 (G refuses after map movement): the logs PROVE every G was accepted** ("Engage/Travel command issued" ×8 in the reported window) — the game took the command and the party still didn't move. Commands now log campaign state (`mode=`, `lock=`, **`mapEvent=`** via `MobileParty.MainParty.MapEvent != null`) and refusal branches log too. Prime suspect: a lingering map event pinning the party post-battle. Next session's log settles it.
- **Bug 1 (Continue Campaign restarts menu music briefly)**: we touch no audio anywhere; most likely the game's own load flow re-initializing the menu. Low priority; watch the (now-logged) screen timeline during Continue for confirmation.

## Field round 22: BOTH BUGS SOLVED from the logs (2026-08-11, 264 tests, deployed)

The new diagnostics paid for themselves in one round:

- **Bug 2 (frozen G) root-caused — the post-battle FORCED MARCH**: the log showed engage commands accepted at `mode=UnstoppablePlay, lock=False, mapEvent=False` while the party's bearing to the target flipped (northeast→northwest) and the ETA GREW (1h→2h within 200 ms) — the game was driving the party away (post-battle escape); move commands are accepted then overridden every tick. Reload = no escape state = works, matching the user's repro exactly. Fix: `CampaignStatusComposer.IsForcedTimeMode` (Unstoppable* modes = the game is driving), `MapPartyState.IsMovementForced`, and G during it announces **"Your party is not under your control right now. Try again when it moves freely."** instead of the "Traveling to" lie; Space feedback says "Time flowing. It cannot be paused right now."
- **Bug 1 (Continue music) exonerated, then CLOSED with the mechanism (retest + decompile)**: `MBMusicManager` has only Campaign/Battle modes (`ActivateCampaignMode`/`ActivateBattleMode`/`DeactivateCurrentMode`) — **menu music is the native default whenever no mode is active**. Continue → `CleanAndPushState(GameLoadingState)` → no active music mode during the load → the engine's default (menu track) plays until the campaign activates its mode. Structural vanilla behavior, same for mouse users; not fixable from our side without altering game behavior. CLOSED.
- Party screen user-confirmed on the map AND in the post-battle prisoners flow ("Your troops: Polmarc, 1, 1 of 3" visible in the spoken-line log — the new logging also proved itself).

## Field round 23: THE USER WAS RIGHT — arrows steer the party; the stuck flag found (2026-08-11, 264 tests, deployed)

The user re-reproduced the frozen G on a FRESH load with no battle — killing the forced-march theory as the primary cause and vindicating their original observation that an arrow press breaks G. Root cause, decompile-verbatim:

- **Arrow keys on the campaign map are `PartyMoveUp/Down/Left/Right` — DIRECT PARTY STEERING** (camera pan is WASD; my earlier map-key summary had this wrong). Steering sets **`MobileParty.ForceAiNoPathMode = true`** and issues `SetMoveGoToPoint(position + step)` per tick.
- **On release, `MapCameraView` re-issues `SetMoveGoToPoint(current position)` EVERY TICK while the flag stays up — and never clears the flag.** Any travel/engage command gets accepted and stomped one tick later ("go to where you already are"), forever. The game's own MOUSE click handler clears the flag (`MapScreen`: `ForceAiNoPathMode = false`) — which is why sighted players never see the bug.
- **Fix**: the adapter now clears `ForceAiNoPathMode = false` before `SetMoveGoToSettlement`/`SetMoveEngageParty`/`SetMoveModeHold`, mirroring the click handler. One line, game's own idiom.
- **Silver lining documented in PLAYING.md**: arrow-steering is a real accessibility asset — direct party driving that pairs with the compass bearings. G and arrows now hand control back and forth cleanly.
- Round-22's forced-march narration stays (truthful for genuine Unstoppable states — escape/army); the UnstoppablePlay seen in the freeze logs likely came from hostiles closing in, a separate phenomenon.

## Save/load screen + the Left/Right drill design (2026-08-11, 266 tests, deployed; awaiting field test)

The user's requested divergence AND their proposed design philosophy, shipped together:

- **NEW GENERIC MECHANICS**: `ListSource.AdjustAt` (custom sources own Left/Right; the coordinator wires it into the context) + `ScreenDescriptor.AdjustRebuildsList` (a non-null adjust result rebuilds the navigator — the list now shows a different LEVEL, browsing restarts) + `ScreenDescriptor.ItemFocusMethod` (a per-item method invoked on focus via tolerant `TryInvokeParameterlessMethod` — quietly skipped for items lacking it). Together: **Right drills into a group, Left comes back, and focus drives the game's own selection.**
- **`SaveLoadVM` registered** (SandBox.ViewModelCollection.SaveLoad, movie 'SaveLoadScreen'; used by main-menu Saved Games AND in-game Save/Save As/Load — `IsSaving` distinguishes, hint adapts): campaigns level ("{CharacterNameText}, N saves" from the group's first save; empty groups skipped) → Right → saves level ("{NameText}, level {LevelText}, {GameTimeText}, saved {RealTimeText1 RealTimeText2}[, corrupted]"). **Browsing invokes `ExecuteSelection`** so the game's native keys act on the focused save: Enter = load/overwrite (decompile: view maps Confirm; `ExecuteSaveLoad` self-guards corrupted and shows its own inquiries), **Delete = the game's own delete** (view maps it; confirm inquiry narrated). Space = `ExecuteSaveLoad` direct. Enter suppressed on our side.
- The user's broader idea recorded: Left/Right as the general sub-menu/tree navigation philosophy for future grouped screens (encyclopedia, clan…).

## Field round 24: map conversations narrated (2026-08-11, 267 tests, deployed)

Save/load user-confirmed. The rescued-merchant dialog on the WORLD MAP was silent with travel keys still live — the log named it: **`MapConversationVM` (movie 'MapConversation', TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapConversation)**, a host that **wraps the very same `MissionConversationVM`** we already narrate (public `DialogController` property). Fixes:

- **`ReflectionAccess.ReadProperty` gained universal dotted-path support** ("DialogController.DialogText" walks nested VMs; null mid-chain = silent default, missing property = warning) — AnnounceProperties/extra-parts/hints all benefit.
- **MapConversationVM registered** mirroring the scene-conversation shape through dotted paths: announce speaker+line, `ChildViewModelProperties=["DialogController"]` routes the inner VM's DialogText changes, answers list via "DialogController.AnswerList", digits choose, Enter/Space native continue. Registration itself also fixes the travel-keys-live-over-dialog issue (context gates HasFocusedNavigation).
- Also logged and queued: `QuestsVM` (movie 'QuestsScreen') — the user opened the quest journal; next panel registration.

## UI click sounds: mechanism explained, SHIPPED and user-confirmed (2026-08-11)

User diagnostic: mouse clicks play the game's button sounds; our invocations often don't. Mechanism (decompile-verified): sounds live in the widget layer (pointer-event audio) and the view layer (`UISoundsHelper.PlayUISound` calls around actions, e.g. inventory Escape plays "event:/ui/default", settlement click plays "event:/ui/campaign/click_settlement") — our reflection path enters at the ViewModel, below both. Native-key flows we defer to (Enter/Escape/Delete) DO sound via the view's hotkey handler; game-side effects (coins, equip) sound from below the VM. **Shipped (user-confirmed: it works well and makes the game feel more responsive)**: coordinator takes an optional activation-sound callback (tests stay game-free); SubModule passes `TaleWorlds.MountAndBlade.View.UISoundsHelper` (static, in the already-referenced View assembly, catalogs DefaultSounds/PanelSounds) "event:/ui/default" played on every SUCCESSFUL activation (Space/digits/our Enter paths); refused activations stay silent; native-key flows untouched (they already sound). Layer choice recorded: widget invocation = fragile per-screen trees (absent for virtualized rows); view layer lacks per-item granularity; VM + the view layer's own sound call is the stable pair.

## Quest journal registered (2026-08-11, 268 tests, deployed; awaiting field test)

`QuestsVM` (movie 'QuestsScreen', J on the map) — the drill design's second user: quests flattened (Active then Old with section labels; line = Name, RemainingDaysTextCombined, main quest/tracked/completed flags) → Right → the quest's `Stages` log entries ("{DateText}. {DescriptionText}") → Left back. `ItemFocusMethod=ExecuteSelection` syncs the game's detail panel; **Space = `ExecuteToggleQuestTrack`** with `AnnounceCurrentAfterActivate` re-reading the tracked state; Enter suppressed (native Done). All members decompile-verified.

## Field round 25: hideout travel + quest-target travel + typed-text echo (2026-08-12, 309 tests, deployed; awaiting field test)

Quest journal user-confirmed working (a design tweak may come later, user's note). Their diagnostic: the story revealed Radagos' hideout after the raider parties, but nothing could reach it. Root cause decompile-verified (`FindHideoutTutorialQuest`): the quest sets `IsSpotted`/`IsVisible`, names the settlement "Radagos' Hideout", tracks it via `QuestBase.AddTrackedObject`, and pans the camera for sighted players — but the map entity is unmarked rocks near a floating label (Steam-thread confirmed sighted players hunt it by hover), and OUR travel categories never listed hideouts. User directive: do both, and address the text editor gap. Shipped:

- **Hideouts travel category**: `Settlement.IsHideout` gated on the game's own `Hideout.IsSpotted && Settlement.IsVisible` (no fog-of-war leak) — same settlement-travel path as towns. Rank 4 after Parties.
- **Quest targets travel category (generic)**: **`Campaign.Current.QuestManager.TrackedObjects` is PUBLIC** (`MBReadOnlyDictionary<ITrackableCampaignObject, List<QuestBase>>`) — every tracked quest objective becomes a destination carrying its quest's Title ("for Find the Hideout of..."). Settlements travel, parties engage, heroes resolve at G time to their live settlement/party (`Hero.AllAliveHeroes`); heroes inside the main party and unknown target types skipped (logged). Filtered by `QuestBase.IsTrackEnabled` — **the journal's Space toggle now also controls this travel list**. Rank 5 (Shift+[ from Towns = one press). Composer gained the optional "for {quest}" detail part; quest-target ids wear a "quest:" prefix (unique vs the plain categories).
- **Typed-text echo (the user's must)**: `TextQueryPopUpVM` registered (derived beats the PopUpBaseVM base). Decompile-verified: its `InputText` setter fires the string-typed change event per keystroke AND runs the validator into `DoneButtonDisabledReasonHint.HintText` — which is a public **FIELD** of type TextObject on HintViewModel. New generic mechanics: `TextEchoProperty`/`TextEchoObfuscatedProperty`/`TextEchoValidationProperty` on ScreenDescriptor; pure `TextEchoComposer` (common prefix/suffix diff → typed char by name [space/period/comma/apostrophe/dash/underscore, everything else as itself], deletions as "x deleted.", pastes spoken whole, replacements speak the new core; **obfuscated fields never echo**); coordinator seeds the diff base at attach (pre-filled defaults not replayed), echoes at Interrupt (bypasses the dedup window — repeated characters both speak), validator reason spoken once on appear/change. `ReflectionAccess.ReadProperty` gained a public/non-public FIELD fallback + `ReadPropertyAsText` (TextObject → ToString), so dotted paths now cross fields.
- **Disabled reasons**: `ListSource.DisabledReasonAt` + `ScreenDescriptor.ItemDisabledDetailProperty` → ", disabled: reason" on browse AND on refused activation (trailing period trimmed). GameMenu registration reads `"ItemHint.HintText"` — `GameMenuItemVM.Refresh()` rewrites that hint with the live tooltip every menu refresh (decompile-verified), so the hideout's "You are not strong enough to attack. Recruit more troops from the village." now speaks.
- **`BannerEditorVM` registered** (announce-only, movie 'BannerEditor'): pushed after post-victory clan naming (`SelectClanName` → `BannerEditorState`); the view maps Confirm→`ExecuteDone` / Exit→`ExecuteCancel` natively — Enter accepts the default banner. Also serves the character-creation banner stage (same VM).
- **Post-victory flow verified from decompile ahead of the field test**: Attack requires ≥4 party members (tooltip narrated now); assault mission → Radagos conversation (duel, or men-attack with a no-men clickable condition — digit answers); defeat/retreat = scripted rescue + heal + retry inquiry (narrated); victory → chest menu (narrated) → brother conversation → family-name inquiry (echoed now) → banner editor (Enter). PLAYING.md gained a full "Finishing the tutorial: Radagos' hideout" walkthrough, the typing section, and the new categories.

## Field round 26: numpad combat cluster (2026-08-12, 309 tests, deployed)

Round-25 hideout/quest-target travel user-confirmed ("works perfectly"). User explored the numpad (observed: nothing in battle) and proposed Numpad 4/5/6/8 as attack keys. Full decompile sweep of every hotkey category settled the numpad map: **CombatHotKeyCategory binds Numpad1-4 = EquipWeapon1-4 (direct slot switching — works today with wield announcements) and NumpadPlus/Minus = camera zoom; MissionOrderHotkeyCategory has ZERO numpad (formation digits are top-row only — why battle numpad felt dead); map/inventory/party/crafting/army categories: zero numpad; NumpadEnter = Confirm alternate in conversations/panels (we already poll it as Enter).** The proposed Numpad4 would double-act as the weapon-slot-4 switch (unsuppressable — our reads are deliberately passive), so the cluster shifted one row up; user approved:

- **Numpad7 = swing left, Numpad8 = overhead, Numpad9 = swing right, Numpad5 = thrust, Numpad0 = hold to block** — added in `CombatInputPatches` as equivalents; **letters J/L/I/K/H kept** (user choice: both sets live; numpad-less keyboards + NumLock-off moments).
- **NumLock must be ON** for any numpad play (NVDA consumes the numpad with it off — the round-7 finding, now load-bearing; noted in PLAYING.md).
- PLAYING.md combat section rewritten for both clusters + Numpad1-4 documented as a feature; fixed three stale guide lines (two leftover "press N to face" from before the round-18 M remap, and the F1-F9 "not narrated yet" bullet contradicting the shipped battle orders).
- Free-key inventory correction: numpad **7/8/9/5/0 now ours**; still free: Numpad6, NumpadPeriod (Numpad1-4/Plus/Minus = game's).

## Round 27: clan screen + encyclopedia registered (2026-08-12, 309 tests, deployed; awaiting field test)

Rounds 25/26 user-confirmed: numpad combat keys "work perfectly", text echo "works perfectly". User picked encyclopedia (N) + clan (L) next. All decompile-verified before registration:

- **Clan screen** (`ClanManagementVM`, movie 'ClanScreen', SandBox.GauntletUI.GauntletClanScreen): native keys are Confirm→CloseClanScreen AND Exit→close (both close!), plus the game's own SwitchToNext/PreviousTab hotkeys. The four tab VMs hang off the host (`ClanMembers`/`ClanParties`/`ClanFiefs`/`ClanIncome`, each with MULTIPLE lists). Registered via the party-roster flatten pattern — `CreateClanSource` walks ten dotted list paths (Family, Companions, Parties, Caravans, Garrisons, Fiefs=Settlements, Castles, Workshops=Incomes, SupporterGroups, Alleys) with per-section detail props (LocationText/CurrentActionText; PartySizeText/PartyLocationText/InArmyText; Location/IncomeValueText; TotalInfluence). Live re-query = the game's own tab switching needs no mirroring. Read-only v1; SuppressEnterActivation (Confirm closes natively). Announce: Name/CurrentRenownText/CurrentGoldText.
- **Encyclopedia** (SandBox.GauntletUI.Encyclopedia.EncyclopediaData): **every page swap is a real LoadMovie/ReleaseMovie pair** on its own VM — movies 'EncyclopediaHome' (EncyclopediaHomeVM), 'EncyclopediaItemList' (EncyclopediaListVM), per-type detail movies via GetViewFullyQualifiedName, 'EncyclopediaBar' (EncyclopediaNavigatorVM, loads once) — so pages are ordinary context swaps, zero new mechanics. **No native Confirm mapping** in the encyclopedia view → our Enter safely activates links (`ListTypeVM.Execute()`, `EncyclopediaListItemVM.Execute()`). Registered: home (Lists/Name/Execute), list page (Items/Name + ComparedValue extra part/Execute), and six detail pages announce-only (Concept TitleText+DescriptionText; Hero NameText+InformationText+LastSeenText; Clan & Faction NameText+DescriptorText+InformationText; Settlement NameText+CultureText+OwnerText+InformationText; Unit NameText+DescriptionText) — arrows re-read (list-less re-read path). Registry base-type-walk note: EncyclopediaListVM : EncyclopediaPageVM, so the list registration must stay at the DERIVED type (it is).
- **Deferred, named**: encyclopedia search (`EncyclopediaNavigatorVM.SearchText` fires string change events — text-echo-ready, but the field needs widget focus with no known keyboard path; the bar also has ExecuteBack/ExecuteForward as candidate keys), filters/sort controllers, detail-page sub-lists (family/members/troop trees — EncyclopediaListItemVM-shaped, future drill candidates), clan actions (ClanLordItemVM has ExecuteTalk/roles; ClanCardSelectionPopupVM for role popups).

## Field round 28: encyclopedia Left-goes-back via the companion mechanic (2026-08-12, 316 tests, deployed)

Encyclopedia field report: opening categories and reading articles works — but there was **no way back** (the back button lives in the navigator bar, mouse-only; Escape-and-reopen resumed the same page). User suggested Left arrow; shipped as a new generic mechanic:

- **Companions**: `ScreenDescriptor.CompanionName` registers a VM as a silent named companion — no context, no speech, reachable by name; tracked with the same IsAlive purge + release handling (`EncyclopediaNavigatorVM` → "EncyclopediaBar").
- **`BackCompanionName`/`BackMethod`/`BackEnabledProperty`**: Left (before any adjust/drill handling, only when declared) invokes the companion's method — encyclopedia pages wire `ExecuteBack` gated on `IsBackEnabled`. Success is silent (the restored page announces itself via the movie swap) + activation click; disabled/missing → "Nothing to go back to." Drill screens (quests/saves) unaffected — they don't declare it.
- All eight encyclopedia registrations carry the back wiring + updated hints ("Left goes back a page"). Candidate v2: Right = ExecuteForward, Home key = ExecuteHome.

## Round 29: encyclopedia pages became a walkable graph (2026-08-12, 324 tests, deployed)

Left-goes-back user-confirmed. Their next asks, both shipped: Right opens entries, and — their design — **the bar's Forward button becomes the first entry ON the article, as the foundation for article links** (several things on one article page). New generic mechanics (TDD, 8 new tests):

- **`RightActivatesItem`** on ScreenDescriptor: Right activates the focused item like Enter (drill-into metaphor), opt-in; runs before the adjust path, so value-adjust screens are untouched.
- **`CompanionListEntries`** (`(Label, Companion, Method, EnabledProperty)[]`): control entries prepended to the navigable list, activated via the named companion — live-checked (dead/missing companion or false enabled-flag → ", disabled" + refusal). The coordinator wraps whatever source exists (custom, factory, or none — a page with no list still gets a browsable control list).
- **Article pages now carry a real page list**: `CreateEncyclopediaPageSource` flattens per-page sections with shapes — "link" (NameText/ExecuteLink — heroes, clans, kingdoms, settlements all navigable; `EncyclopediaFamilyMemberVM : HeroVM` so family rows add Role), "pair" (Definition: Value — hero Stats, ClanInfo), "history" (time: event), "stat" (settlement facts), scalars (Leader/Owner/Faction/ParentKingdom/BoundSettlement as "Label: name" single entries). Hero/clan/kingdom/settlement pages get full section maps; concept/unit pages get the Forward entry only (inline text links + troop trees deferred).
- The encyclopedia is now a connected browsable graph: hero → clan → fiefs → notables → onward, all by arrows + Enter/Right + Left-back.

## Round 30: the header position, Home/End, and focus-reset (2026-08-12, 334 tests, deployed)

User's three-part menu design, all shipped (10 new tests):

1. **The screen's text is now a real POSITION above the first item** (was: the Up-past-top gesture). Up from item 1 — or from a fresh screen — lands ON the header and reads the context (no hint); Down re-enters at "1 of X" (numbering unchanged, header never counted); Up at the header stays and re-reads. `ListNavigator.MoveToHeader()` + coordinator MovePrevious rework. List-less screens keep their full re-read (hint included) on every arrow.
2. **Home = jump to the header text from anywhere; End = jump to the last item** (`FocusHeader`/`FocusLast` + `ListNavigator.MoveToLast()`; End goes through AnnounceMoveResult so ItemFocusMethod fires — End on the save screen selects the last save properly). Home/End verified UNBOUND in the panel categories, missions, and map before taking them.
3. **Focus always starts at the top**: verified by CODE that both bracket navigators already reset on category switch (Mission + MapTravel null the selection when it leaves the category — returning to Items starts at nearest, "1 of N"); the one real gap was Tab focus-cycling between stacked contexts remembering positions — now resets the newly-focused panel to its header.

## Round 31: the unmet-hero banner + masked-value speech (2026-08-12, 334 tests, deployed)

Rounds 29-30 user-confirmed ("all work perfectly"). The text "you didn't meet this hero yet" stood on a hero page and went unspoken. Decompile-verified:

- **`EncyclopediaHeroPageVM.InfoHiddenReasonText`** carries the reason (`CampaignUIHelper.IsHeroInformationHidden`); now in the hero page's AnnounceProperties (with **`DeceasedText`** — the death notice — added in the same pass; both read empty and skip when inapplicable).
- **2.1 answered from code**: for unmet heroes the game KEEPS the stat rows but masks values — `Age`/`Occupation`/`Relation` are literally `IsInformationHidden ? "???" : real`, and skills are skipped entirely. The information is withheld by game design until you meet them (the user's earlier silent experience also predated round 29's page lists).
- **Settlement pages have the same concept but NO reason property** (`IsSettlementInformationHidden`'s reason is a local; stats masked with the same indicator) — nothing to announce there beyond the masked values. Clan/kingdom pages: no hidden concept (verified).
- **The mask is `???`** (`str_missing_info_indicator`, Native module_strings) — silent at many screen reader verbosity settings. Encyclopedia pair/stat rows now speak all-question-mark values as **"unknown"** (local to the encyclopedia source, information-preserving).

## Round 32: the deceased-label bug + ENCYCLOPEDIA SEARCH (2026-08-12, 344 tests, deployed)

Round-31 banner/unknown user-confirmed. Their report 1.1 was right — a real bug of ours: **`DeceasedText` is a PERMANENT label** (`str_encyclopedia_deceased`, set for every hero) whose visibility is the separate `IsDead` bool — we announced it unconditionally, so every hero sounded dead. Fix = new generic **gated announce syntax**: `AnnounceProperties` entries may be `"GateBool?Property"` (`"IsDead?DeceasedText"`), spoken only while the gate reads true (BuildAttachParts parses; 2 tests).

**Search shipped (the user's named objective), no widget needed**: decompile revealed **`EncyclopediaNavigatorVM.SearchText`'s SETTER runs the whole search itself** (`RefreshSearch` — lowercases, min 3 chars via `MinCharAmountToShowResults`, fills `SearchResults`); `EncyclopediaSearchResultVM` = `OrgNameText` (clean name; `NameText` carries `<a>` match markup), public FIELD `PageType`, `Execute()` → `GoToLink`. So search is a **synthetic context over the companion**:

- **Slash opens search on any encyclopedia page** (gate: top context's `BackCompanionName` == "EncyclopediaBar"; Slash verified unbound everywhere). Opening clears last time's query. `KnownScreens.EncyclopediaSearch` (public static descriptor): announce SearchText, results list = SearchResults ("OrgNameText, PageType"), Enter/Right opens, TextEchoProperty=SearchText, bare-Space suppressed (Space types).
- **Typing is captured by NavigationHotkeys** (letters a-z, digits, space, apostrophe, hyphen; Backspace deletes; passive polling — the game's own keys are masked by the encyclopedia's focus layer) → `Coordinator.AppendSearchCharacter`/`RemoveLastSearchCharacter` → `EditSearchQuery` writes the property (the game searches) + echoes via TextEchoComposer at Interrupt.
- **Session lifecycle**: `TryOpenCompanionSearch`/`IsSearchOpen`/`CloseSearch` (Slash toggles); **any page load auto-ends the session** (choosing a result → GoToLink → movie swap → the new page announces); context liveness rides the companion's IsAlive (encyclopedia close purges it). 8 tests.

## Round 33: clan screen in depth — actions + the embedded-popup mechanic (2026-08-12, 349 tests, deployed; awaiting field test)

Round-32 user-confirmed (deceased gate verified on the player character's parents vs the character; search "works perfectly"). Their pick: clan in depth. Decompile-verified action surface: `ClanLordItemVM.ExecuteTalk` (gates IsTalkVisible/IsTalkEnabled; also ExecuteRecall/Rename/ShowOnMap for later), `ClanPartyItemVM.ExecuteChangeLeader` (gates ...Visible/Enabled), `ClanSettlementItemVM.ExecuteSendMembers` (IsSendMembersEnabled), `ClanFinanceWorkshopItemVM.ExecuteManageWorkshop` (+ExecuteToggleWarehouseUsage later), `ClanFinanceAlleyItemVM.ExecuteManageAlley`. All the choice flows funnel into **`ClanCardSelectionPopupVM`** (`Title`, `Items` of cards with Title/IsDisabled/IsSelected/`ExecuteSelect()`, live **`ActionResult`** describing the current choice, IsVisible/IsDoneEnabled, ExecuteDone/Cancel) — **embedded in the ClanScreen movie** (never LoadMovie'd), with the screen's own Confirm/Exit acting as the popup's Done/Cancel while visible (GauntletClanScreen decompile).

New generic mechanics (5 tests):
- **`ActivationPopupProperty` + `ActivationPopupDescriptor`**: after a successful item activation, if the declared property's popup reads IsVisible, a **synthetic context** pushes over it (the search-session pattern generalized to embedded popups) — its liveness IS the visibility probe, so native Done/Escape closing the popup purges the context on the next action. Candidate future user: the Options screen's embedded brightness/exposure popups (the long-deferred round-6 gap).
- **`ActivateAnnounceScreenProperties`**: host-level properties announced after item activation (the popup's ActionResult after Space on a card: "Aldric, selected, 1 of 2. Aldric will lead the garrison.").
- Clan sections now carry per-section Space actions with visible/enabled gates (quiet no-op + Debug log when gated off); member lines gained RelationToMainHeroText/GovernorOfText.

## Round 34: GAME UPDATED TO v1.4.8 — verified; clan labels bug + summary rows (2026-08-12, 349 tests, deployed)

**The game updated to v1.4.8, compile changeset 119303** (from 1.4.7.117484). Verification verdict:
- **The mod runs healthy on 1.4.8**: the user's post-update session log has ZERO warnings/errors — menus, dialogs, pause menu, quests, clan screen all attached and spoke; every reflection path resolved (a renamed property would have logged "has no property or field").
- **No 1.4.8 `Bannerlord.ReferenceAssemblies` package exists yet** (nuget checked; 1.4.7.117484 is still the latest) — the compile pin stays at 1.4.7 with runtime compatibility field-proven. **OPEN ITEM: bump `Directory.Build.props` GameVersion to 1.4.8.119303 when BUTR publishes it and recompile — warnings-as-errors will surface any breaking API change instantly.**
- **Round-33 clan action surface re-verified against the 1.4.8 binaries**: ExecuteTalk/ChangeLeader/SendMembers/ManageWorkshop/ManageAlley + gates + CardSelectionPopupVM (Title/ActionResult/IsVisible/IsDoneEnabled/ExecuteSelect/Done/Cancel) all present unchanged.

**The clan screen showing only 2 entries (user report) — three findings**:
1. **The player is EXCLUDED from the Family list by design** (`RefreshMembersList` skips `Hero.MainHero` — the player is the separate Leader card, `ClanManagementVM.Leader : HeroVM`). Fixed: a "Leader: {name}" row now heads the clan list.
2. **The `*Text` clan host properties are LABELS, not values** (`CurrentRenownText` = "Clan Tier", `CurrentGoldText` = "Current Gold" — GameTexts labels; the NUMBERS are the int properties CurrentTier/CurrentRenown/CurrentGold/TotalIncome/TotalExpenses/DailyChange/ExpectedGold). The round-27 announce had been speaking bare labels (same class as the deceased-label bug). Fixed: announce = Name only; **summary rows** ("{game label}: {int value}") for tier, renown, gold, income, expenses, daily change, expected gold open the list.
3. **The main party missing from Parties is a live-state puzzle**: 1.4.8's `RefreshPartiesList` clearly `Insert(0, ...Main...)`s the main party when its WarPartyComponent is in `_faction.WarPartyComponents` — yet the user's session listed only the brother's party. **Diagnostic added: the clan source logs every list's raw count at screen-open ("Clan lists at open: Family=1, Parties=1, ...") — the next session's log attributes the gap to game state vs our reads.**

## Round 35: the clan diagnostic verdicts + the self-formatting tier label (2026-08-13, 349 tests, deployed)

User confirmed the eight summary rows. The screen-open diagnostic settled everything in one line — `Clan lists at open: Family=1, Companions=0, Parties=1, Caravans=0, Garrisons=0, Fiefs=0, Castles=0, Workshops=0, Supporters=0, Alleys=0`:

- **Parties=1 is GAME STATE, not a read failure**: at this story stage the main party is genuinely not in `_faction.WarPartyComponents` (only Polmarc's party is), and **the game names Polmarc the clan leader** ("Leader: Polmarc" — `_clan.Leader`). Narration is truthful; the player's party joins the list when the story registers it. Nothing to fix.
- **The "Companions" seen on the screen** = the game's static section header; the list itself is empty (Companions=0) and empty sections are skipped by design.
- **One real bug from the speech log**: "Clan Tier: 0 : 0" — `str_clan_tier` is a SELF-CONTAINED string ("Clan Tier: {TIER} ", trailing space and all, verified in module_strings), unlike the other finance labels. `ClanSummaryRows` gained a LabelIncludesValue flag; the tier row now speaks the game's own string verbatim (trimmed), fallback-composed only when it reads empty.
- Keep the diagnostic line — it is cheap (once per screen-open) and answers content-vs-read questions instantly.

## Round 36: clan section headers with the game's own counts, empty ones included (2026-08-13, 349 tests, deployed)

The user's design catch: the screen shows "Companions 0"-style headers that our skip-empty-sections rule hid entirely — a blind player couldn't know the categories existed or their capacity (information is never stripped). Decompile: all ten tab header strings self-format with live counts/limits (`PartiesText` = str_clan_parties with CURRENT/LIMIT; FamilyText/TownsText/CastlesText/SupportersText/AlleysText = "(N)" style; CompanionsText/WorkshopText = composite with limits). Shipped: every clan section now emits a HEADER ROW from the game's own text (fallback: our label + ", none" when the text reads empty and digit-free), items follow plain (the glued "Section: first-item" prefix removed — the header row precedes them). Empty sections = header only.

## Round 37: THE APPEARANCE PASS — facegen fully narrated, both surfaces (2026-08-13, 376 tests, deployed; awaiting field test)

The long-deferred appearance milestone, user-designed. Their answers: named colors (classifier now), sliders with both ("40 percent, medium"), their hybrid tab design — **the category selector is the FIRST LIST ROW** ("Body, 1 of 7"; Left/Right on it switch categories — born from the header-position model) AND Tab/Shift+Tab work everywhere; clan member traits/skills deferred (but verified readable: `ClanLordItemVM.Skills/Traits` — `EncyclopediaSkillVM.SkillId+SkillValue`, `EncyclopediaTraitItemVM.TraitId+Value` — same VMs as encyclopedia hero pages, one future solution serves both).

**Verified before building (v1.4.8 binaries)**: `FaceGenTabs` enum Body=0..Taint=6; **`FaceGenPropertyVM.Value`'s setter applies the change itself** (calls the wired `_updateFace` — the Options auto-commit pattern) with Min/Max/IsDiscrete/Name/IsEnabled/TabID; `SelectedGender` setter fully applies (undo bookkeeping + resource refresh); grids = `FacegenListItemVM.Index/IsSelected/ExecuteAction()`; colors = `SelectorVM` next/prev + **private `_skinColors/_hairColors/_tattooColors : List<uint>`** (field-fallback read); `ExecuteHearCurrentVoiceSample`; `SelectNextTab/SelectPreviousTab`; Undo/Redo/Randomize/Reset/All + Done/Cancel all public; **BodyGeneratorView maps Exit/Confirm/SwitchTo*Tab natively and hosts BOTH surfaces** (CC stage + map V) with movie 'FaceGen' → the one FaceGenVM registration covers both.

**Shipped (27 new tests)**: `ColorNameClassifier` (pure ARGB→HSL→name: black/white/gray/dark brown/brown/light brown/tan/blonde/auburn/red/orange/yellow/green/teal/blue/purple/pink — auburn and blonde carved out for hair; every test expectation passed first run); `AppearanceComposer` (percent+band, "option N of M" for discrete); descriptor `TabNextMethod`/`TabPreviousMethod`/`TabAnnounce` + coordinator SwitchTab fallback (non-Options tabbed screens); `CreateFaceGenSource` (delegate-row pattern: category row + per-tab live rows — gender toggle, race selector, named color selectors, sliders, TabID-placed specials [voice with Space-plays-sample, eyebrows, teeth], hair/beard/tattoo grids, flip-hair toggle, six action buttons with enabled gates). PLAYING.md gained the full appearance section.

## Round 38: appearance field round — shade ordinals, the picker-default bug, eye color truth (2026-08-13, 379 tests, deployed)

User field report on the appearance pass (tabs + saving verified working, blonde saved). Three findings, all decompile-settled:

1. **Repeating color names**: the palettes are literally gradient sample points (`MBBodyProperties.Get{Hair|Skin|Tatoo}ColorGradientPoints`) — many near-identical shades per name is inherent. Fix: **`ColorNameClassifier.DescribeWithinPalette`** — unique names stay plain, duplicates read "black, shade 2 of 4" (palette order).
2. **Voice-preset percentages — OUR bug, the report was right**: SoundPreset/TeethTypes/EyebrowTypes are built with the SHORT FaceGenPropertyVM constructor whose **`isDiscrete` defaults to FALSE** — our rows read the index pickers as continuous percent. Fixed: the three specials force option-style ("option 2 of 5") with rounded stepping. The separate continuous **"Voice pitch" slider the user found is genuinely a percent by design** — correct as-is.
3. **Eye color is a nameless engine gradient** (`CurrentEyeColorOffset` 0..1; NO palette accessor exists — MBBodyProperties has hair/skin/tattoo only): cannot be named from data, sighted players drag the same unnamed gradient. Fix: the eye-color row (deform key -12) drops the "low/medium/high" band — a band on a color read like a size; percent alone is the honest readout.

**Research post-script (user-requested, settled — do not repeat)**: no pre-existing named palettes or style names exist anywhere. skins.xml stores colors as raw RGB gradient points and styles as internal mesh ids ("hair_male_f_c", 55 hair/54 beard meshes); web "style name" lists are mod-authored labels for mod-added styles, not vanilla mappings. The one future path to named styles: a hand-authored description table (race/gender/index → "long braid") — a perfect sighted-community contribution file for when the mod goes public.

## Round 39: clan hierarchy mirrors the visual grouping + member skills/traits inline (2026-08-13, 379 tests, deployed)

User's design questions answered and shipped: YES, the sighted clan screen groups everything — a top strip (leader card, clan name+banner, tier/renown progress, the finance numbers) and four TABS (Members/Parties/Fiefs/Income), each tab = left list(s) + a right detail panel for the selected item (a member's traits/skills live in that panel). Narration now mirrors it:

- **List order**: Leader/tier/renown identity rows → **"Finances" header** (host `FinanceText`) + gold/income/expenses/daily/expected → **four MAIN headers from the game's own tab labels** (`MembersText`/`PartiesText`/`FiefsText`/`IncomeText`, str_members etc.) → each main's sections with their count-bearing sub-headers → entries.
- **Member rows now carry the detail panel inline** (user choice over the drill): ", skills: One Handed 25, Bow 40, traits: Mercy 1" — `ClanLordItemVM.Skills/Traits` (`SkillId`+`SkillValue`, `TraitId`+`Value`), ids camel-split via a local `SplitCamelCase`. The sub-menu/drill redesign stays a recorded future option (for now the normal form stays).
- Full screen map delivered to the user as the redesign reference (also summarized here): top strip = identity+finance; Members tab = Family/Companions cards + selected-member panel (portrait, location, traits, skills, role dropdown); Parties tab = Parties/Caravans/Garrisons + selected-party panel (members, roles, wage, behavior selector); Fiefs = Towns/Castles + fief panel (villages, governor, profit); Income = Workshops/Supporters/Alleys + item panel; bottom = Done. Role assignment (the card popup already handles its selection flows) and the banner/name-change buttons remain the unnarrated extras.

## Round 40: search typing on REAL widget focus — the Q/E hazard eliminated (2026-08-13, 384 tests, deployed)

Field find: typing Q or E in our search flipped encyclopedia pages (killing the session) — our capture is passive and the game's handlers stayed live. Decompile settled the game's own mechanism: **every hazardous encyclopedia handler (Q/E = ExecuteBack/Forward, Backspace-back, N-close) is gated on `!IsFocusedOnInput()`** — widget focus is how sighted typing survives. Root fix, not symptom:

- **`EncyclopediaSearchFieldFocus`** (Hooks): the LoadMovie postfix captures the 'EncyclopediaBar' layer (weak ref); TryFocus walks the layer's widget tree (`UIContext.Root`, `Widget.Children`) to the lone `EditableTextWidget` and sets **`EventManager.FocusedWidget`** (public setter with proper gain/lose semantics — verified); Release = `ClearFocus()` guarded on the focused widget being an editable text.
- **Coordinator**: optional `tryFocusSearchField`/`releaseSearchField` ctor callbacks (game-free, tested with fakes); `TryOpenCompanionSearch` prefers native mode (`SearchNativeTyping`), falls back to key capture with a logged warning; release fires on CloseSearch AND the page-swap auto-close. **`PollSearchEcho()`**: per-tick query diff → TextEchoComposer echo (layout-aware — the widget types, we only narrate; works for any keyboard layout, not just our a-z map).
- **NavigationHotkeys**: native mode = no capture at all (the game consumes typing), **Escape closes the session** (the game's own Exit closes just the search dropdown while results show — verified; second Escape closes the encyclopedia); fallback mode keeps Slash-toggle + capture.
- Search hint now says "Escape cancels."
- **Round-41 refinement (field find: Slash typed itself into the field)**: focusing during the opening keypress let that press's own character event land in the freshly-focused widget. Fix: `TryOpenCompanionSearch` no longer focuses; `NavigationHotkeys` sets a pending flag and calls the new `Coordinator.TryEnableNativeSearchTyping()` on the NEXT tick — the '/' character event dies while the field is still unfocused. One-frame capture-mode gap is harmless.

## Round 41: TW's missing-text ERROR placeholders silenced + stale hint wording (2026-08-13, 387 tests, deployed)

Search retest confirmed (native focus + the deferred-slash fix both work). Two field items:

- **"ERROR: Text with id str_encyclopedia_unit_description doesn't exist! Variation: ..." spoken on troop pages**: the user's correlation was right — troops without hand-written descriptions (militia veterans, conspiracy units) make `GameTexts.FindText` return its developer error placeholder, which we faithfully spoke. Core fix in **TextSanitizer** (the central speech pipeline): a `MissingTextError` regex drops `ERROR: Text with id X doesn't exist! [Variation: y[.]]` segments wherever they appear — covers every current and future screen, including modded games where missing strings multiply. 3 tests.
- **Stale hint**: "Up past the top re-reads the article" predates the round-30 header-position model — PageHint now says "Home reads the article text"; PLAYING.md wording updated ("the article text is the page's top line").

## Round 42: THE CHARACTER SHEET (2026-08-31, 388 tests, deployed; awaiting field test)

User picked C next; all four design recommendations accepted (sections + skill drill, Space spends, perk chooser this round, hero row + native Q/E). Decompile-verified surface: `CharacterDeveloperVM` (host: `CurrentCharacter : CharacterDeveloperHeroItemVM`, `CharacterList : SelectorVM` for heroes, SkillsText, ExecuteDone/Reset/Cancel); hero item (`Skills`, `Attributes`, `CharacterStats` StringPair rows, `Traits` — the same trait VM as clan/encyclopedia, `PerkSelection : PerkSelectionVM`, UnspentCharacterPoints/UnspentAttributePoints ints); `SkillVM` (NameText/Level/CurrentFocusLevel/CanAddFocus/`ExecuteAddFocus`/DescriptionText/CurrentLearningRateText/SkillEffects `BindingListStringItem.Item`/NumOfUnopenedPerks/`Perks`); `CharacterAttributeItemVM` (Name/AttributeValue/CanAddPoint/`ExecuteAddAttributePoint`); `PerkVM` (PerkId camel-split — name/description live only in a lazy tooltip delegate, Level, `PerkState` enum: 0 NotEarned/1 EarnedButNotSelected/2 EarnedAndActive/3 EarnedAndNotActive/4 EarnedPreviousPerkNotSelected, `ExecuteStartSelection` when state 1); `PerkSelectionVM` (**IsActive** + AvailablePerks: PerkName/PerkRole/PerkDescription/`ExecuteSelection`). **Native keys (GauntletCharacterDeveloperScreen): Enter=ExecuteDone (commits), R=Reset, Escape/C=close, Q/E=hero switching via the selector.**

Shipped (1 new test): **`ActivationPopupVisibleProperty`** on ScreenDescriptor (default "IsVisible"; the perk chooser signals with IsActive) — the embedded-popup mechanic's second user. `CreateCharacterSheetSource`: hero selector row (Left/Right switch, facegen-row style) → points rows → Attributes (Space = gated ExecuteAddAttributePoint) → Skills ("name level, focus N, K perks to choose, can add focus"; Space = gated ExecuteAddFocus; **Right drills into description/learning rate/effect lines/perk rows**) → Character stats pairs → Traits; perk rows "CamelSplit(PerkId), at L, state"; Space on a state-1 perk → ExecuteStartSelection → the chooser context pushes (browse full candidates, Space picks, game closes it). Registration: ReannounceOnPropertyChange=["CurrentCharacter"] (native Q/E re-announces), AnnounceCurrentAfterActivate (spend feedback = the row re-reads), AdjustRebuildsList, SuppressEnter. PLAYING.md gained the full section.

## Round 43: real perk names + the permanent-choice verdict (2026-08-31, 388 tests; deploy queued behind a running game)

Character sheet field-confirmed ("everything appears to work perfectly"). Two follow-ups, both settled from decompile:

- **Perk switching after choosing is impossible BY GAME DESIGN**: `PerkVM.ExecuteStartSelection` is gated `!_getIsPerkSelected(Perk) && !_hasAlternativeAndSelected` — once a perk OR its alternative is selected, the game never reopens the choice (vanilla has no respec). Our state-1-only Space gate matches the game exactly.
- **"SPPerks\ Charm Camaraderie" fixed**: `PerkId` is an internal path-prefixed id. The row now reads the REAL localized name via `Perk.Name` (`PerkObject : PropertyObject` — public `Name`/`Description` TextObjects on the Core base, dotted-path + ReadPropertyAsText); fallback = id with the path stripped, camel-split. ("at 250" was correct — high perk thresholds are real.) `Perk.Description` is equally readable if perk descriptions on browse are ever wanted. **Follow-up shipped same round (user request, since sighted people can see them)**: every perk row now ends with its description — "{Name}, at {L}, {state}. {Description}".

## Round 44: the hover-text audit — the character sheet reaches sighted parity (2026-08-31, 388 tests, deployed)

The perk-description miss prompted a user-requested audit of EVERY hover-visible text on the character sheet. Findings, all decompile-verified and shipped:

- **Level bar**: `HeroNextLevelText` (self-formatted str_level_with_value) + `LevelProgressText` → a level row after the hero row; the focus-points row now uses the game's `FocusPointsText` label.
- **Attributes**: `BoundSkills` (AttributeBoundSkillItemVM.Name — the governed skills) + `Description` → "Vigor: 2, can increase, governs One Handed, Two Handed, Polearm. {description}".
- **Skill drill**: `AttributesText` (governing attribute) + `HowToLearnTitle`/`HowToLearnText` (Skill.HowToLearnSkillText — how the skill is actually raised, the most valuable hover text for blind play decisions) added as info rows.
- **Traits**: `Hint.HintText` is a REAL readable HintViewModel (unlike stats) → each trait row ends with its explanation. (Clan member traits stay compact by design — the sheet is the dedicated place.)
- **Stats pairs**: their `Hint` is a delegate-based BasicTooltipViewModel — nothing readable exists; "Definition: Value" was already complete. Audit closed: the sheet now speaks everything a sighted player can see or hover.
- **Field fix same round (a dangling "the skills bound to... are:")**: the attribute VM's `Description` is a composite ending in the sighted panel's bound-skills intro line (the icons follow it visually) — the row now reads the pure `AttributeType.Description` (PropertyObject, the perk pattern), no fragment.
- **DOCUMENTED PARITY DEVIATION (user-ruled)**: the same fix also swapped the label from the on-screen abbreviation ("VIG" — `AttributeType.Abbreviation`, which IS what sighted players see) to the full `AttributeType.Name` ("Vigor"). The user ruled it stays — more intuitive — but flagged the process: **narration mirrors what sighted players see; any deviation from that must be raised with the user BEFORE shipping, never decided silently.** This is the one standing exception.

## Round 45: THE KINGDOM SCREEN (2026-08-31, 397 tests, deployed; awaiting field test)

The last unnarrated map panel, fully decompile-verified against v1.4.8 before coding:

- **Kingdom screen (K, movie 'KingdomManagement')**: category row (facegen pattern — Left/Right or Tab drive the game's `SelectNextCategory`/`SelectPreviousCategory`, five categories in verified index order Clans/Fiefs/Policies/Armies/Diplomacy, initial = Fiefs); browsing selects rows via protected `OnSelect` (`KingdomItemVM` base; `ItemFocusMethod` reaches non-public methods); per-tab action rows use the game's own labels, gates, and hover reasons (support/expel clan, annex or gift fief, propose/disavow policy + mode switch, create/manage/disband/show-on-map army, diplomacy proposal rows from the live `Actions` list + the ruler-only war-strategy selector on Left/Right); leave/abdicate + change-kingdom-name rows at the end (both flow into already-narrated inquiries; name change gets the text echo). **Native keys verified**: Enter AND Escape both close the screen; the game's own Q/E tab keys still work (the category row re-reads live — same accepted gap as Options' Q/E).
- **NEW GENERIC MECHANIC — `AutoPopups`** (`(PopupProperty, VisibleProperty, Descriptor)[]` on ScreenDescriptor): embedded popups that appear WITHOUT our own activation — the election popup arrives from the game's decision queue (even already-showing at screen-open via map notifications), the gift-fief popup from the annex flow. Checked at attach and on every routed property change of the host (child VM events report as the host's — `ChildViewModelProperties = ["Decision", "GiftFief"]`); pushes the same synthetic context as ActivationPopup, liveness riding the visibility probe; a popup on top re-announces on its declared changes (follow-up decisions swap `CurrentDecision` on the same VM). `WantsPropertyChanges` now also true for AutoPopups-only descriptors.
- **Decision (election) popup**: title/description/total influence announced; options browse with win chance, sponsor, description, ", selected"; **Space votes** (`ExecuteSelection`); **Left/Right set support strength** for supporters via the game's own `OnSupportStrengthChange(int)` — new `ReflectionAccess.InvokeMethodWithArgs` (`Supporter.SupportWeights` verified: SlightlyFavor=2..FullyPush=4 → button indices 0..2); strength requires voting first (mirrors the sighted card flow) and respects the per-strength influence-cost enabled flags; **Enter finalizes natively** (screen maps Confirm → `ExecuteFinalSelection` gated `CanEndDecision`; the readable `EndDecisionHint` reason rides the dynamic hint). The decision-pending and outcome inquiries were already narrated (PopUpBaseVM).
- **Army management (movie 'ArmyManagement', own layer over the kingdom screen)**: strength/cost summary, in-army and available party rows (Space toggles via the item's public `ExecuteAction`; main-hero, transfer-disabled, and ineligible rows read disabled), boost-cohesion and disband rows with readable hint reasons; Enter/Escape/R native. `ScreenBase.RemoveLayer` → `HandleFinalize` verified (ScreenSystem decompile) — closing purges our context on the next keypress (the restore announce is lazy there; documented).
- **GENERIC FIX**: `ActivateItemOn` now yields when the activation itself pushed a new surface (a movie load like Manage Army, or an auto popup raised by the activation's own change events) — `AnnounceCurrentAfterActivate` no longer talks over the new screen's announcement. Test-covered.
- `InternalsVisibleTo("BannerlordAccess.Tests")` added so tests exercise `ReflectionAccess` directly.
- PLAYING.md: kingdom screen, decisions/elections, and army management sections.

## Round 46 research: DYNAMIC NAVIGATION (path making) — VERDICT: fully feasible (2026-08-31; decision pending with the user)

The user's proposal: a key that points to the NEXT step of a real walkable path (around terrain/buildings), not just the straight-line bearing — and whether the NPCs' own path making can serve for it. Answer, decompile-verified against v1.4.8: **NPC pathfinding is queryable from managed code, and it is exactly the API the game's own NPCs use.**

- **How NPCs move**: scenes carry a navigation mesh; the native engine does pathfinding + steering. AI code just declares destinations — `Agent.SetScriptedPosition(ref WorldPosition, ...)` (settlement civilians via `SandBox AgentNavigator.SetTarget/SetTargetFrame`, hideout/tournament controllers, etc.) — and the engine walks the agent along the mesh. That is the "smooth movement" observed in the field.
- **The path itself is public**: `Scene.GetPathBetweenAIFaces(startFace, endFace, startVec2, endVec2, agentRadius, NavigationPath out, excludedFaceIds)` (UIntPtr and int overloads) fills **`TaleWorlds.Library.NavigationPath`**: `public Vec2[] PathPoints` (cap 128), `public int Size`, indexer. Callers in game code: `FleeBehavior` (SandBox agent behavior — the canonical idiom), `MissionPathGenerationLogic`, `DefaultTeamDeploymentPlan`, `MapScene`.
- **The exact idiom (FleeBehavior, verbatim shape)**: `var path = new NavigationPath(); Mission.Scene.GetPathBetweenAIFaces(startWP.GetNearestNavMesh(), targetWP.GetNearestNavMesh(), startWP.AsVec2, targetWP.AsVec2, 0f, path, null);` — `path.Size == 0` → fall back to straight-line direction (their fallback too). `WorldPosition(Scene, Vec3)` constructs from any position; `GetNearestNavMesh()` binds it to the mesh.
- **Supporting calls**: `Scene.GetPathDistanceBetweenPositions(ref WorldPosition, ref WorldPosition, agentRadius, out float)` = TRUE walking distance; `Scene.DoesPathExistBetweenPositions(WorldPosition, WorldPosition)` = reachability; corner Z when needed via `WorldPosition.SetVec2(corner)` + `GetNavMeshZ()` (TW's own idiom in MissionPathGenerationLogic); total path length = sum of corner-to-corner Vec2 distances (also TW's own idiom).
- **Cost**: NPCs compute these on demand constantly; per-keypress/half-second use is trivial. Main-thread calls from our existing tick/keys.
- **Auto-walk (the game walks the player)**: `Agent.SetScriptedPosition` + `DisableScriptedMovement()` + settable `Agent.Controller` (Player/AI) all exist — feasible but riskier (controller switching, combat interrupts); parked as an experimental later option, not v1.

**Proposed design (awaiting user choice)**: upgrade the existing mission nav in place — same keys — so bracket/Period/arrival announcements and M's turn-assist use the next PATH CORNER instead of the straight line when they differ ("path: slightly left 12 degrees, 8 meters to the turn; 62 meters to go by path"); auto-advance corners with the existing 0.5 s arrival loop + hysteresis; honest "No path found" via DoesPathExist; distances by path. Pure `PathGuide` composer (TDD) + `IMissionPathSource` seam + thin Scene adapter. Auto-guidance chatter mode = a later toggle on the same plumbing.

## Round 47: DYNAMIC NAVIGATION SHIPPED (2026-08-31, 415 tests, deployed; awaiting field test)

The round-46 research turned into the build, with the user's decisions locked in:

- **DESIGN PRINCIPLE (user, permanent): guide, don't handhold.** Auto-walk (option C) is REJECTED outright — it would remove the game's challenge. Navigation points the way; walking is the player's. Divergence is a first-class right: guidance stays silent unless the player follows it or asks again.
- **Keymap (user's modification of option A)**: **M = snap onto the walking PATH** (faces the next navmesh corner, level view — walking guidance); **Comma = snap to the target directly** (M's former role verbatim, straight line + elevation + the aim pitch — the archery/look key; Comma verified free, sits next to M and Period: a physical cluster M-Comma-Period = path/target/speak); **Period = repeat the current directions** (now path-aware). Bracket announcements are path-aware too: "Bow training, path: right, 90 degrees, 5 meters to the turn, 16 meters to go, 1 of 3" when the route bends; the CLASSIC line verbatim when direct (zero regression on open ground); classic + "No walkable path found." when the mesh has no route.
- **Walk-along guidance**: reaching an announced corner (within 2 m, checked on the existing 0.5 s tick) speaks the next leg at Normal priority from a FRESH path ("Next: left, 30 degrees, 12 meters to the turn, 50 meters to go"; final leg names the target). Reaching radius = skip radius (one constant) so a reached corner can never re-announce itself. Walking away = silence.
- **Pieces**: pure `PathGuide` (Services; corner selection with reached-skip, true walking distance, the three compositions — shares NavBearingComposer vocabulary) + `IMissionPathSource` seam + `ScenePathSource` adapter (the FleeBehavior idiom verbatim: WorldPosition → GetNearestNavMesh → GetPathBetweenAIFaces → NavigationPath; drops PathPoints[0] = start; exceptions deliberately PROPAGATE to the navigator's guard — a broken query logs and keeps classic behavior, it must NOT speak as "no walkable path"). `MissionNavigator`: optional path source (null = classic behavior everywhere, old tests untouched), path-aware `ComposeSelection`, `TurnToPath`, corner progress in Tick. 18 new tests.
- Known v1 limits (documented, field-first): corner granularity is whatever the engine's funnel returns (if field test hears micro-corners, add a pure collinear-merge later); fast mounted movement can skip past the 2 m corner trigger between ticks (M/Period always give fresh guidance).

## CURRENT STATE (refreshed 2026-08-31) — read this first in a new session

**Everything below this section is history/detail; this is the live snapshot. 415 offline tests green. Game: v1.4.8 (changeset 119303), runtime-verified; compile pin still 1.4.7 reference assemblies (see Open items). Repo: <https://github.com/ahmedalarishi/bannerlord-access> (private), push at every meaningful checkpoint. The full player-facing manual and keymap is `PLAYING.md` — keep it updated with every key/behavior change.**

**Works, ALL user-verified in the field** (rounds 1-41):

- **Universal navigation model (round 30, user-designed)**: the screen's text is a HEADER POSITION above item 1 (Up from item 1 lands on it, Down re-enters at "1 of X", the header is never numbered); **Home = header text, End = last item**; focus always resets to the top on panel/tab/category switches; disabled items speak their reason (", disabled: tooltip"); activation click sounds on success; TW's missing-text ERROR placeholders are silenced globally (TextSanitizer).
- **Menus/system**: main menu; Options (Tab categories, typed values, Left/Right adjust); every standard dialog incl. multi-selection (Space toggles) and **text-input dialogs with full typed echo** (per-keystroke characters, deletions, validator reasons; obfuscated fields never echo); save/load (campaign groups → Right drills → native Enter/Delete on the focused save); pause menu; campaign options (read-only).
- **Character**: full campaign character creation — culture/story stages with details and effects, review, clan naming with live name — **plus the complete appearance screen on BOTH surfaces** (creation stage + map V; one FaceGenVM registration): category row "Body, 1 of 7" with Left/Right + Tab switching, named palette colors with shade ordinals (ColorNameClassifier), sliders "40 percent, medium", discrete pickers "option 2 of 5", voice preview on Space, style grids as positions, gender/race, undo/redo/randomize/reset buttons; eye color = honest percent (nameless engine gradient); banner editor announces (Enter accepts).
- **Campaign map**: F6-F9 status keys (also in creation); keyboard travel `]`/`[` nearest-first with compass+ETA, Shift+brackets categories **Towns/Castles/Villages/Parties/Hideouts/Quest targets** (quest targets carry their quest's title and obey the journal's Space tracking toggle; heroes resolve live at G time), M repeat, G travel/engage, Shift+G hold; arrows = the game's own party steering (G clears ForceAiNoPathMode); Space/1/2/3 time feedback incl. lock and forced-march truth; conversations in scenes AND on the map (digit answers); settlement menus + People-here panel (Tab, Space talks); trade v1 (Space buys one, Enter completes/Escape reverts); recruitment (Space toggles cart); party screen (4 rosters, Space transfers); **quest journal** (Right drills into logs, Space toggles tracking → also the travel list).
- **Clan screen (L), in depth**: hierarchy mirrors the visual grouping — identity rows (Leader/tier/renown), "Finances" header + money rows (game labels + int values), four MAIN headers (game tab labels) over count-bearing section sub-headers (EMPTY ones included: "Companions 0/3"), member rows with location/activity/relation/governor **+ skills and traits inline**; Space actions with the game's own gates (talk to member, change party leader, send members to fief, manage workshop/alley) — choice flows open the **embedded card popup** (browse candidates, Space selects + live ActionResult, native Enter/Escape). Screen-open diagnostic logs every list's raw count.
- **Encyclopedia (N), a walkable graph**: home → lists (sort value per entry) → six detail page types; article text + key facts announced (unmet-hero banner, IsDead-gated death notice, masked values spoken as "unknown"); page CONTENT is a browsable list — Forward control first, then linked entities with section labels (family with roles, companions, allies/enemies, members, fiefs, notables, villages, stats, history) — Enter/Right opens anything, Left goes back through history (companion mechanic over the navigator bar); **search on Slash**: REAL widget focus (game consumes typing — any layout, all characters; focus deferred one tick so the opening slash doesn't type), echo via query polling, results "name, type", Enter opens, Escape cancels; capture fallback if focus ever fails.
- **Missions**: 3D nav (brackets/categories POI+Items+Characters incl. town doors by destination) — **path-aware since round 47**: announcements follow the navmesh route (turn + walking total; classic line when direct; honest no-path), **M snaps onto the path** with auto next-leg announcements at reached corners, **Comma faces the target directly** with pitch (the aiming key), Period repeats directions + "aim N degrees" readout, arrow look with hold/fine/level; P reach-pickup, B wield, Q hands+carried; **combat J/L/I/K + H auto-block with the numpad mirror 7/9/8/5 + 0 (NumLock ON)**; wield/pickup/stance/death announcements; battle orders (F-key sets, "Ordered: X", digit formations); scoreboard (Tab hold + results). Training field fully completable blind.

**The generic mechanics toolbox** (all in `ScreenDescriptor`/coordinator, all TDD'd — new screens compose these instead of new code): list screens (reflection factory or CustomListSource; dotted paths + public-field fallback everywhere), announce-only popups, gated announce ("IsDead?DeceasedText"), DynamicAttachHint, ReannounceOnPropertyChange + child VM routing (all nine typed event variants), overlays (attach/change composers, modal Enter, Ctrl+O review), auxiliary panels + Tab focus cycling, companions (+ Left-back via BackCompanion, CompanionListEntries controls, companion search sessions), drill screens (AdjustRebuildsList + ItemFocusMethod), Right-activates, tabbed screens (Options-style TabbedOptions AND method-driven TabNextMethod/TabAnnounce), embedded activation popups (visibility-probe contexts) + AutoPopups (game-driven embedded popups, checked at attach and on routed host changes), text echo (TextEchoProperty family + TextEchoComposer + PollSearchEcho), item extras/details/disabled-reasons, digit activation, Space/Enter suppression flags.

**Deploy loop**: `tools\deploy.ps1` (build + copy into the game; fails on locked DLLs if the game is RUNNING — wait for exit), `tools\run-bannerlord.ps1` (launcher-bypassing start, auto-syncs Workshop Harmony into Modules\). Logs: `Modules\BannerlordAccess\Logs\BannerlordAccess.log` + `.prev.log` — every spoken line is Debug-logged ("Spoke [priority]: ..."), every travel/engage command logs campaign state, unregistered screens log their VM+movie, the clan screen logs its list counts. Read the logs after every user test round — they have solved every field bug so far.

**The method that works (keep it)**: decompile-verify every VM/property/key before coding (ilspycmd 9.1.0.7988 + `DOTNET_ROLL_FORWARD=LatestMajor`; scratchpad decompiles are wiped between sessions — re-decompile as needed); red-green TDD for every generic mechanic; screens ship as data-only registrations in `KnownScreens.cs`; user tests in-game and reports numbered notes; fix root causes, and the field reports are usually RIGHT — trust them. **Narration mirrors what sighted players see; any deviation from the on-screen wording must be raised with the user before shipping, never decided silently** (the one standing user-approved exception: attribute full names over the on-screen abbreviations, round 44). Cautionary tales, all documented below: the typed-events caveat, the Space-continue collision, the mission-behavior init phase, ExecuteAffirmativeProcess-vs-ExecuteClose, the StoppablePlay substring trap, the buried-menu gate, T/Y chat keys, the arrow-steering flag, the config-save saga, **the label-vs-value class** (DeceasedText, CurrentGoldText, str_clan_tier — TW keeps labels permanently set and gates them with separate bools/embedded values), **the short-ctor isDiscrete=false default** (facegen pickers), **the widget-focus lesson** (game hotkeys are gated on !IsFocusedOnInput — real focus is how typing survives; focus one tick AFTER the opening keypress).

**Open items**:
- **Bump `Directory.Build.props` GameVersion to 1.4.8.119303 when BUTR publishes the reference assemblies** (nuget still tops out at 1.4.7.117484) and recompile — warnings-as-errors will surface any breaking API change instantly.
- The user flagged a future design tweak for the quest journal — ask what they have in mind when it surfaces.
- Mission-letter keys vs settlement-scene panel keys: leave as-is until a conflict is field-proven (user directive).
- Steam-native launch for sighted parity (pre-seed LauncherData.xml vs a one-time Steam launch-options line) — decision deferred since July.

**Next candidates, user-priority order**:
1. **Kingdom screen field test — PENDING BY DESIGN (user directive 2026-08-31): parked until the user encounters or opens the kingdom screen in game** (round 45 shipped it: K panel + election popup + gift fief + army management. Do not chase this; it surfaces on its own when the story reaches a kingdom. The character sheet is field-confirmed through round 44.)
2. Trade iterations: selling (side switch), category filters, loot-context wording.
3. Battles: `SPOrderOfBattleVM` (deployment), `MissionSpectatorControlVM`; richer battle nav targets (formations/POIs — enemies/allies already appear as Characters).
4. Deferred designs, all recorded with maps: clan-screen redesign options (round 39 has the full visual map; unnarrated extras = kingdom action, rename/banner, create party, role dropdown, behavior selector, warehouse controls), encyclopedia filters/sorting + troop trees + inline concept links, toasts (`GameNotificationVM`), spatial-audio attack beacons (much later), degree-style customization, `MBBindingList.ListChanged` live list narration, the hand-authored style-name table (community file, round 38 research).

## Later phases

- Value-change announcements via the typed `PropertyChangedWithValue` events (see verified-API caveat), focus-change narration via `UIContext.EventManager.OnFocusedWidgetChanged`, text input fields, campaign map, missions.

## Steam-native launches (answered 2026-07-15, implementation pending)

Normal (sighted) users: yes — the mod lives in `Modules\`, shows up in the official launcher's Mods tab, and the launcher persists enablement in `Documents\Mount and Blade II Bannerlord\Configs\LauncherData.xml`. Enable once → every later Steam launch is just Play. No BLSE required.

Blind users: the launcher itself is Gauntlet-rendered and invisible to screen readers — that's exactly why `run-bannerlord.ps1` exists. Two candidate paths to Steam-native parity, decision deferred: (a) `deploy.ps1` pre-seeds `LauncherData.xml` so the mod arrives pre-enabled and only the launcher's Play press remains; (b) a one-time Steam Launch Options line (`"<path>\Bannerlord.exe" /singleplayer _MODULES_*...*_MODULES_ # %command%`) making plain Steam Play bypass the launcher — needs one manual Steam-properties edit and a verification pass.

## Open items / unresolved

- A background loader for Terraria Access: ruled out as an external driver or companion app, based on Terraria Access's own documentation.
- The local repo has no remote yet.
- In-game smoke test not yet run (blocked on the Harmony Workshop subscription, a user action).
- `FastMode` and `BirthAndDeath` official modules exist in this install (post-1.2 additions; `NavalDLC` referenced in 1.4.7 code). `run-bannerlord.ps1` includes `BirthAndDeath` but not `FastMode` — revisit if the vanilla default set turns out to differ.
- Dev-environment note: decompilation used `ilspycmd` 9.1.0.7988 pinned globally (latest 10.x packages are broken — missing `DotnetToolSettings.xml`) with `DOTNET_ROLL_FORWARD=LatestMajor` where only the .NET 9 runtime is installed.
