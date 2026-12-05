# Round 119: the owner's report on round 118's build

Started and finished 2026-12-05. State: finished.

The owner played with the build of round 118's end and sent notes on what was tried. This round reads the log of that session against each note, finds the cause of what went wrong, and says what to test next.

## The owner's notes

Given in the assistant's words, as always, under the owner's own numbers.

1. The saved games list was tried.
2. The clan screen and the party screen were browsed. Forming a new party is not open to the player yet, so that waits.
3. The settlement panel was tried, and its breakdowns were opened, but no lord's party showed up in it.
4. The game's question about safe mode at the start is always read without trouble.
5. The journal was browsed, and a quest now says whether it succeeded or failed.
6. The board game was tried.
6.1. On How to Play, the owner wants the earlier way back: the pages one under the other, How to Play first, then Movement and Victory, reached with Up and Down rather than Right and Left.
7. The appearance screen was tried.
7.1. Change Clothing now says "selected". The owner asks what the button does: whether it offers clothes to choose.
8. The log is to be read for anything that does not agree, and for what was browsed but not named.
8.1. The owner asks what to test next.

## Progress

1. The record: opened.
2. The log of the owner's session, read against each note: the build of round 118's end, one session, with no warning or error.
   Note 1: the saved games read as A6 expects, each campaign by its heading and each save with its hero. A6 leaves the list.
   Note 2: the clan screen showed P22 whole, P5, the order of P20's income part, and P21 on the player's own party. P21's switches, wage and Change leader wait for a second party. On the party screen, Space on the main hero's row was silent: the game shows no transfer arrow there.
   Note 3: no lord's party was in the town that day, only the garrison, the militia and the player's own party, so T5's actions could not be tried. The garrison's and the militia's popups stopped on their last line, and Left and Close came back with the time lock released. Two faults showed: the popup's lines said "Food : 0", and Enter on the popup's Close row closed it while the game opened its event log.
   Note 4: X11 is confirmed by the owner. The dialog is read, and the arrows with Enter answer it. The question comes only after the game was ended by force; two check starts in a row on the development machine left the game clean.
   Note 5: P16's "succeeded" and "failed" are confirmed by the owner, and the log shows a task with its progress.
   Note 6: the log shows B8 whole, and B2's controls. Note 6.1 is the owner's verdict on Right and Left. Before round 117, How to Play was one row whose Space read every page at once; it never had a row for each page.
   Note 7: the log shows P14, P18 but for Space on Reset, and P19 but for Hair. Note 7.1, read from the game's code (v1.5.7): Change Clothing only shows the figure dressed or undressed, in the hero's own equipment. It offers no clothes to choose.
   Note 8: after Space let time flow, the map said "It cannot be paused right now", and the next Space paused it. The log also shows M8, T2, and parts of T3, P7 and P15.
   Seen and left alone: the sound output opened once in 3006 ms, the second such opening on the watched list. An inventory item that cannot be traded reads "disabled" with no reason; it is in the backlog. After G to a town at its gate, "press Space to start" came just before the town's menu opened, and Space there then said "Nothing focused". Twice the game showed its loading screen while the appearance screen was open and then opened that screen anew, each time after the voice row was used; the mod read it again each time.
3. The questions, put with the question dialog. Q56, Enter on the settlement panel and the encounter panel: deferred by the owner, now on the open questions. Q57 and Q58, how the safe mode question is answered and how often it comes: answered, under note 4.
4. The changes, each a test first, then the code: the popup's lines read "Food: 0" (dfb7c2e); Space on a party row without a transfer arrow says "No action here." (a786b5c); the map no longer says that time cannot be paused, nor refuses travel while time flows (ada551b); How to Play lists its pages as rows read with Up and Down (478f346).
5. The documents of the report: the field tests, the manual, the open questions and the backlog.
6. The round's end: 13 of 13 breaks in a scratch clone were caught, each by the tests named for it. The whole suite of 2834 tests passed, and each commit was built and tested by itself. The build was deployed, and its check start reached the main menu with no warning in the log.
   Chosen while building: each page row keeps its number, as in "Movement, 1 of 2", as the owner ruled on Q49.
   Left open: Q56, Enter on the panels, deferred by the owner. T5's actions wait for a lord's party in a town, and P21's switches for a second party. What the round changed waits for the game: M12, T6, P27 and B8.
