## Round 104: the System Access library dropped, the MIT license, a second fight read, a sound test with one question per file, and four answers (2026-11-28, 1,725 tests, deployed; the four sound files await the user's ear)

The user's seven notes on round 103, taken in their order. Between the two rounds they fought in the arena a second time, with round 103's fixed log.

Five commits: the dropped library, the license, the second fight with the attacker's target, the comparison audition, this record.

### 1. The System Access library is no longer carried (the user's decision)

Drop it, and add it later with the newer bundle if someone uses it.

- `libs/tolk/x64/SAAPI64.dll` is gone, and so is its copy inside the setup program (`EmbeddedNatives`: Tolk and the NVDA client now).
- **Nothing else changes**: Tolk looks for the file by name when it starts and does without it when it is missing.
- **The door stays open with one line**: the mod still preloads a `SAAPI64.dll` when one lies beside `Tolk.dll` (the preload was always marked "not required", and a missing file is a debug line). A System Access user can put the makers' own MIT build there, and bundling it later needs the file and its notice and nothing else.
- `tools\deploy.ps1` removes the old file an earlier deploy left in the game folder, by its checksum, so a newer build someone added stays. It did so on this machine.
- The notices have a short "not carried" entry with the makers' repository; `libs/tolk/README.md` keeps the old file's size and checksum for the record.
- **Guards** (`BundledLibrariesTests`, and one more fact in `EmbeddedNativesTests`): the speech libraries carried are exactly Tolk and the NVDA client; every library a release carries is named in the notices; the notices name no carried file that is gone.
- The privacy scan's accepted finding inside that library stays in `tools/privacy-allow.txt`, for now.

### 2. ZDSR, the Chinese screen reader (the user's item 1.1: is it supported by what we have)

Searched; nothing built.

- **Not directly.** Tolk's own list of screen readers is JAWS, Window-Eyes, NVDA, SuperNova (32-bit only), System Access, ZoomText and the Windows voices. ZDSR is not on it, and Tolk's code has not changed since 2019.
- **What a ZDSR user gets today**: the Windows voice. With no screen reader that Tolk knows, the mod falls back to it. The game's text in Chinese then needs a Chinese Windows voice.
- **ZDSR has its own interface** for programs: a library named `ZDSRAPI.dll`, in 64 bits `ZDSRAPI_x64.dll`, with calls to start, speak, stop and ask whether it is speaking. Other libraries speak through it: Prism, UniversalSpeech, accessible_output2, SpeechCore. Civ V Access ships `ZDSRAPI.dll` with its release.
- **A route that exists without us**: a community project is a stand-in for NVDA's client library that passes everything on to ZDSR and to BoyPCReader (`sig-a11y/BaoYi-fake-nvdaControllerClient`; all rights reserved, so not ours to carry). Because the mod talks to NVDA through that standard library, such a stand-in in place of `nvdaControllerClient64.dll` would carry the mod's speech to ZDSR. Not verified: whether a 64-bit build of it exists, which this game needs.
- **What proper support would be**: a small speech provider of the mod's own that calls ZDSR's library, behind the existing `ISpeechProvider` seam, tried before Tolk; or moving from Tolk to Prism, which knows ZDSR, BoyPCReader and PC-Talker as well. Either needs ZDSR's library, the terms it comes under, and someone who runs ZDSR to test with. Backlog; the player manual says today's truth.
- The manual's setup section now says which screen readers are spoken through directly: NVDA tested, JAWS and ZoomText by Tolk's own documentation, and any other one through a Windows voice.

### 3. The project's license: MIT (the user's decision)

Their decision: MIT, as most accessibility projects do.

- `LICENSE` at the root: the MIT text. The name on its copyright line is "Bannerlord Access contributors", the name proposed in rounds 101 and 103, not a person's; raised again in the reply.
- MIT's one condition is that the copyright line and the license text stay with copies. So the text travels: both scripts that build a release copy it into the mod's `Licenses` folder as `LICENSE.txt`.
- The front page has a License section; the notices say which license covers the project's own work.
- **Guards** (`ProjectLicenseTests`): the license is there with its copyright line, the front page and the notices name it, and both scripts take it along.
- Until this round the project's own work had no license at all.

### 4. Harmony's check start: on the pre-release list (the user's item 3)

Not done, by their word. It is the first entry of the new pre-release list in the live status.

### 5. Why the level difference shrinks toward the side in the binaural rendering (the user's item 4: explain, change nothing)

No code changed. The explanation, with its source:

- **It is how a head works, and the library is being faithful to it.** Sound bends around a head. At the ear on the far side, the waves that travelled around the front of the head and around the back meet again. When the source is straight to one side, the two ways are equally long, the waves arrive in step and add up: the far ear gets a patch of extra loudness. Physics calls it the bright spot. So for a single tone, the far ear is quietest when the sound comes from somewhere ahead of the side, and the difference between the ears is largest there, not at 90 degrees.
- **Measured on people**: Macaulay, Hartmann and Rakerd (Journal of the Acoustical Society of America, 2010) measured the level difference of single tones at listeners' ears, found it largest near 55 degrees and falling toward 90, and found that the listeners' judgements of where a tone came from went wrong at the large angles.
- **Why the ping shows it and noise does not**: the bright spot sits at different angles for different frequencies. A sound made of few tones, as the ping is, lands on it; a sound with all frequencies averages it away. Measured in round 103: the ping's difference goes from 10.9 to 7.8 dB between 45 and 90 degrees, a burst of noise's from 12.2 to 15.8 dB through the very same ear data.
- **What a real listener has instead**: the time difference, which does grow toward the side (555 to 882 millionths of a second for the ping), and turning the head. The directions are much easier to tell while turning.
- **Is it unfixable**: it is not a fault, so there is nothing to fix in the library. What can be chosen, none of it a cheat and none of it done:
  - the other rendering. The mod's own head model is a simplification on purpose: both signs grow together toward the side. The players of darkvision-wotr tuned such a model by ear. It gives up realism for readability, openly.
  - a cue with more to it than a few tones, such as a short breath of noise at its start, as most sounds in the world have. The ear data stays untouched; the sound simply gives the ears more to work with.
  - nothing: leave it, and rely on turning, as a sighted player's ears do.
- The fourth file of the round's sound test puts the first choice to the user's ear without saying which way is which.

### 6. Can anything let the assistant judge sound (the user's item 5: a workaround, an MCP listener)

Searched; nothing installed.

- **Directly: no.** The model behind the assistant takes text, pictures and PDF pages. The app's file reading does not take sound files. Whether sound returned by a tool would reach the model is documented nowhere that was found, and other binary tool results are reported to be saved to disk with only a note passed on.
- **A listener by proxy exists.** There are small servers of the kind the user means that hand a sound file to another AI model which does take sound, and bring its answer back as text. One is named Claudio, built for Claude Code on Google's Gemini; it needs a Google key from the user, and the sound files go to Google.
- **Its limit is exactly where the need is.** Google's documentation says such audio is mixed down to a single channel and reduced in quality before the model hears it. Left and right, ahead and behind, and anything about the two headphone renderings are gone by then. What is left is what one channel carries: whether a pitch rises, whether two sounds differ, whether something clicks. Those the mod's own measures already answer, with numbers that can be checked.
- **How it would have to be used, if at all**: first on questions whose answers the measurements already give, to see whether it can be trusted, and only then on open ones such as "which of these two is harsher".
- **The stronger proxy is a model of human hearing, not an AI.** The Auditory Modeling Toolbox (free, for Octave or MATLAB, more than sixty published models) has models that take the sound at the two ears and predict where a listener would say it came from, front and back mix-ups included. That is the direction-judging the user's ears do, as tested science. It needs Octave and the toolbox downloaded, and work to feed it the mod's renderings.
- **What the assistant can do today without anything new**: look. Pictures are readable, so a picture of a sound's frequencies over time is a real second sense, for clicks, glides and overtones.
- **Proposed, awaiting the user's word**: the hearing models as the next measure, when the quiz shows which directions are hard; the AI listener only if they want to try it, since it needs their key.

### 7. The second fight, and whom each attacker was after (the user's item 6)

- **The session** (an arena practice, on round 103's fixed build): 80 attack lines, no warning.
  - 39 blows were measured.
  - 33 attacks reached nobody, or someone else. 5 wind-ups were given up.
  - 3 lines read "wind-up not seen", each for a fighter exactly seven meters away, who came into reach in the middle of a swing. **The follow-through fix holds.**
- **The times agree with the first fight.** The swing to the blow: one-handed polearms 0.44 to 0.66 seconds (22 blows), one-handed swords 0.38 to 0.49 (10), two-handed polearms 0.42 to 0.55 (7). A whole attack: half of them under 1.03 seconds, the shortest 0.69. Both fights together: 85 blows.
- **The game's threat measure does not sort the blows.**
  - It was zero for some of the blows that landed. In each of them the attacker stood behind the player (more than about 143 degrees off their look), faced them, and hit. The game's block assistance does not count such an attacker: a block cannot stop a blow from behind.
  - It was as high as it gets (0.60) for a sword swing from 1.1 meters straight ahead that reached nobody.
  - With "0.25 or more at the wind-up" as the test, 19 of the 39 landed blows pass, and 8 of the 33 others.
  - What did differ was the distance: landed blows began 1.1 to 2.8 meters away, half under 1.9; of the others, half began beyond 3.7 meters.
- **So the measure answers "would the block assistance see this attacker", not "is this blow meant for me".** The second question is now asked of the game directly: `Agent.GetTargetAgent()` names the target of a fighter the game steers. `AttackTarget` (you, someone else, nobody) rides on each line after the threat, and both values are given when the target changed between the wind-up and the swing. A rider is named as one ("Vlandian Light Cavalry, mounted, ..."). Tests first; deployed.
- **A fact for step 5, raised with the user**: the plan's rule is that warning sounds follow sight, with nothing for a foe straight behind. In this fight that rule would have left some of the landed blows without a warning. A sighted player does not see those coming either. Their rule stands until they say otherwise.
- These are the numbers of a fight without any warning sound.

### 8. The sound test, one question per file (the user's item 7)

The round-103 list was five files in two folders with open questions.

- **A comparison audition** (`Comparison` in the tests): one scene in two renderings, back to back in one file, saying only "Way one." and "Way two." Which rendering each is stands in `which is which.txt` beside it, for afterwards. The first one plays "ahead and to the right", "right" and "behind and to the right": way one through the library's ear data, way two through the mod's head model. A blind comparison: the listener is not told what to expect.
  - Tests hold that it is the same scene twice, on the same clock; that neither its name, its question nor a spoken label gives the renderings away; and that the two ways measurably differ.
- **Four files in `dist\sound-auditions\listen next`**, numbered, with `questions.txt`:
  1. pitch for distance: does the pitch help to judge how far, and is the change about right, too small or too big.
  2. far or behind: without the words, can far be told from behind, and if two of the four sound alike, which.
  3. softer sounds: is the sharpness right now, still too sharp, or now too dull.
  4. two ways: in which way is "ahead and to the right" easier to tell from "right".
- The folder is assembled by hand from the rendered files; `tools\render-auditions.ps1` writes the `compare` folder with every run.

### Other things in this round

- **Round numbers**: the four commits were first made as "Round 103" and rebuilt as "Round 104" before any push, with the comments that name the round. A round is a set of the user's notes.
- **The game's copy**: the round-104 build is deployed and passed a check start (the main menu reached, zero warnings, the game closed through its window). The user's logs were copied aside first.

**Mod words this round**: none spoken in the game. In files: "Way one." and "Way two."; "target: you", "someone else", "nobody" and "mounted" in the timing log.

**Tool lessons**:
- A measure borrowed from the game answers the game's question, not ours. The block assistance asks whom a block could stop; a warning asks whom a blow is meant for. The second fight showed the difference in twelve lines.
- When an instruction can be misread, change the material, not only the wording: one file with both versions inside needs no folders to be understood.
- A round is a set of the user's notes. Check the number before the first commit of a turn, not after the fourth.

