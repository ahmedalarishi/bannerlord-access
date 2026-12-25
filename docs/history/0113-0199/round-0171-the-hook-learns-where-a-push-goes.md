# Round 171: the hook learns where a push goes, and every class of the scan refuses a push

Started 2026-12-26. State: open.

## The owner's notes

1. By the owner's word in round 170, this round builds what needs no decision about GitHub: the hook before a push goes by where the push goes, and the two scripts that ask the same blind question are mended with it.
2. The scan's class "worth a look" refuses a push too, in the hook and in the script for the three checks. What is harmless is entered as accepted, with its reason, as in the other classes.
3. Nothing is downloaded: the newer .NET waits.

## What is known before the research

- The hook scans the commits that no remote has. At a first push into a second remote that is no commit at all, since the first remote has them. `docs/PLAN-ROUND-170.md` has it under "Two traps".
- `tools/dev/checks-before-push.py` and `tools/compare-commits.ps1` ask the same question.
- `docs/CODE-REVIEW-ROUND-169.md`, section 7, has the refusal as its first point: the script for the three checks says "nothing open" where the scan's last line names a thing worth a look.

## Progress

- Done: this record is open.
- Now: the research: what git hands to the hook, how the scan is started, and what the tests hold today.
- Next: what has to be asked, then the tests first.
