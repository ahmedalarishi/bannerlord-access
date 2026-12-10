# Round 131: the tour, with two tasks beside it

Started 2026-12-10. Finished 2026-12-10. State: done.

## The owner's notes

Given in the assistant's words, as always.

1. They gave the word to begin the tour, and asked first whether any task independent of it could go to a subagent meanwhile.
2. Two were offered, and they chose both: the tests of the remaining screens held to the game, and the kinds of an option in German.
3. Asked before the tour was built, they chose: a tour speaks nothing, and its lines go into its log only; the first tour walks each screen's rows as they stand when it opens, and tabs come later.
4. While the tour waited for its first run, they asked for the mod's words in the game's other languages, with up to four subagents.
5. Asked right before the tour's first run, they gave the word to run it. Asked about a name in the manual's example, they said it is just a character's name.
6. When the tour stopped on the game's question about Harmony's version, they chose to wait for a save that names the new version.

## What the owner decided

1. Both side tasks, each done by a subagent in a scratch copy of its own, then reviewed and taken onto `main`.
2. The tour's form, as in note 3.
3. The two families in every language of the game's, each language in a commit of its own on `main`.
4. The tour's first run, at that time, on the latest save.
5. "Polmarc", in the manual's example and in old records, is no private value.
6. The tour answers no question, the game's question about a module's version included: it waits for a save that names the versions the game loads.

## What was done

- The screen tests: nine screens' tests hold their fakes to the game's types, 70e7546 to bd2ef3e; the contract test's floor counts them, 4190a01; the tournament's teams hold the game's eight places, ca4d2a5.
- The words of an option: one home, 4aca742; in German, b3c18ad; their documents, 0b67f1e.
- The tour, tests first: the count of sentences mended first, 3ae88c4; the course, the screens it visits and their contract, 888475d; a look at the top screen that says nothing, afd8edd; a speech provider that speaks nothing, 2210787; the belt, e86a8be; the wiring, ac44aca; the check start's switch and the braces around it, 6b870fa; its documents, d97924a; what the side tasks left open, read from the game, 3741199; the tests the breaks found wanting, 0535d48; one helper that runs a tour to a point, 3b4793d.
- The other languages: the guard of every word holds every language the module declares, ae504a2; eleven languages by four subagents, one commit each, 22e64f9 to d62358a; their documents, c68559c.
- The sound library's log, read where two of its threads wrote at once, ff124cc. The waits for a cue's making, 120 seconds, c936f53.
- The tour's first run in its documents, 83c812c; the ruling on the name, caa2932; the status, db1cedd.
- The record: 8bd5337, and its progress in a659b0b, 8ceed30, e7300b3 and d658073.

## How it was verified

- Tests first, each seen failing. The whole suite: 3796 after the side tasks, 3886 at the end.
- Each new rule was broken on purpose in a scratch clone. The tour: 62 breaks, 55 caught at once; of the other seven, one did not compile and six showed tests to mend, and after the mending all seven were caught. The log reader: 18 breaks, all caught, among them the three that the test from a folder of many scripts names. The guard of every word: seen failing on a planted language with one word left out.
- Each commit was built and tested by itself; twice a test failed once and passed when run again, below. The comparison of the commits found one loop written out in eight places in the tour's tests: one helper now stands for it. The privacy scan before each push: nothing open.
- The translation check, against the game's engine: 12 languages, 17 of 17 texts each, 0 findings.
- Verified on the development machine: a deploy of the build from d658073, all 12 language folders equal to the repository's, and a check start of it. It reached the main menu, and the game closed by itself; its log of 33 lines has no warning, no error and nothing private. Earlier the same with the build from 3741199, with the braces around it, and no save or setting changed.
- In the game: nothing built in this round yet.

## The two tests that failed once

- Both failed while four subagents shared the machine, and neither was its commit's fault.
- The test from a folder of many scripts read from the sound library's own log that it had loaded the mod's ear data, and the line was missing. The cause lies in the library: it writes its log from two of its threads and does not hold the file while one writes. When both write at once, a line loses its start, a piece of a line stands alone, two lines run into one, or a line is lost. Reproduced on the development machine under load: 9 of 150 logs damaged at a device's first opening.
- The mend, tests first: the reader counts the lines the library cannot have written as they stand, and reads two lines run into one as two, so a sound device named in the second is still taken out. A damaged opening is noted, and one that does not say its rendering is noted as not confirmed, with no spoken warning. The test holds the head model to the library's own answer only. `libs/openal/README.md` has it, and `docs/FIELD-TESTS.md` watches for the note in every log.
- A wait of 30 seconds for a cue's making ran out once. The two such waits now have the bound of a wait for a process, 120 seconds.

## The tour's first run

- On the owner's word at that time. Every save and the game's settings were copied aside first, and each copy was held against its original.
- The game showed the main menu, then asked "Module Mismatch" on the way to the latest save. The saves name Harmony v2.4.2.227; the game loaded v2.4.3.249, which the Workshop had brought after the last save.
- The tour answered nothing and stopped. The game closed by itself when asked. No save changed, and no settings file in its content. Its log: 37 lines, the stop its one error, nothing private.
- The check start's report printed the stop line twice; that is on the backlog. `docs/UNATTENDED-TOUR.md` has the run.

## Found on the way

- The game's "Toggle" names a set of battle orders, not a key's hint as the translation guide had it. Read from the game's files, v1.5.7.
- The mod takes a period off the end of a text in 16 places, and never the "。" that ends the game's Japanese and Chinese sentences. NVDA's Japanese symbols, at NVDA's default level, would speak the period after a group's name and a colon. Both are on the backlog.
- What the four subagents left in doubt for a native speaker, and where each language leaves the order of sources: `docs/TRANSLATION.md`, under the other languages.

## Left open

- The tour's first full run: once a save names the Harmony the game loads, on the owner's word at that time.
- A native speaker for each language.
- The translation's next family, the words of a tab.
- In the game: everything built in this round. X22 and X23 wait, beside the items of earlier rounds.
