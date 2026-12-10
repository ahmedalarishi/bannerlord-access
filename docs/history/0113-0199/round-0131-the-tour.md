# Round 131: the tour, with two tasks beside it

Started 2026-12-10. State: open.

## The owner's notes

Given in the assistant's words, as always.

1. They gave the word to begin the tour, and asked first whether any task independent of it could go to a subagent meanwhile.
2. Two were offered, and they chose both: the tests of the remaining screens held to the game, and the kinds of an option in German.
3. Asked before the tour was built, they chose: a tour speaks nothing, and its lines go into its log only; the first tour walks each screen's rows as they stand when it opens, and tabs come later.
4. While the tour waited for its first run, they asked for the mod's words in the game's other languages, with up to four subagents.

## Progress

- The record opens.
- Two subagents worked in scratch copies of the repository, each on a branch of its own. Neither deployed, started the game or pushed.
- Both branches were reviewed and taken onto `main`: 11 commits of screen tests, then 3 of German. One test file was changed by both, and both changes were kept. The whole suite passes, 3796 tests, verified on the development machine.
- Nothing of the game's files was read in this part of the round, and nothing was deployed or started.
- The tour is built, tests first: the count of sentences mended first, then the course with its contract, the look at the top screen, the silent speech provider, the belt, the wiring, and the check start's switch with its braces. Then its documents, and what the screen tests and the German had left open, read from the game once its folder could be reached.
- Each new rule was broken once in a scratch clone: 62 breaks. 55 were caught at once. Of the seven others, one did not compile, and six showed tests to mend. After the mending, all seven were caught.
- Verified on the development machine: the translation check, 0 findings. A deploy of the build from 3741199, then a plain check start with the braces around it: the main menu, a clean log, and no save or setting changed. The commits after 3741199 change tests and documents only.
- The per-commit check passed for the eleven commits of the tour. The comparison of the commits found one loop written out in eight places in the course's tests; one helper now runs a tour to a point, and fails a test where it never gets there.
- The other languages: the test that held German to every word of a family now holds every language the module declares. Seen failing on a planted language with one word left out.
- Four subagents translate the two families, each in a clone of its own with no remote: French, Italian, Spanish and Portuguese; Polish, Russian and Turkish; Chinese in both scripts; Japanese and Korean. Each takes the game's own word first, then the word of NVDA's catalog for that language, then a plain word.
- The per-commit check twice found a test that failed once and passed when run again, both while four helpers shared the machine. Neither was the commit's fault.
- The first: the test from a folder of many scripts read from the sound library's own log that it had loaded the mod's ear data, and the line was missing. The cause lies in the library: it writes its log from two of its threads and does not hold the file while one writes. When both write at once, a line loses its start, a piece of a line stands alone, two lines run into one, or a line is lost. Reproduced on the development machine under load: 9 of 150 logs damaged at a device's first opening.
- The mend, tests first: the reader counts the lines the library cannot have written as they stand, and reads two lines run into one as two, so a sound device named in the second is still taken out. A damaged opening is noted, and one that does not say its rendering is noted as not confirmed, with no spoken warning. The test holds the head model to the library's own answer only. 18 breaks, all caught, among them the three that test names.
- The second: a wait of 30 seconds for a cue's making ran out once. The two such waits now have the bound of a wait for a process, 120 seconds.
- The four branches came back: 11 languages, one commit each, every file in its language's own folder. Taken onto `main`. Verified on the development machine: the whole suite passes, 3886 tests; the translation check gives 12 languages 17 of 17 texts each, and 0 findings.
- Found on the way, each now in the translation guide: the game's "Toggle" names a set of battle orders, which the guide had as a key's hint; the mod takes a period off the end of a text in 16 places, and never the "。" that ends the game's Japanese and Chinese sentences; NVDA's Japanese symbols would speak the period after a group's name and a colon. The last two are on the backlog.
- Next: the documents, the checks and the push; then a deploy, and the owner's word for the first tour.
