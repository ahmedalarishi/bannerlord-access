## Round 97: a privacy scan and its first full run, a horse reached at its side, and answers on the Combat Log, the names in the event log and the U key (2026-11-27, 1,292 tests, deployed; the horse fix awaits a field test, the privacy findings await the user's decisions)

The user's session on the round-96 build, log-read: zero warnings, zero errors.

- **Confirmed by the user**: the event log on T, Y and Enter, read back with map events (people captured and so on); the Combat Log row flipping; "following you"; "Loading."
- **Confirmed by the log**: the Mounts category ("Mounts: 2 targets."), and X answering with one line where U answered with two.
- **Not exercised**: a weapon with two modes; Enter after a story notice or on the deployment screen. The pause menus in the log opened by themselves each time the game window lost focus, which is the game's own behaviour.

Four commits: the privacy scan, the horse fix, a correction to the scan found by its first run before a push, this record.

1. **The privacy scan (the user's item 1)**. They asked for a mechanism that detects usernames, file paths and private tokens such as a GitHub token or API keys, then a scan of the entire code base and commit history, and to be told first of anything that comes up. So this round reports and changes nothing it found.
   - **The mechanism**: `tools\privacy-scan.ps1` builds and runs `tools/PrivacyScan` (net472, in the solution, 10 files, 2,735 lines; 123 tests in `tests/BannerlordAccess.Tests/PrivacyScan/`). It reads and reports only.
     - **Rules** (`Core/RuleCatalog.cs`), one line at a time, with a cheap pre-check per rule and a time limit per line:
       - credentials by their issuers' shapes (GitHub, Anthropic, OpenAI, AWS, Google, Slack, Stripe, NuGet), private key blocks, signed web tokens, a password inside a web address, a value in quotes or bare assigned to a name that says password, secret, token or key, an authorization header;
       - personal data of anyone: an account name in a folder path in every spelling (single and doubled backslashes, forward slashes, the shell's form), a home folder, an e-mail address, a Steam id, a Steam account number in a userdata path, a Windows account identifier;
       - one machine's layout: a drive folder (reported by drive and first folder), a cloud-synced folder with the folder inside it, a network share, a network address, a network card address;
       - file names that are private whatever they hold: key files, local settings files, editor state.
     - **This machine's own names** (`Core/IdentityTerms.cs`) are read when the scan runs and are stored nowhere in the repository: the Windows account name, its folder, the computer's name, and the private terms in `.git\info\privacy-terms.txt`, a file inside `.git` that git cannot commit. The owner's login in the remote address and the name commits are signed with are public names: counted, never a failure.
     - **Where it looks** (`RepositoryScan.cs`, `Git/GitRepository.cs`): the working folder's tracked and addable files; every object any branch, tag or remote branch reaches (`git rev-list --all --objects`, read through one `git cat-file --batch --batch-all-objects`), so every version of every file; commit and tag messages; the signatures; `.git/config`; and built files on request, zip packages from the inside. A binary file is read three ways: as UTF-8, and as two-byte text from offset 0 and from offset 1.
     - **The report** (`Core/ScanReport.cs`): one finding per rule and value, with every place it stands: in a file now (with its lines), only in the history, in a commit message, in a signature, in the local settings, in a built file. A secret is never printed in full; this machine's names are masked unless asked. Each finding carries a short id (a hash of rule and value).
     - **The allow list** (`tools/privacy-allow.txt`): accepted findings with a reason, by `value:ID` or `path:GLOB`. A line without a reason is refused; an entry that accepts nothing any more is named.
     - **Exit code** 0 nothing open, 1 findings, 2 something could not be examined (a line a rule could not finish, a file too large, an object git no longer stores): never to be read as clean.
     - **The standing guard**: `RepositoryPrivacyTests` runs the credential rules over the working folder on every `dotnet test`.
   - **Proven before its result was trusted** (round 88's rule):
     - `RepositoryScanTests` builds a scratch repository with a planted finding in each hiding place and requires every one: a line removed later, a deleted file, a branch that is not checked out, a binary file, a commit message, a tag's message, the signatures, a file not committed yet, the local git settings, a built file, a zip package.
     - On the real repository the scan's lines were compared with plain `git grep` over every commit for the account name: the same three line shapes, nothing more.
     - Two more independent sweeps over every version of every text file: lines with a credential word outside the two big documents (16 distinct lines, all program text), and every unbroken run of 32 or more letters and digits (817 distinct: test names, the solution's and the manifest's identifiers, one session folder id; nothing shaped like a key).
   - **Four faults found by running it for real, fixed**:
     - On Windows, .NET puts a byte order mark on a redirected standard input when the console speaks UTF-8, and git read that mark as part of the first object id (the tests passed, the command line failed). The scan no longer writes to git at all.
     - A time range, two clock times with a hyphen between them, read as a network card address; the rule now wants one separator throughout.
     - A token after "token:" was filed under the general rule; among equally serious findings the rule listed first, the more specific, now wins.
     - The first scan before a push called the allow list's entry for built files unneeded, in a scan that had read no built files. An entry is called unneeded only by a scan that looked everywhere it could apply: the history and a built path. This is the round's third commit.
   - **The first full run** (Nov 27; 303 working files, 1,230 file versions, 167 commits, the local settings, 86 built files):
     - **Secrets: none**, in any place.
     - **The owner's private terms** and the computer's name: nowhere.
     - **Signatures**: one author and committer on all 167 commits, with GitHub's no-reply address. 165 commits carry a co-author line for Claude with Anthropic's no-reply address.
     - **Open, the owner's decisions**:
       - (a) Folder paths in the documents.
       - (b) **The build's folder is inside the built files**: the mod's library and its debug file, the setup program and its debug file, in `dist\`, in the package zip and in the game folder. A build writes the folder it ran in into what it produces. Nothing has been published; a release built as things stand would carry it.
       - (c) A fixed game folder as the default of `tools/deploy.ps1` and `tools/run-bannerlord.ps1`, and sample data in one test.
       - (d) What the older versions of this file hold.
     - **Accepted in the allow list**, each with its reason: false alarms (a comment in `.gitignore`, three invented folders in the setup tests) and other people's published files (the maker's build folder inside the System Access library, which also travels inside the setup program; the Harmony package next to the mod's package).
     - **Public by design**: the owner's GitHub login, in the README's download link, the build guide, `UpdateChecker.cs`, this file and every signature.
     - **What no pattern can judge, raised with the user**: this file is a work diary, and a public repository shows the current file and all 145 older versions.
   - **Proposals put to the user, none applied**:
     1. Build without the folder (path mapping and a deterministic build; the debug file left out of the package or built clean), and `-Built dist` as a gate before every release.
     2. Take the folder paths out of the current files; the two tool scripts would find the game through Steam's own library file, as the setup program does.
     3. The history, decided when the repository is about to go public: rewrite it (every commit id changes, one forced push; feasible while there is one author and no fork), start the public repository from a single commit, or accept it.
     4. One editorial pass over this file before it is public.
     5. On GitHub, once public: secret scanning with push protection.
   - **Routine from now on**: the scan before every push; with `-Built dist` before a release.
2. **A horse is reached at its side (the user's item 6)**.
   - **The log**: "Reached Rouncey." at 2 meters; "Nothing to interact with nearby." twice; F, "Nothing to interact."; Comma, then F again, the same. The readout "aim 43 degrees down" from eye height puts the player 1.82 meters from the horse.
   - **The cause, decompile- and data-verified v1.5.7**:
     - `Agent.CanInteractWithAgent` for a riderless mount needs `CanReachAgent`: the distance between the two positions under `GetInteractionDistanceToUsable`, which is 1.75 meters for a mount (3 for a person). A horse's position is its middle.
     - `monsters.xml`: the horse's body capsule runs from 1.0 meter ahead of its position to 0.57 behind, radius 0.4; a person's has radius 0.37. So a player who walks straight at the head is stopped 1.0 + 0.4 + 0.37 = 1.77 meters away: out of reach for good. From behind it is 1.34, from the side 0.77.
     - `MissionMainAgentInteractionComponent.FocusTick` focuses a mount only when it is riderless and in reach, with a ray 0.3 thick; the capsule sits 1.15 meters up, so a camera aimed at the horse's feet passes under it.
     - The mod called every target reached at 2 meters, led to the horse's middle, and aimed Comma at its feet.
   - **The fix**:
     - `NavTarget.InReach`: the game's own verdict where it has a rule. `MissionNavigator.Tick` announces arrival by it; without it arrival stays the plain 2 meters, re-armed at 4.
     - `NavTarget.FacePoint`: what Comma turns to when the place to walk to is not the thing itself.
     - `MountNavTargetSource`: the target is the spot beside the horse (the two capsule radii plus 0.25 meters from its middle), on the player's side of it, and on its left for a player within 0.3 meters of its middle line, so the spot does not jump from side to side; in reach is `Agent.CanReachAgent`; the face point is the middle of the body capsule. For a rider, a horse is only a place (no verdict).
     - `NearbyInteractableSource`: a riderless horse within 3 meters that is still out of reach is listed with the reason, and F says it in full; the same choice mounts once the player has stepped in. People too far to talk to stay out of the list as before: walking towards a person always ends in reach, walking towards a horse's head never does.
   - 7 tests (the navigator's arrival and facing, the sentence, the list entry and the bracket target).
3. **The Combat Log row (the user's item 2.1), confirmed from the decompile**: `MPChatVM.IncludeCombatLog` writes `BannerlordConfig.ReportDamage`, the game's "Report Damage" option, and hides the log's lines of the category "Combat". `CombatLogData` builds the damage reports only while that option is on. So: on, every hit the player deals or takes in a fight is written to the log with its damage, and spoken as it arrives; off, the game writes none.
4. **Names in the event log (the user's item 2.3: can a name there open its encyclopedia page?)**. Research only.
   - The messages carry the links: they are built from the game's link texts (`Hero.EncyclopediaLinkWithName`, `HyperlinkTexts.GetHeroHyperlinkText`: an anchor with `href="event:..."` around the name), which the mod strips before speaking.
   - **The game's event log does not use them**: `SPChatLog.xml` has no `Command.LinkClick`, its text widgets do not accept events, and `MPChatVM` has no link method. A sighted player sees the names coloured and cannot click them.
   - **Found on the way**: 15 other prefabs do wire `Command.LinkClick`, among them `GameMenu.xml` and `SPConversation.xml`. In a settlement menu's text and in a conversation line a sighted player can click a name and land on its encyclopedia page. The mod offers that nowhere: a parity gap.
   - **Proposal, awaiting the user's word**: Ctrl plus Period on a screen's text opens the page of the name in it, with Right stepping through the names when there are several (the upgrade preview's pattern). In menus and conversations that is parity; in the event log it is an extension, and the log would close first.
5. **U in a scene (the user's item 3)**: "No weapon in hand. Can't access fleet menu right now!"
   - The log: X drew the mod's line alone; U drew both, six times.
   - U is two keys in a campaign scene: the weapon mode key (round 96) and the fleet panel key, which SandBox's `MissionSingleplayerViewHandler` answers with its refusal in every mission (round 70). A sighted player sees that line in the log on every U as well.
   - **Proposal, awaiting the user's word**: in scenes, leave the fleet line unspoken when it answers a U press, revertible in `settings.txt`. Until then X is the clean key.

**Mod words this round (raised)**: "too far to mount, come to its side" in the nearby list, and "{name} is too far to mount, N meters. Come to its side." on F.

**Tool lessons**: in a shell here-document, a backslash followed by a letter or by another backslash does not survive reliably on its way into a Python string (a project reference turned into a tab; a regex lost half its backslashes). Edits with backslashes go through the Edit tool or a script file written with the Write tool. A wait loop that watches the mod's log must first see a new session's first line: the old log already holds "Main menu".

