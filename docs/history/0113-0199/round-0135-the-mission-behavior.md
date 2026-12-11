# Round 135: the mission behavior

Started and finished 2026-12-11. State: finished, on the branch `refactor/mission-behavior`, which is pushed as a backup. It is a refactor, so the branch is merged into `main` only after the owner's check in the game.

## The owner's notes

Given in the assistant's words, as always.

1. They asked what the next steps of the plans are.
2. Of four choices put in the question dialog, they chose step 6 of the plan of December, the mission behavior, as proposed.
3. Asked with the question dialog how to mend one commit that failed by itself before the push, they chose to rebuild it, as proposed.

## What was decided, and why

- A refactor runs on its own branch. `main` stays at f4f6ed8 until the owner's check in the game.
- Step 6's condition was met: the order panel had its battles in the owner's session of round 134.
- No question went to the owner before the building: a refactor changes no key, no word and no default.
- The keys came first, so that no part of the cut had to carry a read of the keyboard. The words came last, once each of them had one part to leave from.
- In the cut, the navigation went before the beacon, the sweep and what the player can interact with, because both read its navigator.
- The words moved as they were. Where a builder already held their neighbors, they joined it. The words for the player's own body and the key hint got builders of their own.
- The owner's check follows the plan: every key of a scene once, about a quarter hour in a town with a horse, and one fight. As for the refactors before it, the check stands in the status and in this record, not in the field tests: it decides a merge, and no feature is new.

## What was done

### The keys

- A key table reads the keys of a scene through the input seam, in the order the class read them. The scene carries out each through an interface. The arrows' turn and hold moved with them.
- The fight's keys, which the combat patch hands to the game, have a table of their own.
- A guard holds every read of the game's keyboard to the seam's adapter. Before, the class read past the seam 54 times and the combat patch 10 times. Two other files keep their reads, each with its reason: the log of a slow key press names the game's own keys, and the order panel's key is read as the game binds it, since a player can move it to any key.

### The cut

- Seven parts stand beside the behavior now, each moved whole in a commit of its own: the attack timing log, the camera, the order bar, the navigation, the beacon and the sweep, what the player can interact with, and the player's own body. One more commit wrote the behavior's own summary and took out seven using lines that nothing needed.
- Three scripts in the round's material did the moving and the checking. One moves members whole, one compares every member with the commit before, and one finds a block lifted out of a method among the old lines. Each was seen catching a planted change before it was trusted.
- The behavior went from 2,216 lines to 401. The seven parts hold 2,137.

### The words

- Five commits, one for each family: the player's own body, what the player can interact with, the camera, the key hint a scene begins with, and the order bar's answer where a scene has no orders.
- 47 new tests hold them, each seen failing against a stub first.
- The guard over sentences in the game-facing code went from 36 to 16. Two of the 16 are in the scene's code and are not spoken: a comment after a line of code, and the label of a summary for the log. The other 14 lie outside the scene.
- A script then listed every text left in the scene's code, beyond what the guard counts. Each is a log line, a name the game is asked by, or a line of the attack timing log. The scene speaks no words of its own.

### The documents

- `CLAUDE.md`, the rule file for keys, the code map, the keys document and the combat timing study point to the key tables and the parts.
- The backlog's standing test of the manual's key reference waited for the scene's key table. It says that the table is there.

### The rebuild

- One commit, the record's design, named the scene's key table and its interface a commit before they existed. By itself it failed the documents' guard; the 23 other commits of that time passed.
- On the owner's word the branch's commits were rebuilt from that one, with a script now in the round's material. That commit names the folder in place of the two files, and every later commit kept its own tree exactly.
- The proof. The script was tried on a scratch clone first. For the 22 commits it found there, it made the very same new commits as later here, hash for hash. Of the 23 rebuilt commits, 22 have the same tree as before, and the other differs by that one line. All 25 commits on the branch at that time kept their messages, authors and dates byte for byte, and the branch's last tree stayed the same.
- A local branch keeps the commits as they were until the owner's check. It was never pushed.

### What the comparison of the commits found

- Two blocks were written twice in the interaction part, both moved there whole from the behavior: the explanation the focus prefix leaves for an F press, said once, and why the game will not talk to a person. Each is one small method now. The round's comparison script held the part to the commit before: 37 members the same, the two F paths changed by those lines only, two new methods, none gone.
- The theory added for a held key repeated the rows of the two key theories before it. Those two now hold each key down for two more frames, and the third went.
- Five of the key table's tests kept the keys held with the same loop of four lines. It is one small method now. Three tests of the body's words gave the same three names that name nothing; they share one list now. Before and after these two folds, the two test classes list the same 127 cases.
- The other ten are code that moved, the like beginnings of the parts' constructors and of two of the round's scripts, and a test that holds the key hint's words as they are.

## How it was verified

All of it verified on the development machine.

- The tests came first: 4347 pass, 179 more than at the round's start.
- Every build had no warning and no error.
- Each new rule was broken on purpose once, in a scratch clone: 66 rules in all. A first run broke 15, of the fight's keys, the keyboard guard, F and the logic of the words: all caught.
- A second run broke 48, of the scene's key table and the rest of the fight's keys, and 4 of the table's were not caught. The code behind each is needed, so the tests got the cases they lacked: each key of the table held across frames, F held for the focus patch, and the fine rates with Shift. Then those 4 were caught, and 3 more of the same kind.
- The tests changed after those runs: the theory for a held key went into the two before it, and two repeats became one. So all 66 breaks were run again, against the branch with its last tests: all caught. The 3 breaks that the theory for a held key alone had caught, each in one row, are caught by the two theories now.
- Every moved member was compared with the commit before. No member was lost in any cut, and each difference is named in its commit.
- The build made from 111c37a passed a check start: the main menu was reached, the game closed by itself when asked, and the log had 33 lines, with no warning or error and nothing private. Its second line names the commit. The owner's two logs were copied aside first, and the check start left them as they were.
- After the last change of code, the build made from 7153fda passed a check start the same way: the main menu, the game closed by itself, 33 lines with no warning or error and nothing private. That build is in the game's folder. The owner's logs were again left as they were.
- Each of the round's commits built and passed by itself before the push, the rebuilt one among them.
- The comparison of the commits named 15 runs of four lines or more written twice. Five of them wanted to become one, and did, in four commits of their own; the other ten are said above.
- The privacy scan, over the working folder and every branch, found nothing open.

## Left open

- The guard over sentences counts two texts in the scene's code that are not spoken. They stay counted: the guard is a pattern, not a proof.
- The message of the commit that gave the scene key table's tests their new cases speaks of 48 breaks of the table. 44 of them were the table's, and 4 the fight's. A commit's message is not rewritten.
- The message of the commit that folded the theory for a held key says that the 3 breaks only it had caught are caught in more rows now. Two of them are, in three rows each. The break of F is caught in one row, as it was.
- The standing test of the manual's key reference can be built now: `docs/BACKLOG.md`.

## What awaits the owner

The branch's build is in the game's folder. Its check decides the merge. Everything should sound and read as it did, and any difference is a finding.

1. In a town, about a quarter hour on foot. At the start, the key hint: "Navigation available." and the keys.
2. Then every key of a scene once, as the manual lists them under "In a scene": the brackets, also with Shift; M, Comma and Period; Equals, also with Shift; Ctrl plus M; Slash, also with Shift; Apostrophe, Semicolon and F, once on a seat and once more to stand up; the arrows, with Shift and with Ctrl; P, B and Q; X; R; G, Z and CapsLock; F1, "No battle orders here."; T.
3. On a horse: F to mount, and M until "Horse on course." Then off the horse again.
4. One fight: J, L, I, K and H, and the numpad with NumLock on. In a battle, Backspace, Ctrl plus O, and a digit.
5. Afterwards, the log has no warning, and its last line counts its lines.

On the owner's word the branch is merged into `main` without a merge commit, and pushed. Then the branch and the local one with the commits from before the rebuild are deleted.

## The commits

`git log --grep="^Round 135:"` lists them, newest first: 34 in all, this record the last.
