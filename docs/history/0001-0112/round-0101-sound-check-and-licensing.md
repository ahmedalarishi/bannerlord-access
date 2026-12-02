## Round 101: the sound check confirmed by ear, where the tick comes from, and the licensing situation (2026-11-28, 1,382 tests; no change to the mod itself)

The user's field test of the round-100 build:

- **Confirmed**: F11 at the main menu and in a town. The first press says the ready line, the second plays the two ticks. Left was on the left and right on the right. Nothing crackled or stuttered. Nothing held the game. Loudness: moderate and comfortable; as the user noted, it is relative to each player's own screen reader volume, and the tick is not too sharp, so even louder would do no harm.
- **Step 1a's gate is passed.** Step 1b is next.

Their two questions, both about rights:

1. **Where the tick comes from.** Nowhere: the mod makes it. `CueSynth.Tick` computes a tone of 2,000 Hz that lasts 60 milliseconds, rises within 2 milliseconds and dies away to a thousandth of its strength, as 48,000 mono samples a second, and hands them to the sound library. No sound file exists in the repository or in a release, so no sound has a license of anyone else's. The plan's point 6 (cue sounds are made by code) is what keeps it that way.
2. **The licensing situation.** The user's wish: the project completely open source, without any restrictions. Checked against each component's own text.
   - **The project's own work has no license yet.** Without one, nobody else has any right to use or change it, however public the repository is.
   - **Nothing that is bundled forces a license onto the project's own code.**
     - The two kinds of bundled license: LGPL (Tolk, the NVDA controller client, OpenAL Soft) and MIT (Harmony and what its package carries, when a release bundles it).
     - LGPL asks four things of a program that uses the library as a separate file: say that the library is used and under which license; ship the license text; leave the library replaceable; and put no terms on the program that forbid changing it for one's own use. An open license of any kind meets the last one.
     - MIT asks that its copyright notice and license text travel with copies.
     - No component is under the GPL itself. The GPL's text travels with Tolk only because Tolk's license is written as additions to it.
   - **The components, verified**:
     - *Tolk*: LGPL version 3 (its own documentation and source headers). The project publishes no builds, no releases and no tags; its code has not changed since 2019. The `Tolk.dll` in `libs/tolk` is the stock build other games and mods redistribute; which commit it was built from is recorded nowhere.
     - *The NVDA controller client* and *the System Access client*: the very files in Tolk's repository (their git object ids are identical). The first is LGPL version 2.1. The second comes under "its own license", which Tolk's documentation does not reproduce: **the one bundled file whose terms are not known.** This record and `libs/tolk/README.md` had called it "freely redistributable"; nothing checked supports that wording, and it is corrected.
     - *OpenAL Soft*: "version 2 of the License, or (at your option) any later version" of the GNU Library General Public License, by its source headers; parts under BSD 3-Clause and the PFFFT license.
     - *Harmony, when a release bundles it*: the BUTR Team's package carries Harmony (Andreas Pardeike), Mono.Cecil, MonoMod, iced and System.ValueTuple, all MIT, and no license file of its own.
     - *Build and test tools* (the Harmony reference, the game's reference assemblies, xunit and others): never distributed.
   - **What is not there**: no file of the game, no sound files, no code of other mods.
   - **What was missing and is added**:
     - `THIRD-PARTY-NOTICES.md` at the root: every bundled component with its file, license, source, and for Harmony's package the copyright lines and the MIT text.
     - The speech libraries' license texts now travel with the mod (`Licenses\Tolk` in the module folder and in the package), with the GPL version 3 text that Tolk's license builds on (`libs/tolk/COPYING-GPL-3.0.txt`). Until now only the libraries themselves were copied.
     - The notices file travels with the mod too (`Licenses\THIRD-PARTY-NOTICES.md`).
   - **Proposed to the user, awaiting their word**:
     - *The project's license*: the BSD Zero Clause License (0BSD). It is the user's wish as a license: anyone may use, copy, change and distribute the work for any purpose, with no condition at all, and without warranty. MIT is the same with one condition, that the copyright line stays on copies.
     - *The name on it*: "the Bannerlord Access contributors" rather than a personal name.
     - *The System Access client*: leave it out of releases. It is the only bundled file with unknown terms, its screen reader is no longer sold, and NVDA, JAWS and the Windows voices do not need it.
     - *Harmony*: keep it out of release packages (`-SkipHarmony` as the rule) and point players at the Workshop item, as today. It is untested on 1.5.7, and leaving it out keeps six more notices out of every release.
   - **To do before the first public release**, none of it urgent while nothing is published:
     - The setup program carries the three speech libraries inside itself. Their license texts and the notices must travel with it too: carried inside and unpacked beside the libraries, with a line in the window that says where.
     - A release that ships LGPL libraries as built files should offer their source from the same place: the source archive of OpenAL Soft 1.25.2 and of Tolk as release files, or at least the links the notices file gives.
     - A sentence in the README that the project is not affiliated with TaleWorlds (the notices file has it).
   - **Not verified**: TaleWorlds' own terms about mods. Its website answers automated reading with a bot check, which was left alone, and Steam shows no separate agreement for the game. What is known: TaleWorlds publishes modding documentation and tools and hosts mods on the Steam Workshop, and the mod ships none of the game's files. The user can read the terms in a browser.
   - **Worth knowing**: the code is written with an AI assistant, as the README says. A published copy of Anthropic's consumer terms assigns to the user whatever rights Anthropic has in the output. Whether such output is protected by copyright at all differs by country; for a license that restricts nothing, it changes nothing.

Two commits: the notices with the license texts in the package, and this record.

**Tool lessons**:
- A claim about someone's license is a claim like any other: "freely redistributable" stood in this record for four months and came from nowhere. Read the license, and where there is none to read, say so.
- A file's origin can be proved without trusting anyone's word: the two client libraries have the same git object ids as the files in Tolk's repository.

