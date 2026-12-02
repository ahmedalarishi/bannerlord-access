# The project's history

What was asked, what was done, what was verified and how, round by round. A round is one set of the owner's notes and the work that answered it.

History is read on request: when the reason behind something is needed. It is never loaded by itself. A record is true on its date. Later rounds changed keys, wording and behavior, so where a record and the code disagree, the code and the living documents win.

## Where the rounds are

- [The record up to round 112](0001-0112/README.md): the old `CLAUDE.md`, kept whole and frozen. Rounds 88 to 112 are one file each; the earlier, smaller sections are bundled.
- [Rounds 113 to 199](0113-0199/README.md): one file for each round.

From round 200 on there is one folder for each hundred rounds, each with its own index.

## How to find something

Search `docs/history` for a word. Because a round is one file, the files a search names are the rounds that mention it.

## What a round's record holds

A record is a file named `round-` with the round's number in four digits and a short title, and its first line is `# Round N: ` followed by its title. It holds:

- the owner's notes, in the assistant's own words, never pasted;
- what was done, and the decisions with their reasons;
- what was verified, and how;
- measurements;
- what is left open;
- pointers to where lasting facts now live.

It does not hold inventories, key lists or standing rules. A fact that lasts is written where it is used: a comment at the code, the list of the game's keys, the sound plan, the decisions. The record points there. A record that grows past 25,000 characters is carrying something that belongs elsewhere.

A record is opened when its round starts and finished as that round's last commit. After that it is not edited. One-time material of a round, such as a script that proved something, lies in a folder beside the record, named after it and ending in `-material`.
