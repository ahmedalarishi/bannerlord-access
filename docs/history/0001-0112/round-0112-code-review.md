## Round 112: a code review, research and planning only (2026-12-01, 2,338 tests; nothing in the mod changed; the plan awaits the user's word)

The user's ask: a critical review like the one that led to the refactor rounds 71 to 76. Where the project stands, which refactors and practices would improve efficiency, organization and structure, what is not well designed, whether the documents need a trim or a split for the sake of context, and advice on practices that the user or the assistant is not applying. Research and planning only.

**The review is its own document: `docs/CODE-REVIEW-2026-12.md`**, with every number and how it was measured. It is kept out of this file on purpose: this file's size is its first finding.

**The findings in one line each**:

1. This file is 741 KB and 3,309 lines, loaded whole into every session (about 180,000 tokens), and grows about 20 KB a round. The live status has single lines of up to 16,208 characters.
2. `AccessMissionBehavior` is 2,227 lines with 55 fields and 75 methods, and polls its keys 54 times around the tested input seam.
3. 28 list screens are hand-built against 16 declared by names; the hand-built ones hold 661 reflection calls with a member name as text, and the contract test covers two of those builders.
4. Building is far ahead of field testing: 112 commits in nine days, 17 groups of features awaiting a first field test.
5. 258 one-off scripts live in a session's temporary folder, among them the ones this record says to rewrite when they are gone. The root is mixed line ends in the working tree and no `.gitattributes`.
6. Three test classes take 64 percent of the test time; one single test takes a fifth.
7. Two rules of the first day were never applied and never retired: spoken text through one central lookup (about 742 sentences are written in place), and a reflection cache.

**The plan in one line each** (details and order in the document):

- A. The documents: this file becomes instructions and live status only; the history moves word for word into `docs/history/`; one file inventory; rules for the live status; the manual reordered, with the tester's checklist in a file of its own.
- B. Tooling: line ends and editor settings, the scripts that earned their place into `tools/`, quick and slow tests apart, a test that every reflection name exists in the game's assemblies, continuous integration, three small repairs.
- C. The mission behavior: a tested key table for scenes, then the class split by job.
- D. Wiring: a composition root, one clock, one way in for the patches, five misplaced types moved.
- E. The sound systems: one shared readiness piece and one shared test harness.
- F. The hand-built screens: builders split a section at a time, each naming the view models it reads.

A and B change no behavior and need no game. C to F are refactor branches and should wait until round 111 has been tested in the game, so that a fault can be placed.

**Decisions put to the user**: the mod's wording (retire the lookup rule or build it); a ceiling on untested features; whether a set of notes may be split into several rounds; whether silence for two rounds closes a "raised" item; where the repository lives.

**Tool lessons**:

- A count from a pattern is not a count from a compiler: say so beside the number.
- "Set at one place" is not "used by one screen": a helper shared by eight screens is one place. Measure what the sentence claims.

