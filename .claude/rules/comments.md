---
paths:
  - "src/**"
  - "tests/**"
  - "tools/**"
---

# Rules for comments

- A comment says what the code is and why it is so now. It tells no history: not what was there before, not when it changed, not how a thing was found. History has its home in the round's record.
- A pointer to a round stays allowed, as "(round 145)", and so does one to a ruling or a measurement, as "the owner's word in round 145". A fact about the game keeps its version.
- Say what holds, and point: "the title is said once (round 90)", and not "since round 90 the title is said once" or "it used to be said twice". Where the old way explains the new one, give the reason itself: "said once, because the row has it too".

## The list of those that still tell it

- `tests/BannerlordAccess.Tests/Repository/HistoryInCommentsTests.cs` lists the files under `src` with comments that tell history, a number for each. A number only goes down, and a file that is not listed may have none. The tests and the tools have no such list: there the rule is held by reading alone.
- Nobody sweeps them. When a listed file is opened for another reason, its comments are mended then, in a commit of their own, and its number goes down with them.
- The test knows words and not their meaning. Where the words it found say what is so now, as in "the key there is the game's as before", say it in other words, or put a piece of the comment on that test's list of excuses. A story in words the test does not know is against the rule all the same.

Check word of this file: quill.
