# Round 128: the manual names the sound library's own log

Started and finished 2026-12-09. State: finished.

## The owner's word

Given in the assistant's words, as always. Both are answers to the two questions that closed round 127, given after its record was finished.

1. The sound library's own log, question Q61: the manual gets a sentence that names it as a file that is not meant to be sent. The file itself stays as it is.
2. The setup program's log, question Q62: it keeps the rule of the mod's log.

## What the reading found

Read in the mod's code and in the manual before anything was written.

- The library's log lies in the folder that the mod's own log falls back to when the folder among the player's files cannot be used: `Logs` in the mod's folder inside the game's folder. The manual already sends a player there for that case, so a player can meet the two files side by side.
- The file's name stands once in the code, as a constant. Nothing held the manual's words to it. The same was true of the three short names that round 127 gave the user's folders: the manual names them, and no test compared the two.
- In the library's log of round 127's last check start, one line held a path into the user's profile: the line on the settings file in the roaming app data folder. The lines that list the sound devices stood there too.
- The manual's own guards measure the stretch between two headings and count the long lines. The Troubleshooting section had room for a sentence.

## What was decided, and by whom

The owner's two rulings stand above. Nothing had to be asked before the building. What the assistant settled within them, each told in the reply:

- The wording, and that it is two short sentences where the choice spoke of one: a listener takes two short ones more easily. They say what the choice said: a second file, the sound library's own, names the sound devices and the account, and is not meant to be sent.
- Its place: under Troubleshooting, behind the paragraph on what the mod's log holds.
- A test over the manual, which no one asked for. It changes nothing a player meets. It also holds the five names that round 127 wrote into the same section, since the reading found them as unheld as the new one.

## What was built

- The manual's Troubleshooting names the sound library's own log, and where it lies, as a file that is not meant to be sent, and says what it holds.
- A test holds what Troubleshooting says of the logs to the names the code gives them: the two files of the mod's log, the three short names for the user's folders, and the library's log. A name that changes in the code fails there, and so does a sentence that is dropped from the manual.
- For that test the documents' rules learned two things. A document is cut at its headings in one place: the measuring of stretches uses that cut, and so does the new question, what stands under this heading. And a rule says which of a list of names a document does not write under a heading; a name counts where it stands in backticks by itself.
- The decisions hold the two rulings. The two questions left the list. The backlog's item on what the library itself offers no longer waits for a question. The rule file for documents says that the manual's names follow the code's.

## What was verified, and how

- Each test was seen failing first. With the question still empty, two of its three tests failed; the third asserts only that nothing is found, and a break held it later. A fourth test of the question came with the rule and passed at once, since the question already took a heading whole; a break held that one too. With the rule still empty, its three samples with a planted fault failed. On the real manual the case of the library's log failed before the sentence was written, and the five others passed.
- The suite: 3579 tests pass. 3566 did before the round; the thirteen new ones are the four of the question, the three of the rule, and the six cases over the real manual.
- Each new rule was then broken on purpose in a scratch clone: 19 breaks, 19 caught. Ten broke the documents' rules: the cut at headings, the question what stands under one, and the rule over names. Six changed a name in the manual and three changed one in the code, and the test over the real manual caught each.
- The three checks before the push: each commit built and tested by itself, the commits compared, and the privacy scan. The comparison found no run of lines written twice.
- No deploy and no check start: the mod's code did not change. The build in the game's folder is the one that round 127 checked.

## What was not verified

- Nothing in this round needs the game.
- From round 127, as before: a player's session with the build, the two new warnings in the game, a short name other than the roaming folder's in the game, and the setup program's log in a start through Steam's Play button.

## Found on the way

- An edit script that went through the shell lost half of its backslashes, as lesson 10 warns. The edit looks for its text before it writes, found none, and changed nothing. The script was then written as a file.
- The mod's start names the sound library's folder by the word itself, and the mod's log names its second place by a constant that holds the same word. They are one folder today, and the manual's new sentence and the check start rely on that. It was left: this round changed no code of the mod. The backlog has it.

## Left open

- The log of the owner's last session still lies in the old place. By the owner's word it is deleted once their next session's log has been read under Documents.
- The two documents that stand close to their limits, as round 127's record says: the field tests' first file and the build guide.

## What awaits the owner

- Nothing new in the game. The manual's new sentences stand in `PLAYING.md`, under Troubleshooting, behind the paragraph on what a log holds.
- As before: a session with the build, then field test A10.

## Where the lasting facts stand

- The two rulings: `docs/DECISIONS.md`.
- What a player is told: `PLAYING.md`, under Troubleshooting.
- That the manual names a file or a folder as the code does, and the test that holds it: `.claude/rules/docs.md`.
- What the sound library itself offers for a log without a file, and the one word that names its folder twice: `docs/BACKLOG.md`.

## The commits

`git log --grep="^Round 128:"` lists them, newest first. In short, oldest first:

- The record opened.
- What stands under one heading of a document can be asked for.
- The manual names the sound library's own log.
- The guard over Troubleshooting becomes a rule with planted faults.
- The owner's two rulings go into the decisions.
- The rule file for documents says that the manual's names follow the code's.
- One word names the sound library's folder twice in the code.
- The status, and this record finished.
