---
paths:
  - "docs/history/**"
---

# Rules for the history folder

## How to read it

What stands in a round's record was true on its date. Later rounds changed things: one round made Enter the map's click, and the next moved it to another key. Where a record and the code disagree, the code is right. Where a record and a living document under `docs` disagree, the living document is right.

To find something, search the folder for a word. The frozen record's index, `docs/history/0001-0112/README.md`, lists every section with its line range.

## The frozen record

`docs/history/0001-0112` is the project's record up to round 112, moved out of the old `CLAUDE.md` word for word. It is never edited: checksums guard every file. A correction belongs in a living document.

## A round's record

- One file for each round, in a folder for each hundred rounds, named by number and title in small letters with hyphens. Its first line is "# Round N: title".
- The folder's `README.md` lists the rounds, newest first, each line as the record names itself. A test compares the two.
- Material that was made for one round only, such as a script that did a conversion and its proof, goes into a folder named after the record, ending in "-material".

## What a record holds

- The owner's notes, in the assistant's own words: one or two lines an item, never pasted.
- What was decided, and why.
- What was done, in short, with its commits.
- What was verified and how; what was not, and what is left open.
- Measurements, in short. Among them its last whole run of the tests, as a line of this form: "The last whole run of the tests: 8,513 passed in 61 seconds." The seconds are the duration that the run itself reports, with nothing else running. A test asks this line of every finished record from round 169 on.
- Pointers to the documents where lasting facts now stand.

It holds no list of files, no list of keys and no standing rule: those have documents of their own. A record past 25,000 characters is carrying something that belongs elsewhere.

This list has its one home here. A record is also a document like the others: no tables, no long dashes, no line over 600 characters. `.claude/rules/docs.md` says how to write one.

## When

The record is opened first in a round and finished last, as the round's own last commit. Until it is finished, its "Progress" section says where the work stands, so a session that is cut off can go on from the repository. A finished record has no such section.

Check word of this file: amber.
