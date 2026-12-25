# Round 170: checks on GitHub, and the move to a new repository, as research and a plan

Started 2026-12-25. State: open. A research round: nothing is built.

## The owner's notes

1. Once the sweep's work has stopped: how GitHub's own machines could run the project's checks, in the most efficient and the most private and secure way with the present setup, and whether that would be faster or a shortcut.
2. The move to a new repository is thought of as coming before that. Nothing of it is decided: the owner wants to understand a good plan first.
3. At round 169's end: when the work gets there, research comes first.

## What this round is, and is not

- Research, and a plan that is put to the owner. The plan is read by the critical reviewer on Fable 5.2 at its highest effort before the owner sees it.
- Nothing is built: no workflow file, no repository made or switched, no trial run on GitHub, no setting changed there. Each of these needs the owner's word.
- What stands already: continuous integration was ruled "not now" in round 113, with its conditions in `docs/BUILDING-RELEASE.md`, item 11 of the list before a first public release. Item 5 of that list says how the history becomes public: by a push into a newly created repository, while the present one stays private.

## Progress

- Done: this record is open. The research is in, read only, in two parts by two helpers: GitHub's own documents, and a reading of the build and the tests for what depends on the machine they run on. The session held the main claims of both against GitHub's pages and against the code.
- Done: the plan was drafted, and the critical reviewer read it against both reports, the repository and GitHub's pages. It found sixteen things. The session checked the main ones against git, the code and the pages, and rewrote the plan: `docs/PLAN-ROUND-170.md`.
- The weightiest findings: a public push at every round's end would be a buffer of a few hours, since a round ends more than twice a day; a second net needs no move; a trial in a private repository cannot measure the public machine; the hook's mend has to go by the remote's own answer, and two scripts share its blind spot; the .NET version in use has run out of support; and the move shows more than the draft said.
- Now: the plan goes to the owner, with what has to be asked.
- Next: the owner's answers go into the decisions, and the record is finished.
