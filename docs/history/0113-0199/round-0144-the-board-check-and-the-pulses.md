# Round 144: the board check, and the pulses

Started and finished 2026-12-12. State: finished. Cut into two steps, said first: the log, the merge and the log's one fault; then pulses, the rest of the sound plan's step 3, built as round 143 decided them. An independent read of the code of pulses followed, and four small mends came of it.

## The owner's notes

Given in the assistant's words, as always.

1. The board game was tested, and the work may go on.
2. The logs are to be read for anything odd.
3. Then the plan goes on, by the research that was done: the pulses, as round 143 decided them.

## What was decided, and why

The owner's rulings on pulses are round 143's, and `docs/DECISIONS.md` has them: no key, one switch on the options screen, off from the start, and all people once they are on. What follows is the assistant's, within those rulings, and the owner can overrule any of it.

- **Two steps.** Pulses were too big to check in one go with the merge. The merge and the log's fault were pushed first.
- **The merge.** The owner's check at a board was its condition, and the session's log bears the check out. The branch went into `main` without a merge commit, as the smithy's and the trade's did.
- **A file that is already right is left alone.** The log's one warning was a slow opening of the sound output, and most of the time went into writing two files that are the same at every start. The cause was mended, and nothing was done about the warning itself.
- **The sound output opens as before**, the owner's word. Q73 was put to them with the question dialog, with the session's numbers: 12 seconds, nearly 11 of them on the two files, about a second and a half for the rest. They chose to leave it and to watch the next logs. Opening at the main menu was offered and not taken. `docs/DECISIONS.md` has the ruling, and Q73 left the open questions.
- **The words of the five rows** on the options screen are plain wording: "Pulses", and "Hostile in pulses", "Friendly in pulses", "Neutral in pulses", "Things in pulses".
- **The build guide was split by purpose.** Five lines on the new scenes took it past its limit, so its section on the sound auditions became `docs/SOUND-AUDITIONS.md`, word for word. Nothing was trimmed.

### Where the build left round 143's sketch

- **A rank of its own, below guidance.** The sketch called pulses standing guidance. They have to rest during a sweep whatever the beacon does, and the beacon may go on under a sweep: one rank cannot do both. A hold of the stage can now say which one lower rank it leaves on.
- **The rule of 40 milliseconds without passes.** The sketch pushed a later pulse past an earlier one over a schedule. Built, the rule is held as sounds are taken: the one that was due first goes first, the other waits its turn. It is true of what the ear gets at any frame rate. At 60 frames a second it comes to 50 milliseconds, so one kind sounds 20 times a second at the most there, not 25.
- **The reads are bare.** A look at the scene and the read for a frame both ask the game for less than the brackets do. A source says which categories it can have, so a look for people passes the doors by, and the source of people gives a place without a name. Read from the game's code, v1.5.7: a person's name is put together from its text at every call.
- **One place for each kind, not three.** A sweep keeps three of twelve places for each kind. Of six, one each leaves two to whoever is nearest.
- **The set does not flicker.** What sounds already counts as a fifth nearer than it is, against another thing for a place and at the end of the reach.
- **A thing's pace changes at its own sound**, by where it is then, and not at the look.
- **The log's lines live in the system.** The beacon's cost line is written by the scene's part. Pulses write theirs themselves, with what sounded.
- **One sound for a kind.** A kind's row for a sweep chooses its pulse too: the sound says what someone is, wherever it is heard.
- **Eight voices.** The sketch left the budget's number open. Six things seldom fill eight voices: a thing whose sound was held back can have two for a moment. The budget is there for when the numbers change.

## What was done

### Step 1: the log, the merge, and the log's one fault

- The session's log was the branch's build, made from 13c9120: 515 lines, one warning, no error, nothing private by `tools/log-privacy.ps1`. One whole game of Mu Torere in five moves, each with its "Board game move committed to" line, and the opponent's move before each turn.
- The board game's branch is merged, and the plan of December 2026 is done. B9 left the field tests, confirmed by the owner and shown by the log. B8 left, shown by the log. Of B2, Home's line is in the log; Period at the board is not, and stays.
- The one warning: the sound output took 12342 ms to open, 10801 ms of it in the step that wrote the library's settings and the mod's ear data into the game's folder. A file that is already right is now left alone, and the line "Sound library prepared:" says which were written. The files' part became a class of its own, `Audio/LibraryFiles.cs`, with tests.
- Looked at and found in order: the forfeit question read twice, each time after a key; "I'll be white" chosen by its digit while the cursor stood on the other answer; the player's own name before "Great, let's begin!", which the game's code makes a line of the player's; "Ground" as a seat's name, the game's own word; P beside the brackets, which opens the game's party screen as well, known since round 89.
- The watch list counts the slow opening a seventh time. The backlog has the session's numbers, and that a page of a board game's rules took three lines of the log.

### Step 2: pulses

- Everyone near the player repeats their kind's sound by themselves, from where they stand: the nearer, the faster, the higher and the louder. The kinds and their sounds are the sweep's.
- Three parts under `Audio`, each with its tests: which things sound, when each one sounds, and the system that reads the scene for both, places every sound and asks the director. `docs/SOUND-ENGINE.md` names them and says where the step stands.
- A look at the scene every quarter of a second chooses who sounds: the nearest six within 60 meters, each kind that is on keeping one place. Nothing is played from a look. The things whose sound is due in a frame are read together, and each sound is placed from where its thing and the listener are as it plays. Between two sounds the system keeps identities, kinds, paces and times, never a place.
- The director got a rank below guidance, a hold that can leave one lower rank on, and a budget of eight voices. A sweep with the beacon left on takes the stage now, which it did not before, and leaves guidance on.
- The sweep's two rules of choice moved into a class of their own, and pulses choose by them too. A person's identity is written and read in one place, where seven places wrote it by hand.
- The navigator has two reads that say nothing: every place of the wanted categories, and the places of given identities. Every source says which categories it can have.
- Five rows on the options screen, five names in the settings file, and the one system made in the root. A scene feeds it each frame, after the sweep and the beacon. It rests in a conversation, on a screen, while a sweep plays and while the player is down.
- For each stretch in which pulses ran, a minute at the most, the log gets how long it was, what sounded, kind by kind, how many things at once at the most, how many beats passed for want of a voice, and what the two reads of the scene cost.
- Five listening scenes, one question each, played by the real system beside the real sweep and beacon: E10 to E14. The files lie in `dist\sound-auditions\listen next`, with `questions.txt`, in the working folder only.
- The manual has a section on pulses and their rows. The field tests have A13, S27 to S30 and F13, and the watch list has the cost lines and the beats that passed. The field-report skill knows the new lines of the log.
- The break runner ended a run of eighteen at its fourth break, on a sign its console could not write. The source file had been put back before. It writes such a sign as its number now, with a test.

### After step 2's push: an independent read of the code

- A second assistant read the code of pulses. It was given the commits, and not the first one's view of them. It found no fault in what pulses do, and it named six weak spots. Four were mended, each small, with its test first where a test can reach it.
- The rule of 40 milliseconds holds across a rest. The beat forgot when each kind last sounded along with its things, so after a rest of one frame a kind could sound again at once. No rest that short is known in the game; the rule is about what the ear gets and should not depend on that. A last sound that lies ahead of the clock holds nothing back. A test that had pinned the old behavior was replaced.
- The log's lines say how long their stretch was. They said "in the last minute or less", and the minute ran on through a rest and a pause, so the sounds of a second could not be worked out. A stretch ends at a rest, after a stand-still, after a minute and with the scene. Its lines begin with its seconds: "Pulses in 42.0 seconds:".
- Two faults of a short stretch showed while that was built, and were mended with it. A stretch begins with its first frame, not with its first look at the scene. The things at once are counted in every frame: a stretch that ended before its first look said "at the most 0 things at once" beside a sound.
- A player whose read keeps failing is written to the log once. The navigator wrote an error at every call, and pulses call four times a second. The weakness is older than pulses.
- An error of the sound library is written once for what was being done.
- Two weak spots were noted and not built: one clock for sound that never goes back, and whether the game gives a person's number to someone new within a scene. A third note came from the second mend: the beacon's cost line still says "in the last minute or less". The backlog has all three.

## How it was verified

All of it on the development machine, except the owner's check at the board.

- The board game: confirmed by the owner, and shown by the log of that session.
- Tests first, each seen failing. 4775 pass: 4555 after step 1, 211 more with pulses, and 9 more with the mends.
- Broken on purpose in a scratch clone. Step 1: 8 breaks of the library's files, all caught.
- Step 2: 145 breaks of the code in twelve areas. 133 were caught, 11 were not, and one did not build.
- What five of the 11 showed, each mended. The budget of voices was held only by its own constant, and a test says eight now. The beat counted a thing that had left; nobody reads that count between two looks, so the line came out. A pace of nothing, of no number or without end had no test, and has two. The shared choice could keep more places for the kinds than it has, and a test asks the class itself. A category's kind was told by its first letter, and four cases say otherwise now.
- The other six were in the system, and each has a test that fails on it now: the kind read for a sound, a sound chosen later, a kind that comes on later, the two counts that start over each minute, and a player who cannot be read. Two of them needed the making of a sound held back, since the player of cues makes a missing sound itself when asked to play one.
- The break that did not build was written again so that it builds. Then 18 breaks ran, the mended ones among them: all caught.
- The listening scenes: 14 breaks, 13 caught by the scenes' tests. The last, pulses that do not rest during a sweep, the scene cannot tell from pulses that are refused a voice. The system's own tests fail on it, and the scene's test is named for what it holds.
- Counted in the crowd scene: 54 sounds in eight seconds with two people 5 to 8 meters away, 107 with four and 159 with six. That is about 7, 13 and 20 a second. No sample of the five scenes' own sounds is above 0.45 of full scale in any rendering. With the spoken labels, the loudest of the five files to listen to reaches 0.478.
- The listening files were written by `tools/render-auditions.ps1`, which first ran the 92 audition tests. The five are the binaural rendering. Measured in the files: 31.6, 45.3, 31.5, 15.1 and 17.6 seconds, and each has sound where its first spoken label stands.
- Deployed from cb6434d, after the owner's two logs were copied aside. They were the same as the copies of step 1, so there was no new session to read. The check start reached the main menu and played the sound check; the game closed by itself when asked; the log had 44 lines, no warning or error, and nothing private. The sound output opened in 764 ms, 74 ms of it on the library's files, which were left as they are.
- The mends: 10 breaks in the scratch clone, all caught. Two of the beat, seven of the log's lines, one of the navigator. No offline test reaches the sound device, so its mend has the build and the check start.
- One older test changed with the lines' mend. In the test of the minute's line the enemy left at the very frame of the line. It leaves a second earlier now: a thing that the look before a line had counts in the next stretch until a look finds it gone, and that has tests of its own.
- Deployed again from 4e51527, with the mends, after the owner's two logs were copied aside a third time: still the same as the first copies. The check start reached the main menu and played the sound check; the game closed by itself when asked; the log had 44 lines, no warning or error, and nothing private. The sound output opened in 914 ms, 45 ms of it on the library's files, which were left as they are.
- The five listening files were rendered again with the mended code. Each is byte for byte the same as its copy that awaits the owner's ear.
- Each commit was built and tested by itself before its push.
- The comparison of the commits named eight runs of lines written twice. Three were folded into helpers of the tests: the wait for the next look, the beat's sound and forgetting, and the run up to a minute's line. The comparison names them still, since it reads what each commit added. The other five stay: the navigator's guard clauses and its fallback for a source without bare places, which are that class's idiom; the two reads of the scene's part, which differ in the one call they make; two tests' set-up; and the theories over the renderings.
- The privacy scan found nothing open before each push, and the hook scanned each push.
- Two sentences were corrected after step 2's push, each found while this record was written. The manual gave the rule of 40 milliseconds as what it comes to at sixty frames a second. The sound plan gave the loudest sample without saying that the spoken labels are no part of that measure.

Not verified: nothing of pulses has been heard by the owner or run in a scene. No offline test reaches the scene's part, and a check start ends at the main menu.

## Left open

- The numbers of pulses are the ear's: how many sound at once, how fast beside the player, how far they reach. E10 to E14 and a first session decide them.
- Whether the slow opening is cured is for the next sessions' lines to show. The watch list says what to read in them.
- A beat is kept from when it was due. So after its sound was held back, a thing can have two voices for a moment. Whether that is ever heard is for the field.
- Plain stereo's loudness by direction stays on the backlog, from round 143.
- From the read of the code, on the backlog: a clock for sound that never goes back; whether a person's number comes back within a scene; the beacon's cost line and its minute.
- Puluc's waiting pawns: B10, then the owner's word.

## What awaits the owner

1. Without the game: the five sound files in `dist\sound-auditions\listen next`, with `questions.txt` beside them (E10 to E14). Wear headphones.
2. On the options screen: "Pulses" and the four rows below it (A13).
3. In a town or a tavern with pulses on: a walk among people (S27), what rests them (S28), the path beacon among them (S29), the kinds' switches (S30). In a fight: F13.
4. Afterwards the log has what sounded and what the reads cost, for each stretch in which pulses ran. `docs/FIELD-TESTS-SPECIAL.md` says what to look for.
5. At a tavern's board, as before: Period (B2), and Puluc after a roll (B10).

## The commits

`git log --grep="^Round 144:"` lists them, newest first, all on `main`. 33 in all, this record the last. Five of step 1: this record's opening, the merge, the library's files, what the log showed, and the status. Sixteen of step 2: twelve of the code and the listening scenes, and four of the documents. Four after that push: the tests' helper, two corrected sentences, and the owner's word on Q73. Six from the read of the code: the four mends, the backlog's notes, and the tests' shared set-up. Then the status, and this.
