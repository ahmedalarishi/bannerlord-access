# The plan that followed the review of round 169

The code review of round 169 is `docs/CODE-REVIEW-ROUND-169.md`. This plan came out of it, after the owner's answers and two readings by a critical reviewer. The owner approved it on 2026-12-24, as it stands here. It is written to the owner: "you" is the owner, and "I" is the session that builds it.

Each step has a state line. Part one started with the approval. Each step of part two starts on the owner's word.

## The point

- You asked for a sweep: the code since the last refactor plan, the tests' time, stale tests, and one check start in place of three.
- The research is done. The code is sound where the last plan built a guard, and it has grown heavy in three places. A whole test run takes four to five times as long as it did after round 115. The check start runs three times where once would do.
- This plan has two parts. Part one is five steps that are meant to change nothing a player hears and need no check in the game. They started with the approval.
- Part two is seven larger steps. Each waits for your word, one at a time. Six of them end in checks by you in the game, 13 checks in all, each when the behavior it touches has been heard. Rounds for your notes go on in between.
- The critical reviewer on Fable 5.2 at its highest effort read the draft and then the revision. Its first reading found fourteen things that had to change. Its second found eight of them in whole, six in part, and eight new faults, most of them small. All of that is mended in this version.

## Words used here

- The frame: the mod's work that runs many times a second.
- The engine: the one generic part that reads any screen from its description. Its upkeep: what it does in every frame without a key, such as noticing that a popup closed and saying so.
- The root: the one class that makes the mod's parts and connects them. The catalog: the large class that lists all screens.
- Pure code: code that works without the running game, so that a test can prove it.
- A guard: a test that holds a rule of the code. A pin: a test that fails when two spoken lines change places.
- Planted: done on purpose to see a test fail. A scratch copy: a copy of the code outside the repository, for such trials.
- A sweep: a test that presses every key in every state.
- A stand-in: a copy made for the tests, of a thing of the game's or of the screen reader.
- A cut: a class that does too much is divided, and nothing a player hears changes.

## What the research found

- The last plan's mends hold wherever a guard was built with them: the scene's behavior, the shared sound pieces, the folders' order, no silent catch, one speech pipeline.
- Three files took most of the growth. The engine's central class has 5,208 lines, where it had 3,356. A screen is described by options: there are 123 kinds now, and 55 to 57 of them are used at one place only, by how a place is counted. The root has 1,042 lines, where it had 640.
- One safety net stands around the whole frame, so one failing part silences all parts behind it.
- A whole test run takes 85 to 108 seconds for 8,473 tests. About a third of that is the program's cleanup of memory. I measured the two settings that the helper proposed. Without them a whole run took 97 and 97 seconds. With them it took 62 and 58. All 8,473 tests ran each time.
- Three check starts took 178 seconds at the last deploy.
- The whole review goes into the repository in step 1.

## What you have decided already

- The unattended tour: decided when the first cut is due.
- "Say the last line again", which no key reaches: deleted.
- The status's two growing lists leave it, and one counted line takes their place.
- When one part of the mod fails while the rest goes on, the mod says so once in a session for each such part.
- The record's faulty commit was folded with its mend. The round's four commits are pushed.

## What the approval also accepted

The owner accepted all five with the plan.

1. A cut waits until the behavior it touches has been heard in the game. 297 field-test items are open, and many lie on the code that part two cuts. Each cut first names its items and waits for them, unless you say otherwise at that cut. The reason is the last review's own lesson: a fault after a cut cannot be placed if the behavior was never heard before it.
2. One cut at a time. Each is one merge, so that one revert takes it back.
3. A rule for the code: a new kind of option is added only when two screens need it. What one screen alone needs becomes code of that screen's own, from step 8 on. Until then a new option with one user carries its reason.
4. A rule for comments: a comment says what the code is and why it is so now. A pointer to a round, as "(round 145)", stays allowed.
5. The check start called Plain is dropped at once. A deploy gets two starts until step 4 makes them one.

## Part one: started with the approval

For all five steps: on `main`, one commit for each concern, pushed after the three checks.

### Step 1. The status shrinks, and the research goes into the repository

State: done in round 169.

For the player: nothing. Taken back by: reverting its commits.

1. Tests first. Every field-test item ends with its round: that holds today, 297 of 297. The counted line equals what the field-test files give. Every short name in the status is an open item or an open question, and the test knows a key's name, such as F1, from an item's: that fails today, on W4, which you confirmed in round 167. No line of the status begins with "Round", numbers and a colon, so the lists cannot come back. The status gets a limit of its own, 5,000 characters and 45 lines.
2. The two lists leave. One counted line takes their place. "What can be tested now" stays as it is.
3. A script in the repository prints the short names by round, for whenever you ask. Its test plants an item.
4. The review becomes a document of its own, and this plan another. What the review cannot hold goes to the backlog, item by item: the smaller findings on tests, comments and scripts.
5. One question goes to the open questions for later: eight field-test items share their short name with a key, such as F1, and the two are easily confused.

### Step 2. The tests: fast again, and nothing that protects nothing

State: done in round 169.

For the player: no key and no word changes. No test is skipped. Taken back by: each change is a commit of its own.

The order matters here.

1. Some tests pass when they find nothing to check. They are mended first. The test that searches the repository for private values passes when it cannot find the repository's history. The test of the scan's script passes when the script is missing. Four more pass when there is nothing to look at.
2. In all, of the 19 tests that can hardly fail: 8 are mended, 1 loses a check that can never fail, 3 go, and 7 stay. Six of those seven hold a spoken word that no other test holds.
3. The tests' memory check says more when it fails: how many cleanups of memory ran while it measured, which of the tests' parallel workers it ran on, and whether measuring again gives the same. As a diagnosis in the failure's text, never as a second try that passes. It has failed twice without a known cause, in two different tests: at a push of round 146, and once in this research under a setting that this plan does not take.
4. The two settings of the test run. First: the cleanup of memory works on all processors at once, and the tests wait less for it. Second: some tests run once for each example on a list; today every example is listed before the run begins, and that listing is switched off. The same tests run.
   - Before they are adopted: five whole runs each way, in turn. Then the check that builds and tests each commit by itself goes up from today's two at once to three, then four, and stops at the first that fails or takes most of the machine's memory. The switch is handed on to every program that the tests start, and what that adds to memory is measured with it.
   - Two tests hold the setting. The first: the test project names the settings file, and the file sets the switch. The second: where the switch arrived and the machine has more than one processor, the run has the faster cleanup. A probe showed that a test can see this. The second is tried once with the test program bound to one processor.
   - The switch has two names. The one in the maker's documents did nothing here, by the helper's records. The older name works, and the build guide will say so.
5. A third setting would save about ten seconds more. It is not taken. By itself it makes 930 tests fail, because they no longer find their files, and it would need 64 test files changed. It goes to the backlog with what it needs.
6. A round's record names the tests and the seconds of its last whole run, so that the trend can be read later. The skill for finishing a round says so. Only four rounds since 113 wrote a time down.
7. Dead code goes, each piece with its tests, after a search by name that counts comments and tests too: "say the last line again"; the board game's pawn line; an option for a row's second text that no screen uses; and four settings that nothing has read since round 110.
   - Before the settings go: a test that the settings file explains every setting in a line of its own. And a test that a file with every setting away from its default reads the same afterwards and is written back letter for letter. The build in the game's folder has the attack timing log switched on in that file.
8. The pulses' tests. 44 tests run people who are no enemies on a pace that ended in round 145. An enemy still goes by the distance. They are rewritten to the calm pace. Three tests that hold nothing but the old pace go, and with them the old pace's own code, which nothing reads then.
   - Proof: I break the pulses' code on purpose in several ways, each with a name. The old tests run against each break, then the new ones. The new tests must catch every break that the old ones caught.
9. 38 tests try one key each. A sweep already presses every key in every state, and holds all that these 38 hold. Those whose name or comment gives no reason go, after each key was broken once and the sweep failed. A reason moves to the sweep's list.
10. The game has one part that moves the choice through a list. The tests have seven copies of it, and two behave unlike the game's. One copy takes their place, and a test compares it with the game's own. A test that turns red on the right copy is a finding about the mod: it is reported to you, and not adjusted.
11. Two gaps are closed. A test holds that a repeated failure is logged once, and it misses one place in the root. And the search field's connection to the keys gets a test, if it has none.
12. Four test classes that hold the same line of the check start's script become one.

Stays as it is: the 20 tests of the slaughter's two presses, until round 168's answer is built. And a sound that moves, stops or loops, which nothing calls, until the sound plan's step 5 is designed.

Proof: for a deletion, the whole suite before and after, with the count of tests explained to the last one. For a rewrite that proves nothing, so each rewrite has its planted breaks.

### Step 3. The order of speech is pinned

State: done in round 169.

For the player: nothing. Tests only, and green on today's code. It comes before step 4, which moves a call in the frame.

Why: the reviewer counted 440 places in 74 test files where a test reads the last line that was said. A test that reads the last line does not see two lines change places. The engine's upkeep has 12 steps in a fixed order, and that order is the order of speech. Every cut of part two needs this proof first.

1. The mod does its work in a fixed order. For every two things that follow each other in it, among the engine's 12 steps and among the frame's parts, a test lets both speak in the same frame and holds every line in its order. The two are swapped once in a scratch copy, to see the test fail. Or one line says why the two cannot both speak in one frame.
2. A comparison of everything the tests say. The tests have two stand-ins for the screen reader; the root's tests use the second. Both write down every line with its priority, and every call that stops speech, at the moment of the call. A script compares all that was written before a change with all that was written after it. It is believed only after the same code gave the same result twice, and each planted swap gave a difference. It joins the repository, with a test.
3. A test that holds what an idle frame costs in memory today, so that later steps add nothing to it.

### Step 4. One check start

State: done in round 169. The logs by hand hold each line that a start with both checks is judged by. Six ways a start can fail are held by no test, and stand in the backlog.

For the player: nothing. The checks run only when a check start asks for them. Taken back by: reverting; the two separate starts keep working throughout.

1. At once, with no code: the start called Plain goes, and the skill says which starts a deploy gets. What is given up: no start then runs the mod with nothing asked of it. The checks do nothing before the main menu and after their last line.
2. A small piece beside the root runs the asked checks one after another. The next begins when the main menu is ready again, no screen of the mod's is open, and the keyboard is back with whoever had it before the first check. It writes one closing line. It is one call at one place in the frame, and a test holds that it does nothing when no check is asked.
3. The options' check leaves the root, where it is 49 lines, and becomes a class beside the console's check.
4. The script takes both checks in one start, reads each check's failure only from that check's own lines of the log, waits for the closing line, and names each result.
5. Deploy, then one start, with every output in one folder, becomes a script of the repository. Where the joined start fails, it runs each check in a start of its own and reports both. That is a diagnosis, never a second try that passes.

Proof: logs written by hand, one for each way the start can fail; the script must read each rightly. Then ten real starts in a row before the two starts are retired, since the thing depends on timing. Then each check is broken once on purpose: a build with that break is put into the game's folder for one start, which must fail and say which check. The good build is deployed again and its start passes before the session ends, and the record says so. All of it is verified on the development machine.

Saving: about 100 seconds a deploy, calculated from the measured parts.

### Step 5. Guards, scripts and documents

State: done in round 169, all ten items. Guard 3 lists nine places and not eight: the ninth is the engine's held arrow, which uses a function of the screens' base class. A critical reviewer read steps 2 to 5 as they were first pushed and found twelve points, which are mended. A second reading, of the last items, found fifteen more, which are not: `docs/CODE-REVIEW-ROUND-169.md`, section 7.

For the player: nothing is meant to change. Items 1 to 3, 5 and 7 are tests. Item 4 changes a check that runs as the mod starts: a wrong description would be refused there, and the test that registers every screen shows that before any build. Item 6 moves sentences without changing a letter, and step 3's comparison proves it. Taken back by: reverting.

Guards, each seen failing once on a planted breach:

1. Most of the mod's code must work without the game, so that it can be tested. A test holds that this code names nothing of the game's, wherever such a name could stand. What the mod reads by a name written as text is held by other tests.
2. The mod reads 33 values of the game by their names written as text, 14 of them private fields, for which no test compares the name with the exact place in the game where it is read. Each gets such a test. These are the names that a game update breaks first.
3. The largest folder of the code gets a rule for which of its files may use which, with no file moved. Every file stands on exactly one list, and a file on none fails the test. Eight places that break the rule today are listed as exceptions until step 12.
4. Some descriptions are helpers of a screen and never speak by themselves. Few options mean anything on them. Today a list kept by hand says which options are refused there, and newer options are missing from it. It is turned round: such a helper may set only the few that mean something, and every other one is refused without a list.
5. A test counts the options that one screen alone uses, and says how it counts. The count may rise only when the new option's reason is written beside it.
6. The engine's own sentences move into one home, letter for letter. The board game's two words, "Board." and "Controls. Down browses them.", come from what the board's description already hands in. A test holds that no file of the engine writes a sentence at the place where it is spoken.
7. Comments. The rule goes into a rule file. The 121 comment blocks that a pattern finds are read once, and those that tell history are listed by file. That list may only get shorter. Two comments that state a wrong count are mended.

Scripts and documents:

8. The script that compares a round's commits gets its first test, with a planted repeat. So do the two tools of the game-update skill, and the script that finds the game's folder, which four others use.
9. One script runs the three checks before a push, one after another as the instructions say, and ends in one result. The script that breaks a rule on purpose learns to run several breaks at once in fresh copies, since every step here leans on that.
10. The build guide is split by purpose, and its sentence on the tests' time is corrected. The two full rule files keep the rule; the story of how a thing was found moves to the document of its area.

## Part two: the cuts, each on your word

How every cut goes:

- It first names the field-test items on its code, and waits until they are heard, unless you say otherwise.
- A branch of its own. New work on `main` is brought into the branch. The branch's history is never rewritten.
- The critical reviewer reads it, and gets the code and the comparison of speech, not my conclusion.
- It is deployed, and you check a short list in the game, written as field-test items beforehand.
- When it is due you are told what the unattended tour could show for it. As built, the tour opens nine screens and walks one tab's rows, with no keys and no popups. For steps 6 to 10 that is next to nothing. For step 12 it is one tab of the kingdom, the clan and the character screen.
- The order that binds: step 3 before every cut. Steps 6 and 7 before step 10. Step 7 before the third branch of step 8.

### Step 6. The frame holds when one part fails

State: taken into build 1 of `docs/PLAN-ROUND-179.md`, which the owner approved.

Branch: `refactor/frame-parts`. Checks by you: one.

- For the player: nothing, as long as nothing fails. If a part fails, the rest keeps speaking, and you hear once for each part that fails, for example: "The map's time keys have failed. The log has the details." Each of about 20 parts needs a spoken name. That wording is mine to choose and yours to overrule.
- For you: play one session as usual. The log must name no failed part.
- Before the build: the list of the frame's parts, and which of them must fail together. Two such groups are known. A screen's keys and the engine's upkeep. And the part that decides which keys the game is kept from, with the tables that act on the keys: apart, a failure could leave a key acting for the mod and the game at once.
- The log names a failed part once, and counts its failures as the session ends.
- First a test that fails on today's code: one part fails, and Down must still read the next row at once. To hear the line in the real game, a build with a part broken on purpose is put into the game's folder for one check start; then the good build is deployed again and its start passes.

### Step 7. A question changes nothing

State: taken into build 1 of `docs/PLAN-ROUND-179.md`, which the owner approved.

Branch: `refactor/purge`. Checks by you: one.

- What it is: when the game closes a screen, the mod takes it off its list of open screens, and that can speak. Today at least 10 plain questions to the engine do this on the side. Six places ask such questions from inside the game's own code, between the mod's frames.
- The design: a question looks past closed screens without removing them. One place removes them and speaks.
- Before the build: the code removes closed screens at 58 places. Each is sorted: a place that only asks, or a place that acts. Four other questions count closed screens today; where an answer of theirs would change, that is named and pinned first. One difference of a frame is known: one question in the root is asked before the frame's first removal today.
- Proof: two tests for each question. It says nothing and changes nothing. And with a closed popup still on the list, it answers as it does today after the removal. For the turn to the map: in the frame in which a turn is over, no key acts as on the map. The tests of a popup's close pass unchanged, and step 3's comparison is equal.
- If it went wrong you would hear "closed" late or twice, or Enter or Escape would act twice or not at all.
- For you: popups closed by Escape, by a choice, and by the game; the turn to the map; a text field. Heard first: M32 to M34, and the popups' items.

### Step 8. A screen brings its own code

State: waits for the owner's word.

Three branches. Checks by you: three.

- What it is: one screen's behavior stays with that screen. A screen's description can bring a small piece of code of its own. The engine calls that piece in every frame and at a key, and need not know which screen it serves.
- The design comes first, in writing: what such a piece is asked, what it may reach of the engine, and what it may not do.
- Three pieces of the engine serve one screen each, 771 lines together: the encyclopedia's search, a story notice, and the turn to the map. They become the first three such pieces, the smallest first.
- Four more pieces leave the central class and become classes that keep their own memory: the held arrow, a text field's echo, Escape's protocol and Enter's.
- 126 places in the tests build the engine. How they build it does not change in this step, so no test has to be touched.
- Proof: step 3's pins and comparison, the engine's own tests, and the tests that go through the root.
- For you, by branch. First: a held arrow on a long list, typing in a text field, the encyclopedia's search. Then: Enter and Escape on a screen, a popup and a menu. Then: a story notice's buttons, and the turn to the map and back.
- If it went wrong, a key would act twice or not at all, or lines would come in another order.
- Heard first: M36 to M39 for story notices, M32 to M34 for the turn, and Enter's and Escape's items of rounds 150 to 163.

### Step 9. The root

State: waits for the owner's word.

Branch: `refactor/root`. Checks by you: one.

- Each setting is declared at one place, together with when a change takes hold: at once, in the next scene, or the next time the game starts. Where that is later, its row on the options screen says so, as four rows do today. Today ten groups of settings are applied twice by hand.
- Two switches of the settings file alone are read once as the mod starts. A test holds them too.
- The mod's seven own screens get one small class that holds their list. Its order decides which refusal is said where two apply. Behind the seven stands a story notice, eight links in all, and a test holds the order.
- Everything the mod needs from the game is handed over as one bundle, not as 37 separate things.
- Proof by two tests, each failing first where today's code is wrong. For every option: a change reaches its part, or the option says when it takes hold. For every pair of the mod's screens: the second is refused with the first one's sentence.
- For you: a setting changed on the options screen takes hold when its row says it does; each of the mod's screens opens and closes; a second one is refused while one is open.
- If it went wrong, a setting would take hold late without a word, or two of the mod's screens would be open at once.

### Step 10. Who has the keys

State: its stage one is taken into build 1 of `docs/PLAN-ROUND-179.md`. The rest waits for the owner's word, and comes after steps 6 and 7.

Stage one on `main`, stage two on `refactor/whose-key`. Checks by you: one. The highest risk of all. It comes after steps 6 and 7.

- What it is: whose key it is now is decided in five places today. It becomes one small piece of code, asked afresh at every use and never stored.
- Today's order does not change. It is taken from the code as it stands: a text field's keys, which give way to a story notice; the objectives' key; a screen with keys of its own; Enter; the upkeep; a story notice; no screen is up; the search; the turn to the map; the map; the next panel.
- Stage one changes nothing. The new piece runs beside today's logic and is handed the answers that the logic already got, so that it asks the engine nothing a second time. Where the two disagree, the log warns once with the state, and a check start fails on that warning. You play as usual, and I read the played sessions' logs for the warning. No warning speaks only for the states that were played.
- Stage two: the five places stop deciding for themselves and ask the new piece, one place at a time.
- Proof: the sweeps pass unchanged. And first a new sweep that looks at both sides: for each state and each key, the mod acted or the game got the key, never both and never neither, with the exceptions on a list.
- The modes are written as field-test items before the branch is built.
- If it went wrong, a key would reach the game and the mod, or neither.

### Step 11. A check for "mirror the screen" at a game update

State: waits for the owner's word.

No check in the game. It needs the game's files.

- What it is: a tool for the game-update skill. For each screen it reads the game's own layout files as the game loads them, and lists every value that the mod reads aloud and the layout does not show. The clan screen's five money rows of round 168 are its test case.
- It is not built or tried yet. A simpler form failed that test case. It finds what is read and not shown. What is shown and hidden it does not find.
- Its test case runs at every use, and the tool ends with an error where the case is not found. A second test case uses a name that I make up and plant in a copy of the mod, and works with every version of the game.
- I read each hit against the layout by hand first. What remains comes to you as one list, by screen, with one proposal for each.
- 39 lines in the code state a fact of the game with an older version. Each is read again. A mend that changes what is heard is a question to you and a field-test item.

### Step 12. The row helpers, then the long builders

State: the clan is taken into build 1 of `docs/PLAN-ROUND-179.md`, and the character page into its build 3. The rest waits for the owner's word. Guard 3 of step 5 found two more things for it to move: `KnownScreens.NoGame`, which is no row helper, and `ScreenRows.Gone`, which the engine's held arrow uses.

One branch each. Checks by you: six.

- Several screens build their rows with the same helper code. It lies inside the catalog. It moves out first. It is moved, not merged: only what is equal letter for letter becomes one. Differences are listed, and a word changes only on your answer.
- Then one screen a branch: the kingdom, whose builder is one method of 648 lines; the character sheet; the order of battle; the face generator; the clan.
- Proof: each screen's own tests unchanged, step 3's comparison, and one row dropped on purpose for each section.
- For you: each screen's tabs walked once, row by row, with Enter on one button of each kind.
- If it went wrong, a row would be missing, or two rows would have changed places.
- Heard first, for the kingdom: X81, X82, X66, X68, X58, X57, X51, X69, X52 and X70. For the clan: P23, P80 to P86 and P94.

## The rest

### Your load

- Part one: none.
- Part two: 13 checks in the game. Steps 6, 7, 9 and 10 have one each, step 8 has three, step 12 has six. Each is a short list of field-test items.
- Step 11 brings one list of hits to you, with a proposal for each.
- Besides: the 297 open items, of which each cut names its own.

### Who does the work

- The session. Helpers on Opus 5.6 at its highest effort take parts that do not touch each other, work in scratch copies and hand back patches. The session checks and commits each.
- Every cut is read by the critical reviewer on Fable 5.2 at its highest effort before it comes to you.

### What is not done, and why

- No group of tests is skipped, also not for a commit that changes documents alone. That was 98 of 376 commits in rounds 150 to 169. It is ruled out, and after step 2 the gain is under a minute a commit.
- The suite in four parts does not become a script: the two settings beat it.
- No sweep of all comments in one go.
- The code that must work without the game does not become a library of its own. The test of step 5 catches every place that names something of the game's, and not a thing that arrives without its name being written.
- No file is moved inside the largest folder yet.
- Where the upkeep is called from stays. Moving it changes the order in three kinds of frames, and no harm was seen in today's.
- The five makers of a button's row are not merged unless they are equal letter for letter.
- Left as they are: 21 other things of the game that have several copies in the tests, the other rules that a description is checked by, the root's test file of 3,358 lines, and the catalog beyond the five builders.
- No continuous integration and no reflection cache: ruled in round 113.
- Round 168's four answers are no part of this plan. They wait for your notes.

### What only a run can settle

- Whether the faster cleanup holds with three or four checks of a commit at once, in time and in memory.
- Why the memory check failed those two times. It was found in round 171.
- Whether one start with both checks closes as cleanly as two.
- Whether the comparison of speech gives the same result from run to run.

### How it is checked

- Every rule is seen failing first, and each new guard is broken once on purpose in a scratch copy.
- The whole suite runs before a change of behavior counts as done.
- Before each push: each commit built and tested by itself, the commits compared, the privacy scan.
- A build that changes the mod's code is deployed and started once for a check, and the log must hold no warning.
- Nothing counts as verified in the game until you say so or a log of yours shows it.
