# Decisions

The owner's rulings and the proposals they refused, one line each, with the round that holds the reasons. Open this before proposing a key, a wording or a default: what is here is settled, and proposing it again wastes a round.

The second part lists what was measured or tried and decided against, so that nobody builds it without new evidence.

A date in brackets is from before rounds were numbered. The round's record is under `docs/history`. For a round before 88, the index `docs/history/0001-0112/README.md` names the file and the lines.

## How the work is done

- Guide, don't handhold. No auto-walk, no teleport: navigation points the way and walking stays the player's. [47]
- Narration mirrors what sighted players see. A departure from it is put to the owner before it ships. [44]
- Two standing exceptions: attributes by their full names, also in a skill's "Governed by" line; and the game's window title without the engine's additions. [44, 82, 90]
- A round is one set of the owner's notes. It is cut into steps only when it is too big to check in one go, and that is said first. [113]
- Nothing counts as verified by silence. What the owner's notes do not mention has not been tested yet. No ceiling on untested work. [113]
- A choice that needs the owner's opinion is asked in the same round with the question dialog, the assistant's proposal first. [113]
- Wording can be overruled at any time until the mod is mature. [113]
- The owner's notes go into the repository in the assistant's words only. [113]
- A round's record is one file, in a folder for each hundred rounds. Grouping rounds into shared files was weighed and dropped: it only divides the number of files by four, and every lookup pays for it. [113]
- A document's size follows from how it is used. The limits are in `.claude/rules/docs.md`, and a test holds them. [113]
- The manual stays one page, searched by its headings. Chapters by area are the fallback if one page is too long. [113]
- The privacy scan runs by itself before every push, as a git hook that reads what the push sends: approved with the plan, built in step 2. [113, 115]
- One commit per concern, the round's number first, the round's record last. [95]
- Commits go to `main` and are pushed at every meaningful checkpoint: a push is also the backup against a lost disk. [2026-07-16]
- Refactors go through their own branch and merge after the owner's check in the game. [73]
- A changed behavior is revertible where the owner asked for that, and listed as a candidate for the options screen. [94]
- Privacy findings are reported before anything is fixed. Scrubs and history rewrites happen in a scratch copy with a backup. [97, 98]
- No release, public repository or forced push without the owner's word. [98]

## The project

- Steam first; single player only. [2026-07-15]
- NVDA is the screen reader tested with; a Windows voice is the fallback. [2026-07-15]
- The source lives outside the game's folder, which only receives builds. [2026-07-15]
- The folder above the repository may move, and the repository's own folder is named like the repository, `bannerlord-access`. The owner does the move, never a fresh clone. [113]
- The project's license is MIT, with the owner's name alone on its copyright line. [104, 106]
- The System Access library is not carried. [104]
- Harmony stays bundled with the installer. [103]
- The setup program checks each download against the SHA-256 that GitHub publishes for it. A file that differs is not installed. A file GitHub sent no checksum for is installed, and the program says it could not be checked: the owner left this case to the assistant, who chose what another accessibility mod's installer does. [115]
- The repository goes public later, by pushing the history into a newly created repository. [95, 106]
- Players get only published releases. A beta choice is in the backlog, for after the repository is public. [115]
- Support for screen readers that Tolk does not know is decided before a release. [105]
- Continuous integration: not now. It is on the list of things before the repository is public. [113]
- Translating the mod's words matters later. The rule "spoken text through one lookup" is staged, not retired. [113]
- The hearing-model tools that need large downloads are parked. [106]

## Keys

- Option categories switch on Tab and Shift plus Tab. [2026-07-16]
- Actions pressed all the time get free keys without a modifier. Rare status keys may use combinations. [2026-07-17]
- Conversation answers are chosen by number. Space and Enter stay the game's "continue". [2026-07-17]
- Combat on the numpad (7, 9, 8, 5, and 0 to block), with the letters J, L, I, K and H kept beside it. [26]
- The mission's letter keys stay as they are for now. A later "combat mode" may reshape them. [90]
- The status keys are F1 to F4, on the map and in character creation. They are not taken over in scenes. [86, 91]
- Shift plus G is the map click. [86]
- Ctrl plus Space is the alternate action everywhere. U stays the game's on screens inside a mission. [70]
- M snaps onto the path, Comma faces the target, Period repeats the directions. [47]
- Right arrow means "open a submenu". It is never used to step through things inside a text. [98]
- Equals tracks the chosen target. Shift plus Backspace was refused: Backspace is the game's order key in battles. [109, 110]
- The options screen is on Ctrl plus F11, the sound check on F11. [111]
- The hearing quiz is on Ctrl plus Shift plus F11, the owner's choice; Shift plus F11, its key since round 111, does nothing. [120]
- In a scene, Slash sweeps everything around the player and Shift plus Slash only the enemies. The owner's choice for now; it may change later. [121]

## Wording and what is spoken

- A direction is a word and exact degrees: "slightly right, 12 degrees". [2026-07-17]
- The interaction prompt is the name, then the bare action: "Chair, Sit". [92]
- A focused person the game will not talk to reads ", busy". [92]
- What a person is doing is spoken while choosing a target, never in guidance lines. [84]
- "Board game seat" for the seat at the board. [78]
- Game menus open with the game's own title or text, never with the word "Menu". [94]
- A conversation says "Conversation" once, when it opens. [91]
- "Hostile" is the name of the category of enemies, and it leads the list. [105]
- The path beacon is the tick ahead and to the sides, and the knock behind. [109]
- The board game says a move once. [94]
- The quest journal follows its screen: no time where the screen hides it; succeeded or failed for an ended quest; a log entry's task with its progress; on the saved games screen, the group's heading and the hero beside the selected save. [117]
- No redesign of the quest journal: the idea of Q22 is no longer wanted. [117]
- The settlement panel follows its screen: the parties after the people; the name first, then the numbers in the screen's order; the game's words for hearths, crime and a daily change, on the clan's fief panel too. [117]
- The settlement panel's issue rows give way to each person's quests on their own row, once the game's behavior is verified and the proposal weighed again. [117]
- The appearance screen follows its screen: the game's words, and the mod's names only where the screen has none; Skin Type and Change Clothing read; what the screen hides left out; the screen's order. [117]
- The board game's controls follow the screen: whose turn first; the roll and Roll Dice as the screen shows them; no setup row; the rules a page at a time; Forfeit. [117]
- The clan screen follows its screen: the panels in its order; no Members line, and no roles for a party whose only hero is its leader; the governor, the warnings, a warehouse's counts and the supporters' title read. A role row reads its holder, without the effects, which stay on the candidate cards. [117]
- Kept, though the screen shows no words there: "not assigned, by default" for a role no one holds; the short words of the clan screen's icon buttons, though the game has hover texts for most; "1 of 3" in the nearby list; "center" on the Mu Torere board; "Upgrades to" and "Upgrades from" on a troop's page. [117]
- The kingdom screen follows its screen: both policy lists under their headings; Manage or Disband by whose army it is, with the game's line, and no "closes this screen"; no war score; a tribute under the kingdom that pays; each row the screen's columns, and the selected entry's panel as rows of its own; an election's options with those who back them; the screen's words where nothing is selected. Casualties stay numbers, since a bar cannot be heard. [117]
- Kept on the kingdom screens: the mod's words where the screen shows an icon, a bar or a picture, such as "ruling clan", "win chance", "your army" and army management's two headings. [117]
- Army management: a party in the army reads its leader's name, and its ships where it has any, as the screen does. [117]
- Kept as round 117 built them: on the settlement panel, a village's state in words, "Parties" without a count, a party's row as its portrait shows it, and Ctrl plus Period on a party doing what a right click does; on the appearance screen, the buttons in the column's order, "Markings" where the game's hover text is empty, and what the screen hides left out. [118]
- Kept as round 117 built them: on the clan screen, Change leader last, a party's size after its name, "warning" and "warehouse", and the supporters' title without the total; on the board, "Dice, not rolled" and "1 of 2". [118]
- Kept as round 117 built them on the kingdom screen: "Owner:" before a fief's owner; no Fiefs line without fiefs; the panels' titles as headings; "likelihood" after the support bar's percentage; no word for a new army's ring; no war or peace icon on a row; "selected" after the toggle that is on; "Clans:" and "leader"; the bars with the kingdoms' names; the war log without its last period; "Battania, At War: Sturgia". [118]
- Kept as round 117 built them on the election popup: a backer's weight as "slightly favors", "strongly favors" or "fully pushes", the sponsor's too, and no heading word before the backers. [118]
- Change Clothing says "selected" while the figure is dressed, as its toggle shows. [118]
- How to Play: each page of the rules is a row of its own under it, read with Up and Down, its title and number first. Right and Left no longer turn the page. The owner's verdict after trying the arrows at the board. [119]
- Army management in a siege: the army's cards leave out a party's cost and "in the army", as the screen hides them. [118]

## Design

- The screen's own text is a position above the first item. Home goes to it, End to the last item. [30]
- Left and Right open and close a group inside a list. [2026-08-11]
- Upgrade paths: Left and Right preview, U commits. [64]
- The board is a grid, read like a chess board. [78]
- The clan screen is a drill: Right opens a row's panel, Left returns. [90]
- F acts on the latest choice from either list. [94]
- H steps between headings; a heading says "heading", a row that opens another list says "submenu". [95]
- Space on a party in the settlement panel opens its popup, which reads the party's description, food, speed and view distance, then its actions as rows; Space on one takes it. The party's row stays as its portrait shows it. [118]
- The party's popup closes on Left, back to the party's row, and on its last row, Close, for its X button. Every other way out closes it too, since the game holds time still while it is open. [118]
- The party's popup opens by reading its name and its lines, then stands on its first action; a party without actions stops on its last line. [118]
- The beacon leads to the tracked target and to nothing else. [109]
- The beacon calls a path "on course" within ten degrees of where the player heads. [108, 121]
- The sweep keeps its pace of five sounds a second. [121]
- The beacon goes on while a sweep plays. An option has it rest instead, as it did before. [121, 122]
- Enemies, friends and neutral people each have a sound of their own. The neutral one is very soft, since it is heard the most, and plain: someone on no side needs no high profile. [121, 122]
- The path beacon is silent while the sound check on F11 plays its two ticks, which are the beacon's own sound. [111, 121]
- A walk that stops against something: measure first. At each press of M the log gets the way for the player's own width too. Nothing about walking or the path changes until that has shown the cause. [121]
- Sound: an engine of the mod's own, with OpenAL Soft as the mixing core behind a seam. [100]
- Sound is designed for headphones and for first person, where the game hears from the character's head. One code for each thing a sound says. [100]
- Sound: a nearer cue is higher in pitch. [103]
- Combat warning sounds follow sight and fade toward its edge; nothing for a foe straight behind. Under question since the fights of rounds 104 and 105: see the open questions. [100]
- The game's own "Lock Target" stays the game's. A key for it may come later. [107]

## Settings

- Start in first person: an option, off by default. [110]
- Steam achievements: an opt-in switch, off by default, in the setup program and not on the in-game options screen. Cheat detection is untouched. [83]
- A change on the options screen holds, is spoken and is saved at once, with no confirm step. [110]

## Measured or tried, and decided against

- No reflection cache. A read costs about half a microsecond and an idle frame makes less than one. The cost of a key press on a long list is the row list being rebuilt, not the lookup. [113]
- No test groups that skip tests. The suite is made fast instead. [113]
- No file inventory kept by hand. Each source file says what it is in the comment above the type it is named after, and `tools/dev/list-files.py` lists a folder from those comments. [113]
- No coverage target. Coverage is a map of where tests have never been. [113]
- No copy of the game's talk rule in the mod. The game's own prompt and verdict are asked. [92]
- No guessing of a "dismiss" method on an unknown popup. A guessed call could accept something. [2026-07-18]
- No gamepad emulation. The game's screens are reachable through their view models. [2026-07-15]
- No sound banks for the game's own sound engine: code cannot set a sound's pitch or filter there, and the engine drops sounds in battles. [98]
- No instant turn of a ridden horse. The path key holds the rider's own turn key. [107]
- No hand-mirrored "threat" measure as the gate for warning sounds. The attacker's own target, asked of the game, sorts the blows. [105]
- No dip of cue volume while the screen reader speaks: the mod cannot know when it speaks. [100]
- Giving each thing a slightly different pitch, and pressing a crowd's volume together: both were tried and dropped by the two mods studied. [99]
