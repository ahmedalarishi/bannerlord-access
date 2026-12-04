# Round 117: the screens follow the owner's answers

Started 2026-12-04. State: in progress.

The owner answered the questions that round 116 found on seven screens. Most answers say: follow the screen. This round builds them. It is too big to check in one go, so it goes one screen at a time, in the order of round 116, and each screen is a checkpoint: tested, committed and pushed. Every change is a test first, then the code.

## The owner's notes

Given in the assistant's words, as always. Each answer is a line in `docs/DECISIONS.md`.

1. The quest journal and the saved games, Q24 to Q27: follow the screen in all four places.
2. The journal idea of Q22: no longer wanted.
3. The settlement panel, one question at a time. Q28: read the parties, after the people. Q30: the screen's order, the name first. Q31: the game's words, on the clan's fief panel too.
4. Q29, the settlement panel's issue rows: yes in principle, but first verify what the game does and weigh the proposal again.
5. The appearance screen, Q32 to Q34: follow the screen in all three.
6. The board game's controls, Q38: follow the screen in all five places.
7. The clan screen, Q35 to Q37: follow the screen in all three.
8. Four older questions, one at a time. Q4: drop the role's effects from the role row. Q5: keep "not assigned, by default". Q9: keep the short words of the icon buttons. Q10: keep all three words.
9. The kingdom screen, Q39 to Q42: as proposed.
10. Q43: keep the words. Q44: say the screen's words where nothing is selected.
11. A new question, found at the end of round 116: on army management, a party in the army reads its leader's name, as the screen shows. Its ships as well, but first find out how the game handles ships without the naval expansion.

## Progress

1. The record and the decisions: done. Twenty-six questions left the open list.
2. Journal: done. Q24 to Q27 are four commits, each seen failing first, and the manual, A6 and P16 follow them. The saved games screen shows the hero beside the selected save, not at the group's heading, so each save reads its hero, since browsing selects it. Sixteen breaks were tried in a scratch clone, and each was caught.
3. Settlement panel: done. Four commits answer Q28 to Q31, tests first. One more makes Space on the name or on a number say there is no action, as the rules ask, and one gives the tests a shared stand-in for the game's text.
   Q30: the name comes first, a village's state in words, then the numbers in the screen's order. Q31: Hearth, Criminal Rating, and a change as the screen writes it, "(+3)", on the clan's fief panel too.
   Q29, after the check it asked for: the game fills the panel's issue list only while a person's popup opens, shows it only there, and keeps the last person's quests after the popup closes (read from the game's code, v1.5.7). The issue rows are gone. Each person names their quests, each with its title, as the popup lists them.
   Q28: the parties follow the people under the heading "Parties", the game's word for that list. Each reads its name, its members or "?", its ships and its quests. Read from the game's code, v1.5.7: without the naval expansion no party has a ship. That also settles the research that note 11 asked for.
   The manual, T3, T4, P17, X15 and X16 follow. Thirty-seven breaks were tried in a scratch clone, and each was caught.
   Chosen while building, to be named to the owner at the round's end: a village's state in words; the heading without a count; a party read without its popup's description; the encyclopedia key on a party. Whether Space on a party should open its popup is Q45. Two items went to the backlog.
4. Appearance: not started.
5. Clan screen: not started.
6. Board game: not started.
7. Kingdom screens: not started.
