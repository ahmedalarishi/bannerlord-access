# The project record up to round 112

This folder is the old `CLAUDE.md` as it stood after round 112, cut into files and otherwise unchanged. Every section of it is here, word for word, in exactly one file.

- It was moved here in round 113, from the file as it stood in commit b02bc1fc887f52e2906598228971181280550c9f. That file's SHA-256, without the byte order mark that opened it, was 81d9caf4b8636dca97ec4eea7f5e1b8bd849ba76c8583179edbf20698e24d5c6.
- Put back together in the order below, these files equal that file, character for character. `docs/history/0113-0199/round-0113-the-documents-material/prove-split.py` checks it.
- The files are frozen. `SHA256SUMS.txt` holds their checksums, and a test compares them.
- Where the text says "this file", "above" or "below", it means the record as it stood then.
- A record is true on its date. Later rounds changed keys, wording and behavior. The code and the living documents win.

## How to find something

Search this folder for a word. Each round from 88 on is one file, so a hit names its round. The earlier, smaller sections are bundled; the list below says which file holds which section, and on which lines.

## The files, in the record's order


### origins-1-opening-and-layout-as-of-round-112.md

- The title and the opening lines (lines 1 to 6)
- Start here (handoff pointer, added 2026-09-03) (lines 7 to 10)
- Current layout (2026-12-01) — where every file lives, for agents and contributors (lines 11 to 84)

### origins-2-principles-research-design.md

- Who's building this and how they want to work (lines 1 to 18)
- What the goal actually is (lines 19 to 22)
- Research: what the two closest reference projects taught us (lines 23 to 54)
- The core architectural bet (lines 55 to 62)
- Original proposed structure (2026-07-15) — superseded by the "Current layout" section above; kept as the design record (lines 63 to 114)
- Toolchain (lines 115 to 123)
- Verified against the actual installed game (lines 124 to 145)
- Repository strategy — source lives outside the game install (lines 146 to 158)
- Desktop app surfaces — Cowork vs. Code tab (lines 159 to 162)
- Scope decisions locked in (lines 163 to 172)

### early-1-walking-skeleton-to-overlays.md

- State as of 2026-07-15 (walking skeleton deployed, awaiting first in-game test) (lines 1 to 11)
- First in-game test results (2026-07-15) (lines 12 to 21)
- Second in-game test results (2026-07-16) (lines 22 to 29)
- Walking skeleton verified complete (2026-07-16) (lines 30 to 35)
- Phase 2 registrations (2026-07-16, deployed, awaiting in-game exercise) (lines 36 to 41)
- Options screen implemented (2026-07-16, milestone A — user's choice; deployed, 104 tests green) (lines 42 to 60)
- Config-persistence root cause CORRECTED: another program can hold a file (2026-07-16) (lines 61 to 64)
- Options in-game test results (2026-07-16) + the dead-context deadlock fix (lines 65 to 75)
- Options close fix verified + embedded-popup gap identified (2026-07-16, session 6) (lines 76 to 83)
- Milestone B started: culture stage shipped (2026-07-16, deployed; 113 tests green) (lines 84 to 101)
- FIRST CAMPAIGN LAUNCHED (2026-07-16) + property-change narration built (lines 102 to 112)
- User verification round 2 (2026-07-16) — story questions + effects confirmed; polish shipped (lines 113 to 119)
- Campaign map, first pass: status hotkeys (2026-07-16, deployed, 127 tests; awaiting in-game test) (lines 120 to 127)
- Map test round + conversations & game menus shipped (2026-07-16, 128 tests, deployed) (lines 128 to 141)
- Conversation UX round + campaign options + creation stats (2026-07-17, 132 tests, deployed) (lines 142 to 153)
- Conversation Space-skip root cause + digit selection (2026-07-17, 135 tests, deployed) (lines 154 to 159)
- Overlay narration: tutorial hints + training objectives (2026-07-17, 141 tests, deployed) (lines 160 to 169)
- Tutorial silence root-caused + multi-selection dialogs navigable (2026-07-17, 142 tests, deployed) (lines 170 to 176)
- The typed-events caveat bit us exactly as documented (2026-07-17, fixed, 142 tests, deployed) (lines 177 to 180)
- Ctrl+O objective review + hint key names (2026-07-17, 149 tests, deployed) (lines 181 to 186)

### early-2-mission-navigation-to-battle-orders.md

- Mission 3D navigation shipped (2026-07-17, 193 tests, deployed; awaiting in-game test) (lines 1 to 10)
- Mission nav field round 2: camera turn-assist, item focus names, practice targets (2026-07-17, deployed) (lines 11 to 20)
- Field round 3 → categories, keyboard look, pickup feedback (2026-07-17, 199 tests, deployed) + combat design researched (lines 21 to 30)
- Field round 4: N now pitches at the target (2026-07-17, 201 tests, deployed) (lines 31 to 34)
- Combat keys + ranged aim readout shipped (2026-07-17, 204 tests, deployed; awaiting field test) (lines 35 to 43)
- Field round 6: bow training COMPLETED; reach-pickup, equipment readout, hold-to-turn (2026-07-17, 209 tests, deployed) (lines 44 to 53)
- Field round 7: the sheathed-weapon mystery + the Y-chat trap (2026-07-18, 209 tests, deployed) (lines 54 to 62)
- Field round 8: the training field CONFISCATES weapons — Q/B were always right (2026-07-18, 209 tests, deployed) (lines 63 to 71)
- Field round 9: melee training progressing; H upgraded to TRUE auto-block (2026-07-18, 209 tests; deploy pending game close) (lines 72 to 79)
- Field round 10: MELEE TRAINING COMPLETED; player guide written (2026-07-18) (lines 80 to 85)
- MAP TRAVEL SHIPPED (2026-07-18, 235 tests, deployed; awaiting in-game test) + the panels plan (lines 86 to 95)
- Field round 11: story screens speak, town doors navigable, log rotation (2026-07-18, 238 tests, deployed) (lines 96 to 103)
- Field round 12: the buried-menu gate + the wrong dismisser (2026-07-18, 239 tests, deployed) (lines 104 to 110)
- Field round 13: doors named by destination (2026-07-18, 239 tests, deployed) (lines 111 to 114)
- Field round 14: the time-lock mystery made audible (2026-07-18, 241 tests, deployed) (lines 115 to 121)
- Field round 15: the "StoppablePlay" substring trap — everything said Paused (2026-07-22, 252 tests, deployed) (lines 122 to 128)
- Panels milestone opened: trade screen v1 (2026-07-22, 253 tests, deployed; awaiting field test) (lines 129 to 134)
- Field round 16: recruitment popup registered + the quest-order revelation (2026-07-22, 253 tests; deploy pending game close) (lines 135 to 140)
- Field round 17: people panel + focus cycling; trade cart myth corrected (2026-07-22, 256 tests, deployed) (lines 141 to 149)
- Field round 18: parties on the map, M=face, trade Enter/Escape truth (2026-07-22, 257 tests, deployed) (lines 150 to 158)
- BATTLE ORDERS NARRATED (2026-08-11, 257 tests, deployed; awaiting field test) (lines 159 to 169)
- Field round 20: scoreboard, death narration, dead-action feedback (2026-08-11, 257 tests, deployed; awaiting field test) (lines 170 to 177)

### early-3-field-round-21-to-round-39.md

- Field round 21: party screen, announce logging, travel diagnostics (2026-08-11, 257 tests, deployed) (lines 1 to 9)
- Field round 22: BOTH BUGS SOLVED from the logs (2026-08-11, 264 tests, deployed) (lines 10 to 17)
- Field round 23: THE USER WAS RIGHT — arrows steer the party; the stuck flag found (2026-08-11, 264 tests, deployed) (lines 18 to 27)
- Save/load screen + the Left/Right drill design (2026-08-11, 266 tests, deployed; awaiting field test) (lines 28 to 35)
- Field round 24: map conversations narrated (2026-08-11, 267 tests, deployed) (lines 36 to 43)
- UI click sounds: mechanism explained, SHIPPED and user-confirmed (2026-08-11) (lines 44 to 47)
- Quest journal registered (2026-08-11, 268 tests, deployed; awaiting field test) (lines 48 to 51)
- Field round 25: hideout travel + quest-target travel + typed-text echo (2026-08-12, 309 tests, deployed; awaiting field test) (lines 52 to 62)
- Field round 26: numpad combat cluster (2026-08-12, 309 tests, deployed) (lines 63 to 71)
- Round 27: clan screen + encyclopedia registered (2026-08-12, 309 tests, deployed; awaiting field test) (lines 72 to 79)
- Field round 28: encyclopedia Left-goes-back via the companion mechanic (2026-08-12, 316 tests, deployed) (lines 80 to 87)
- Round 29: encyclopedia pages became a walkable graph (2026-08-12, 324 tests, deployed) (lines 88 to 96)
- Round 30: the header position, Home/End, and focus-reset (2026-08-12, 334 tests, deployed) (lines 97 to 104)
- Round 31: the unmet-hero banner + masked-value speech (2026-08-12, 334 tests, deployed) (lines 105 to 113)
- Round 32: the deceased-label bug + ENCYCLOPEDIA SEARCH (2026-08-12, 344 tests, deployed) (lines 114 to 123)
- Round 33: clan screen in depth — actions + the embedded-popup mechanic (2026-08-12, 349 tests, deployed; awaiting field test) (lines 124 to 132)
- Round 34: GAME UPDATED TO v1.4.8 — verified; clan labels bug + summary rows (2026-08-12, 349 tests, deployed) (lines 133 to 144)
- Round 35: the clan diagnostic verdicts + the self-formatting tier label (2026-08-13, 349 tests, deployed) (lines 145 to 153)
- Round 36: clan section headers with the game's own counts, empty ones included (2026-08-13, 349 tests, deployed) (lines 154 to 157)
- Round 37: THE APPEARANCE PASS — facegen fully narrated, both surfaces (2026-08-13, 376 tests, deployed; awaiting field test) (lines 158 to 165)
- Round 38: appearance field round — shade ordinals, the picker-default bug, eye color truth (2026-08-13, 379 tests, deployed) (lines 166 to 175)
- Round 39: clan hierarchy mirrors the visual grouping + member skills/traits inline (2026-08-13, 379 tests, deployed) (lines 176 to 183)

### early-4-rounds-040-to-058.md

- Round 40: search typing on REAL widget focus — the Q/E hazard eliminated (2026-08-13, 384 tests, deployed) (lines 1 to 10)
- Round 41: TW's missing-text ERROR placeholders silenced + stale hint wording (2026-08-13, 387 tests, deployed) (lines 11 to 17)
- Round 42: THE CHARACTER SHEET (2026-08-31, 388 tests, deployed; awaiting field test) (lines 18 to 23)
- Round 43: real perk names + the permanent-choice verdict (2026-08-31, 388 tests; deploy queued behind a running game) (lines 24 to 30)
- Round 44: the hover-text audit — the character sheet reaches sighted parity (2026-08-31, 388 tests, deployed) (lines 31 to 42)
- Round 45: THE KINGDOM SCREEN (2026-08-31, 397 tests, deployed; awaiting field test) (lines 43 to 54)
- Round 46 research: DYNAMIC NAVIGATION (path making) — VERDICT: fully feasible (2026-08-31; decision pending with the user) (lines 55 to 67)
- Round 47: DYNAMIC NAVIGATION SHIPPED (2026-08-31, 415 tests, deployed; awaiting field test) (lines 68 to 77)
- Round 48: the self-consistent mirror — arrow keys turned the wrong way for seven weeks (2026-08-31, 419 tests, deployed) (lines 78 to 86)
- Round 49: the news banners speak (2026-09-01, 423 tests, deployed) (lines 87 to 94)
- Round 50: the message log speaks (2026-09-01, 423 tests, deployed) (lines 95 to 98)
- Round 51: settlement stats join the panel (2026-09-01, 423 tests, deployed) (lines 99 to 102)
- Round 52: TOOLTIPS FALL — BasicTooltipViewModel is readable after all (2026-09-01, 428 tests, deployed) (lines 103 to 110)
- Round 53: the Tab-leave collision + trade v2 with selling (2026-09-01, 434 tests, deployed; awaiting field test) (lines 111 to 117)
- Round 54: side panels are never "where you are" + lock diagnostics + Harmony order (2026-09-01, 435 tests, deployed) (lines 118 to 121)
- Round 55: THE TIME-LOCK LEAK KILLED + clan roles + leaderboard (2026-09-01, 435 tests, deployed) (lines 122 to 127)
- Round 56: encounters untangled + trade v3 (filters, sets, equipment) (2026-09-01, 439 tests, deployed) (lines 128 to 136)
- Round 57: keyboard equipping + item stats (2026-09-01, 443 tests, deployed) (lines 137 to 144)
- Round 58: upgrades, deployment, filter fix, and the lock sentry (2026-09-01, 443 tests, deployed) (lines 145 to 154)

### early-5-rounds-059-to-072.md

- Round 59: the invisible traveling event + the leak that survived round 55 (2026-09-01, 456 tests, deployed) (lines 1 to 11)
- Round 60: companion equipping — the inventory's character selector (2026-09-01, 458 tests, deployed; awaiting field test) (lines 12 to 21)
- Round 61: the stack learns about suspended surfaces — barter, tournaments, NPC trade (2026-09-01, 468 tests, deployed; awaiting field test) (lines 22 to 31)
- Round 62: role effects live, renown progress, quest markers everywhere (2026-09-02, 469 tests, deployed; awaiting field test) (lines 32 to 40)
- Round 63: quest states on villages, Ctrl+Period encyclopedia jump, announce polish (2026-09-02, 472 tests, deployed; awaiting field test) (lines 41 to 48)
- Round 64: upgrade paths became browse-then-commit (2026-09-02, 474 tests, deployed; awaiting field test) (lines 49 to 52)
- Round 65: the third quest-marker source (2026-09-02, 474 tests, deployed; awaiting field test) (lines 53 to 56)
- Round 66: set-honest equipping, barter stepping, incident priority, morale (2026-09-02, 479 tests, deployed; awaiting field test) (lines 57 to 67)
- Round 67: THE ORDER OF BATTLE FULL PASS (2026-09-02, 485 tests, deployed; awaiting field test) (lines 68 to 75)
- Round 68: board games, in-scene quest markers, bookmarks, persuasion odds (2026-09-02, 520 tests, deployed; awaiting field test) (lines 76 to 85)
- Round 69: field verdicts from a session + the deployment readout clobber (2026-09-03, 520 tests, deployed) (lines 86 to 96)
- Round 70: the fleet key, the share model, and per-row hints (2026-09-03, 527 tests, deployed) (lines 97 to 105)
- Round 71: the registry split — one file per screen family (2026-09-03, 551 tests, branch `refactor/split-known-screens`) (lines 106 to 109)
- Round 72: descriptors validate themselves, and the catalog is contract-checked against the game (2026-09-04, 569 tests, deployed) (lines 110 to 116)

### early-6-rounds-073-to-084.md

- Round 73: the input seam — the screen key table runs under the tests (2026-09-04, 580 tests, branch `refactor/input-seam`) (lines 1 to 4)
- Round 74: the location and sentry seams — every key table runs under the tests (2026-09-04, 591 tests, branch `refactor/location-seam`) (lines 5 to 8)
- Round 75: the coordinator split — partial files by responsibility (2026-09-04, 591 tests, branch `refactor/coordinator-split`) (lines 9 to 12)
- Round 76: one camel-case splitter (2026-09-04, 598 tests, branch `refactor/dedupe-helpers`) (lines 13 to 16)
- Round 77: chairs as navigation targets and sitting feedback — the board game's missing step (2026-09-04, 602 tests, deployed; awaiting field test) (lines 17 to 20)
- Round 78: the board becomes a grid, seats say reserved, busy characters say why (2026-09-04, 632 tests, deployed; awaiting field test) (lines 21 to 29)
- Round 79: the focus flag lies about people — the game's own talk rule, F sits, statuses while cycling (2026-09-04, 634 tests, deployed; awaiting field test) (lines 30 to 39)
- Research note (2026-09-04): Steam achievements while the mod is loaded — investigation only, nothing built (lines 40 to 48)
- Round 80: the setup program — install, update check, and Steam's Play button (2026-09-04, 657 tests, experimental; awaiting the user's Steam step) (lines 49 to 59)
- Round 81: the setup program becomes a window, and the "no Steam restart" question (2026-09-04, 657 tests, experimental) (lines 60 to 66)
- Round 82: the plain window title (2026-09-04, 657 tests, deployed) (lines 67 to 70)
- Round 83: Steam achievements as an opt-in switch (2026-09-04, 664 tests, deployed; the in-campaign effect awaits the user) (lines 71 to 78)
- Round 84: achievements confirmed, statuses off the guidance lines, and MAP LOOKUP (2026-09-05, 677 tests, deployed; map lookup awaiting field test) (lines 79 to 88)

### early-7-rounds-085-to-087.md

- Round 85: the lookup line shortened, Enter as the map click, PageUp/PageDown zoom, terrain and speed (2026-09-05, 695 tests, deployed; awaiting field test) (lines 1 to 10)
- Round 86: Shift+G as the map click, the status keys on F1-F4, the Manage Troops popup, trade price cues and rumors, the Ctrl+Space verdict (2026-09-07, 714 tests, deployed; awaiting field test) (lines 11 to 21)
- Round 87: the re-sit fix, the nearby-interactables ring, Mu Torere as a three-by-three, the encyclopedia's gates and troop tree (2026-09-09, 727 tests, deployed; awaiting field test) (lines 22 to 32)

### round-0088-game-update-1-5-7.md

- Round 88: the game updated to v1.5.7 — impact assessment and compatibility fixes (2026-11-23, 749 tests, deployed; awaiting field test) (lines 1 to 83)

### round-0089-first-1-5-7-session-and-approach-review.md

- Round 89: the first 1.5.7 session read, the board game from the seat, the clan's silent Space, and the 1.5.x approach review (2026-11-24, 797 tests, deployed; awaiting field test) (lines 1 to 49)

### round-0090-clan-drill-and-board-game.md

- Round 90: the board game played through, the clan screen as a drill, the log flood, and the approach review answered (2026-11-24, 813 tests, deployed; awaiting field test) (lines 1 to 26)

### round-0091-seats-conversations-popup-closes.md

- Round 91: seats name who sits there, conversations say their name once, popups say what their close meant, the role limit explained (2026-11-25, 831 tests, deployed; awaiting field test) (lines 1 to 13)

### round-0092-the-games-own-prompt.md

- Round 92: the game's own interaction prompt, the pause menu over conversations, the disabled card reason (2026-11-25, 879 tests, deployed; awaiting field test) (lines 1 to 12)

### round-0093-four-research-answers.md

- Round 93: field confirmations and four research answers (2026-11-26, 879 tests, docs only; proposals awaiting the user's word) (lines 1 to 23)

### round-0094-activity-words-and-menus.md

- Round 94: what people are doing in place of "busy", F on the latest choice, one line per board move, menus without "Menu", the sitting notice (2026-11-26, 1,015 tests, deployed; awaiting field test) (lines 1 to 46)

### round-0095-partners-heading-key-installer.md

- Round 95: one commit per concern, partners and seat kinds, Get Up and horses in the nearby list, the heading key, the board game's line order, the single-file installer, the landing page (2026-11-26, 1,097 tests, deployed; awaiting field test) (lines 1 to 66)

### round-0096-event-log-weapon-mode-enter.md

- Round 96: "following you", the event log on T, Y and Enter, the weapon's mode on X and U, "Loading.", Enter acting on the key's release, and a script that compares commits (2026-11-26, 1,161 tests, deployed; awaiting field test) (lines 1 to 66)

### round-0097-privacy-scan-and-horses.md

- Round 97: a privacy scan and its first full run, a horse reached at its side, and answers on the Combat Log, the names in the event log and the U key (2026-11-27, 1,292 tests, deployed; the horse fix awaits a field test, the privacy findings await the user's decisions) (lines 1 to 79)

### round-0098-scrubbed-copy-and-sound-research.md

- Round 98: private details out through a proven scrubbed copy, the fleet key quiet in scenes, "Reached" for people, twins in the nearby list, a smoke start that closes the game cleanly, and the sound research (2026-11-27, 1,330 tests, deployed; awaiting field test, and the user's word on three things) (lines 1 to 84)

### round-0099-scrubbed-history-in-place.md

- Round 99: the scrubbed history is in place, and what two more accessibility mods teach about sound (2026-11-27, 1,330 tests; nothing in the mod changed) (lines 1 to 50)

### round-0100-sound-plan-and-first-step.md

- Round 100: the sound plan approved, and its first step: the sound library runs inside the game (2026-11-27, 1,382 tests, deployed; the sound check awaits the user's ear) (lines 1 to 111)

### round-0101-sound-check-and-licensing.md

- Round 101: the sound check confirmed by ear, where the tick comes from, and the licensing situation (2026-11-28, 1,382 tests; no change to the mod itself) (lines 1 to 46)

### round-0102-sound-step-1b.md

- Round 102: step 1b of the sound engine: cue sounds with their codes, placement, sound files to judge by ear in three renderings, motion and cost measured, the device opened off the game's thread, the library's settings pinned and read back, the head model as ear data, and the combat study (2026-11-28, 1,591 tests, deployed; the auditions await the user's ear, the attack times a fight) (lines 1 to 142)

### round-0103-auditions-judged-and-first-fight.md

- Round 103: the auditions judged by ear, the cues a little less sharp, pitch as a sign of the distance, two measures that stand in for hearing, the first attack times from a fight, and the license questions (2026-11-28, 1,711 tests, deployed; the changed auditions await the user's ear, the license steps their word) (lines 1 to 128)

### round-0104-license-second-fight-comparison.md

- Round 104: the System Access library dropped, the MIT license, a second fight read, a sound test with one question per file, and four answers (2026-11-28, 1,725 tests, deployed; the four sound files await the user's ear) (lines 1 to 110)

### round-0105-hostile-category-third-fight.md

- Round 105: a Hostile category, the license's name, the third fight's verdict, two sound files from the user's asks, and what could let the assistant judge sound (2026-11-28, 1,739 tests, deployed; the Hostile category awaits a fight, the two files the user's ear, one download their permission) (lines 1 to 118)

### round-0106-hearing-quiz-friendly-neutral.md

- Round 106: the hearing quiz, Friendly and Neutral, finer pitch steps, the tick as a cue, and five answers (GitHub's old commits, friend and neutral, steering a horse, where Comma looks, the game's lock-on) (2026-11-28, 1,929 tests, deployed; the quiz and the new categories await the user in the game) (lines 1 to 110)

### round-0107-quiz-read-chest-horse-turn.md

- Round 107: the first scored quiz round read, a hitch that paused the sound, a person faced at the chest, and the path key turning a horse the way a rider does (2026-11-28, 1,948 tests, deployed; the chest-height facing and the horse turn await the user in the game) (lines 1 to 77)

### round-0108-path-beacon.md

- Round 108: round 107 confirmed in the field, and step 2 of the sound engine: the path beacon (2026-11-28, 2,029 tests, deployed; the beacon awaits the user in the game and two sound files their ear) (lines 1 to 89)

### round-0109-beacon-tick-and-tracking.md

- Round 109: the beacon confirmed in the field; its off-course sound becomes the tick; a tracking key; what the cost log shows; a rider's directions count from the horse; R names the view; and how an options screen would be built (2026-11-28, 2,060 tests, deployed; the tick-only beacon, the tracking key and the riding words await the user in the game, two sound files their ear, the options screen their word) (lines 1 to 137)

### round-0110-options-screen.md

- Round 110: the mod's own options screen on Shift plus F11, settings that change while the game runs, the beacon's sounds as options, an option to start in first person, and three answers (Backspace in battles, Shift plus Backspace, the "ten minute test") (2026-11-28, 2,150 tests, deployed; the options screen on the map and in a scene, the sound options and the first-person start await the user in the game) (lines 1 to 106)

### round-0111-order-panel-and-sweep.md

- Round 111: the options screen on Ctrl plus F11, the arrow keys' turn and the sound rendering as options, the battle order panel in words, and step 3 of the sound engine: a sweep of what is around you, and the director (2026-12-01, 2,338 tests, deployed; all of it awaits the user in the game, and four sound files their ear) (lines 1 to 176)

### round-0112-code-review.md

- Round 112: a code review, research and planning only (2026-12-01, 2,338 tests; nothing in the mod changed; the plan awaits the user's word) (lines 1 to 34)

### status-after-round-112-part-1.md

- CURRENT STATE (refreshed 2026-12-01, through round 112; round 112 was a review and changed nothing in the mod) — read this first in a new session (lines 1 to 45)

### status-after-round-112-part-2.md

- The section goes on (it began in the file before) (lines 1 to 34)

### status-after-round-112-part-3.md

- The section goes on (it began in the file before) (lines 1 to 2)

### status-after-round-112-part-4.md

- The section goes on (it began in the file before) (lines 1 to 68)

### early-notes-from-the-end-of-the-record.md

- Early roadmap (written 2026-07-15; status 2026-09-09) (lines 1 to 4)
- Steam-native launches (answered 2026-07-15; RESOLVED by round 80's setup program — kept as the design record) (lines 5 to 12)
- Early-project open items (status as of 2026-09-09) (lines 13 to 21)
