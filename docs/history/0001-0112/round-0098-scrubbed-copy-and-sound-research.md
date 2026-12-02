## Round 98: private details out through a proven scrubbed copy, the fleet key quiet in scenes, "Reached" for people, twins in the nearby list, a smoke start that closes the game cleanly, and the sound research (2026-11-27, 1,330 tests, deployed; awaiting field test, and the user's word on three things)

The user's session on the round-97 build, log-read: zero warnings, zero errors.

- **Confirmed by the user**: the horse is mounted where the directions end (97); "Dismount" in the nearby list while riding (95); the heading key in trade and the inventory (95); "leading you to X" for an escort (96).
- **Confirmed by the log**: "Reached Rouncey." followed by the mount through the bracket target, and "Rouncey, too far to mount, come to its side" for a horse out of reach.

Eleven commits: the fleet key, the twins, reach for people, two activity words, the commit history in the build guide, builds without the folder, the scrub tool, the scripts that find the game, the runtime line, the smoke start, this record.

1. **Private details (the user's items 1 and 1.1)**.
   - **The user's decisions**: take out private details; and the removal happens in a scratch copy, so that nothing is scrubbed by accident and a backup exists.
   - **The answer to 1.1** (a placeholder, or something more correct): each place has its own right answer, and a placeholder is right in only one of them.
     - Built files: the compiler's path mapping. `ContinuousIntegrationBuild` in `Directory.Build.props` writes `/_/` where the build's folder stood. A plain `PathMap` was tried first and left the folder in the debug files as the source-link root. A scan of the rebuilt programs and of a packaged release finds only the public GitHub login.
     - Scripts: no folder at all. `tools/Find-Bannerlord.ps1` finds the game the way the setup program does: Steam's folder from the registry, its other libraries from `steamapps\libraryfolders.vdf`, then the library that holds the game's program. `deploy.ps1`, `run-bannerlord.ps1` and `smoke-start.ps1` use it; `-GameDir` overrides it. A placeholder there would have to be edited by every developer.
     - Documents: neutral words ("the repository's folder"), which is where a placeholder belongs.
     - Tests: an invented folder.
   - **The scrub tool**: `tools\privacy-scrub.ps1 -Into <new folder>` runs the privacy program's `scrub` verb.
     - The plan is private: `.git\info\privacy-scrub.txt`, inside `.git`, where git cannot commit it. It holds `find:` and `with:` pairs, applied in order to the bytes of every version of every file and to every commit message, and `remove:` paths. A script in the session's scratch folder wrote it from this machine's own names, so no private value is spelled out anywhere in the repository.
     - `Scrub/HistoryRewriter` reads every commit, sends each file version through the plan, rebuilds the folders, and writes each commit again as its old text with only the tree, the parents and the message exchanged. Authors, dates and co-author lines stay byte for byte. Signed commits are refused: a rewrite would break a signature without saying so.
     - `Scrub/ScrubVerifier` is the proof: the copy has the same number of commits, in the same order, with the same authors and dates; each file is identical to the original's or differs only where the plan says; nothing the plan looks for is left. A leftover is named by the number of its plan line, never by its text.
     - `Scrub/ScrubCommand`: a clone without hard links, the remote removed, the rewrite, `gc --prune=now`, `fsck --strict`, the proof, then a privacy scan of the copy.
     - Tests: `ScrubPlanTests`, and `HistoryScrubTests` over a scratch repository.
   - **The size of the plan**: 30 replacements and one removed file.
   - **The trial on the real repository** (into the session's scratch folder): 179 commits rewritten, 170 file versions changed, 1 file removed, 1 commit message changed, proven. The scan of the copy found no secret, none of this machine's names and no personal data. One finding of a lesser kind got three more plan lines.
   - **Where it stands**: the real repository and its remote are not scrubbed. Putting the scrubbed history in the real one's place (a forced push over the private remote, or a fresh repository on the day it goes public) waits for the user's word.
   - **Left for the user to judge**: whether anything else should go.
2. **Names in a text (item 2)**. The user agreed with Ctrl plus Period and not with Right for stepping through the names: Right means "open a submenu" everywhere else. Their idea is taken as the design: Ctrl plus Period opens a short list of the links in that text.
   - **Proposed details, awaiting their word**: the list is called "Links"; each row reads the name and its kind ("Derthert, hero"); Enter opens the page and Escape closes the list; a text with a single link opens its page at once; in the event log the log closes first.
   - Parity in settlement menus and conversation lines, where the game makes those names clickable; an extension in the event log, where it does not. Not built.
3. **U in a scene (item 3, approved)**.
   - `Services/SceneMessageMutes` (pure, tested): in a mission, a message-log line that equals the game's `str_cannot_open_fleet` is left unspoken; on the map it is spoken as before. `SubModule.OnInformationMessage` asks it, and the log says "Message log line left unspoken (the fleet key's refusal in a scene)".
   - `SpeakFleetRefusalInScenes=true` in `settings.txt` brings the line back.
   - **To revisit with War Sails** (the user's condition): the fleet panel is map-only today. When the mod narrates it, check what U does in naval scenes and whether this mute still tells the truth. The note stands in the class's own comment, in `PLAYING.md` and here.
4. **When the commit practice changed (item 4)**: `docs/BUILDING.md` has a section "How the history reads, and when the practice changed". Three periods: plain subjects in July and August 2026; one commit per round from "Round 59" (2026-09-01) to "Round 94" (2026-11-26); one commit per concern, the round number leading and the record last, from "Round 95" (2026-11-26) on. It also names the refactor branches and the co-author line.
5. **The sound research (item 5)**: its own section below this list.
6. **The horse (items 6 to 6.2.1)**. Mounting and "Dismount" are confirmed.
   - **The "two buttons to mount"**: the log shows two Rounceys standing side by side, so the nearby list held two entries that read alike whenever both were close.
   - **Fix**: entries of the nearby list that read alike say where they are, in the bracket list's words: "Rouncey, Mount, left, 79 degrees, 1 meter, 1 of 2". `NearbyInteractableRing` takes the player's pose and adds direction and distance for twins only.
7. **"Reached" for a person (found in the log)**: "Reached Horse Trader." at two meters was followed by "Horse Trader is too far to talk to, 2.3 meters." `TalkRule.InReach(verdict)` maps the game's talk verdict to reach (possible, or busy from behind: yes; too far: no; no verdict: the plain two meters). `CharacterNavTargetSource` asks it for people within six meters, so "Reached" means F will talk.
8. **Two activity words (from the log's "no words" lines)**: an animation named `act_use_smithing_machine...` reads "smithing", one named `act_greeting_...` reads "greeting someone".
9. **Riding and the path (item 8)**.
   - **Decompile** (`MissionScreen`, v1.5.7): in third person the camera's bearing is independent of a ridden horse. The horse turns with A and D and goes where it faces.
   - **What that means**: the mod's direction words are relative to where the player looks, and M turns the view, which steers a walker and not a horse. The log shows "On path to Dungeon, door: 9 meters to the turn" repeated without progress. A door cannot be entered on horseback either.
   - **Proposed, not built**: riding guidance. While mounted, the direction words are relative to the horse's heading, and M says how to turn the horse ("turn left, 40 degrees") where it now turns the view.
10. **The runtime, corrected**: the mod's startup log now says "Runtime: .NET Framework 4.8.10008.0, 64-bit process." (`RuntimeInformation.FrameworkDescription`). Since July this record said the game hosts the mod on Mono, read from the Mono library in the game's folder. The running process loads that library and the .NET Framework's `clr.dll` as well, and the running code says which one runs it.
11. **The smoke start**: `tools\smoke-start.ps1`.
    - **Found the hard way**: after a check start that was ended by force, the next start stood still. The game's own log stopped after reading the module files, and the game's window was a dialog: "Game shut down unexpectedly on previous session. Would you like to enable safe mode?"
    - **The script** starts the game, answers such a question with No if one is waiting (and says so), waits for a new first line in the mod's log and then for "Main menu", prints the log's warnings, and closes the game through its window, as Alt+F4 does. A second run proved it: no question.
    - **The earlier rounds' check starts ended the game by force**, so the user's next start after them may have met this question. Raised in the reply.

### The sound research (the user's item 5)

The user's ask: read the repository behind a blind-accessibility mod for SILENT HILL f; say what the game is built on, how good the code is and how its spatial audio is designed; then research independently what the better solution for Bannerlord would be, and plan it.

- **A, the game**: Unreal Engine 5 (reviews agree). The mod's page thanks the UE4SS team and Prism: UE4SS is the script and mod loader for Unreal games, Prism a screen reader output library. The mod installs by unpacking beside the game's program.
- **B, the code**: not judged, because it is not published.
  - The linked repository is the author's documentation site: MkDocs, one Markdown page per mod.
  - The mod is a zip on Nexus Mods (version 1.1, first upload 2026-11-15). Its file list sits behind the site's bot check, which was left alone.

  - Its permissions forbid re-upload, modification, use of its assets, and conversion to other games. None of its code or sounds could be used here in any case; its ideas can.
- **C, its sound design, as its pages describe it** (this mod and the same author's Elden Ring mod):
  - Directional sounds for walls (by the obstacle's real dimensions), open spaces, enemies, objectives and incoming attacks ("spatial 3D audio that follows enemy attack movements", with a plain warning as the alternative).
  - A scanner by category; adjustable cues, intervals and wall distance; a volume per sound; presets; spoken feedback optional.
  - The stated aim is the one this project holds: keep the game's challenge. It also offers Teleport, Auto Walk and a chase bypass, which "guide, don't handhold" rules out here.
- **D, Bannerlord, verified** (the v1.5.7 decompile, the game's files, TaleWorlds' audio pages of April 2026):
  - The game's sound engine is FMOD inside its native engine. The game's folder holds no separate FMOD library to call.
  - Three ways in for a mod: FMOD Studio sound banks (the current official way: full control, authored in FMOD Studio, a mouse-driven program, and registered through a project file); `ModuleData\module_sounds.xml` with a `ModuleSounds` folder (.ogg and .wav by category; TaleWorlds marks that page outdated, and the example is still in Native); and the voice-over call `SoundEvent.CreateEventFromExternalFile("event:/Extra/voiceover", file, scene, is3d, isBlocking)`, with `CreateEventFromSoundBuffer` beside it.
  - What the engine does with a sound: the listener is the camera (`MissionScreen`: `SoundManager.SetListenerFrame(CombatCamera.Frame)`). Code cannot set a sound's pitch, volume or filter, only parameters authored in a bank, and `SetEventMinMaxDistance`. The engine's own priority system drops sounds before FMOD sees them (by length, distance and a multiplier) and replaces dense battle sounds with one group sound, so a cue could be dropped in a battle. Cues would follow the game's volume sliders.
  - An output of the mod's own: OpenAL Soft (LGPL, one library, plain C calls, binaural rendering, pitch, volume and filter per sound). The runtime is the .NET Framework's, so nothing stands in the way of a native library.
  - What the evidence says about direction by ear: generic binaural rendering without head tracking confuses front and back often, and movement resolves it. Microsoft's Soundscape, built for blind pedestrians, changes its beacon's tone when the listener faces the target. The Last of Us Part II's listen mode is a sonar on demand with a glossary of cue sounds. NavStick (UIST 2021) lets a player scan directions with a stick.
- **The course proposed** (put to the user in plan mode; nothing built):
  - A cue engine of the mod's own: pure and tested, it decides what to play, where and when.
  - An output behind a seam.
  - Cue sounds synthesized by the mod's own code, so there are no sound files to license or to edit by hand.
  - First step: a sound check in the game, judged by the user's ear, before any feature. First feature after it: a beacon on the selected target.

**Mod words this round (raised)**: the direction and distance after a twin's name in the nearby list; "smithing"; "greeting someone".

**Tool lessons**:
- What lies in a folder is not what runs: ask the running code (the runtime line).
- Never end the game by force: `tools\smoke-start.ps1` is the check start.
- A plain `PathMap` does not clean the debug files' source-link root; `ContinuousIntegrationBuild` does.
- `Join-Path` throws on a drive that is not there; `[System.IO.File]::Exists` simply says no.

