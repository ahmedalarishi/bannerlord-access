# Round 117: the screens follow the owner's answers

Started and finished 2026-12-04. State: finished.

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
4. Appearance: done. Three commits answer Q32 to Q34, tests first, and one brings the manual and A7, P18, P19 and S19 along.
   Q32: the category and action buttons are icons, so their rows read the game's hover texts, again on every call: "Markings" for the seventh category, "Randomize All" and "Reset" for the buttons. The screen opens with its title, "Character Customization". The styles and colors, which the screen leaves unnamed, keep the mod's names.
   Q34: each category reads its rows as its layout stacks them (read from the game's layout files, v1.5.7). The eyebrows stand under Eyes, though the game's own number for them points to Mouth.
   Q33: Face starts with the Skin Type picker, and Change Clothing ends the buttons. Left out where the screen hides them: the gender on the map, Flip Hair, and Randomize All and Reset All at a barber, who opens Hair alone.
   Thirty-four breaks were tried in a scratch clone, and each was caught.
   Chosen while building, to be named to the owner at the round's end: the buttons follow the screen's column too, with Undo and Redo after Reset All; the game's English where a hover text is empty; a female figure's beards and the empty lists of sliders under Hair and Markings left out, by the same rule; Change Clothing said without whether the figure is dressed.
5. Clan screen: done. Four commits answer Q35, Q36, Q4 and Q37, tests first. One points the comments to the rulings on Q5 and Q9, and one brings the manual and P20 to P26 along.
   The field tests had reached 19,899 characters of their 20,000. As the plan of round 113 says, what waits for a kingdom, a tournament, a siege or a release moved word for word to a second file, `docs/FIELD-TESTS-SPECIAL.md`, under the same limit and a test of its own.
   Q35, read from the game's layouts, v1.5.7: the income part lists the alleys before the supporters. A party's switches come before its wage and limit. A workshop's Manage Workshop follows its name, and its goods follow the warehouse rows. A fief's notables, members and Send members come before its villages, and the governor with its button comes last.
   Q36: a party's panel no longer lists its heroes, which the screen does not show, and reads the roles only while the party has a hero besides its leader. A garrison keeps its troop counts: the screen shows them, since the game gives a garrison a mobile party (read from the game's code, v1.5.7).
   Q4: a role row says its holder alone. The candidates' cards still read the effects, as the screen shows them there.
   Q37: a fief's row reads its governor under the screen's heading word; a value in the game's warning colour says "warning" after it; a workshop's goods say what the warehouse holds; the supporters' panel opens with its title.
   Twenty breaks were tried in a scratch clone, and each was caught.
   Chosen while building, to be named to the owner at the round's end: Change leader stays last, as the layout puts it at the foot of the leader's figure, low on the left, not at the top as Q35 said; a party's size stays beside its name, though the screen shows it low, beside the wage; the words "warning" and "warehouse" for a colour and an icon; a halted workshop marked by the same rule; the supporters' title without the total, which stays on the list's row.
6. Board game: done. One commit answers Q38, tests first, and one brings the manual, B2, B7 and B8 along.
   Q38, read from the game's layout and code, v1.5.7: the controls behind Slash read the screen's column in the game's words. Whose turn it is, alone, once the first turn has begun; no row while the board is set up; in a dice game the roll, then Roll Dice, greyed out without a reason while no roll is allowed; How to Play, which reads the page the screen shows with its number, Right and Left turning the page as the rules window's arrows do; Forfeit.
   The game's name is read where the screen shows it, as the rules window's title. The bet and the opponent, which the screen does not show, are gone, with the code that read them.
   Seventeen breaks were tried in a scratch clone, and each was caught.
   Chosen while building, to be named to the owner at the round's end: "Dice, not rolled" for the game's "-"; "1 of 2" for the game's "1/2", which a speech voice could read as a fraction; Right and Left on the rules row; at the last page Right reads it again.
7. Kingdom screens: done, in three parts. The first: the Clans, Fiefs and Policies tabs, with Q39 and Q44. Five commits answer them, tests first. A sixth adds a test that came after its code: nothing held that an empty line of a policy's effects is left out. One more brings the manual, X2, X17 and X18 along.
   Q39: both policy lists, each under its heading with its count, as the screen shows them side by side. The switch row is gone: the screen has none.
   Q44: a tab with nothing selected says the screen's own words, such as "No Clan Selected", by the game's own flag.
   Q42, read from the game's layouts and code, v1.5.7: each row reads the screen's columns, and the selected entry's panel follows as rows of its own, its title a heading. Space on a line of a panel says there is nothing to press.
   A clan's tier moved to its panel, which names its members and its fiefs. A fief's row lost its count of villages, which the screen never shows: the layout binds it to a number the view model does not have. Its panel names the owner, reads the stats as the clan screen does, and names the villages. A policy's row reads its name; its panel reads its description, its effects, and the support bar's title with the percentage the bar carries.
   Twenty-seven breaks were tried in a scratch clone, and each was caught, the empty line only by the new test.
   Chosen while building, to be named to the owner at the round's end: the fief's owner under the list's column word, "Owner: Derthert"; no Fiefs line for a clan without fiefs; the panels' titles as headings; "likelihood" after the support bar's percentage, where Q43 kept it on the button.
   The second: the Armies and Diplomacy tabs, with Q40, Q41 and Q42. Three commits answer them, tests first, and one brings the manual, X18, X19 and X20 along.
   Q42 on the Armies tab, read from the game's layouts and code, v1.5.7: a row reads the screen's columns, the name, the leader, the men, the parties and where the army is. "Your army" stays, as Q43 ruled. Create Army follows the list. The panel reads the name as a heading, "Men Count" and "Cohesion" in the game's words, the ships while the army has any, what it does with Show on map beside it, both only while its aim is a settlement or a party, and its parties.
   Q40: Manage for your own army, Disband for another's, each with the game's line. Show on map reads the game's name for the icon alone. It closes the kingdom screen and moves the map's view to the army.
   Q41 and Q42 on the Diplomacy tab: a war's row reads its enemy's name, a kingdom at peace its name and its icons by their hovers, the tribute by who pays it. The war score is gone. The war strategy now shows only to the ruler, as the screen's selector does.
   The panel follows in the screen's order: the heading, "Vlandia, At War, Battania"; each kingdom with its leader, the tribute it pays and its clans; the war's days; the strategy; the agreements with their end times; the other kingdom's other wars and agreements; the bars with the numbers at their ends, so the casualties stay numbers; two toggles, the second putting the war's recent events in place of the bars; then the proposals.
   Forty-three breaks were tried in a scratch clone, and each was caught. Two of them first did not compile, and were written again.
   Chosen while building, to be named to the owner at the round's end: a new army's badge left out; "selected" beside the toggle that is on; the war and peace icons on each row left out, as the list's heading says them; "Clans:" where the screen shows banners; "leader" before a leader's name, where the screen shows a portrait.
   Also chosen: the bars read with the kingdoms' names; the war log's last period dropped before its date; the other kingdom's lists read as "Battania, At War: Sturgia".
   The third: the election popup and army management, with Q42 and note 11. Two commits answer them, tests first. One points the kingdom's comments to the ruling on Q43, one brings the manual, X14 and X20 along, and one takes out a check that nothing could make fail.
   Q42 on the election popup, read from the game's layout and code, v1.5.7: an option's card shows the sponsor's portrait with a picture of the weight the sponsor puts behind it, then each clan leader who backs the option, with a picture of their own weight. The row reads them after the sponsor, each weight in the words of the three strengths that Q43 kept: "sponsor Derthert fully pushes, Aldric slightly favors". A picture the mod does not know, as after a game update, leaves the name alone, and the log says so once.
   Note 11, read from the game's layouts and code, v1.5.7: the army's own cards show each party's leader, its men, and its ships while it has any; the cards of the parties that could join show the party's name and no ships. The rows now do the same. Only the naval expansion gives a party ships, so without it they never show. The settlement panel and army management say a party's ships in the same words, from one place in the code.
   The check taken out looked for an empty name among those who back an option. The game names each of them by their clan leader's name (read from the game's code, v1.5.7), so the name is never empty, and no test could fail without the check.
   Fifteen breaks were tried in a scratch clone, and each was caught.
   Part two's push had waited for one mend, which its lines above do not tell. The check of each commit by itself found that the guard of the game's names could not find one piece of a name: the Diplomacy code joined each side's member names from two pieces while running. Before anything was pushed, the Diplomacy commit was mended in a scratch copy, with a backup, to pass each name whole. The side's four breaks ran again with a fifth, and all five were caught.
   Chosen while building, to be named to the owner at the round's end: "slightly favors", "strongly favors" and "fully pushes" for the weight pictures, the three strengths said of someone else; the sponsor's weight read after the sponsor; no heading word before those who back an option, where the screen shows none.
   Found and left as it was, to be named at the round's end: while the player is in a siege, the army's cards hide each party's cost and its "In Army", and the rows still read them.
8. The round's end: what was chosen while building now waits for the owner's word as Q46 to Q52, one for each screen, beside Q45. Q53 is the siege's cost on army management, found and left as it was. The kingdom ruling in the decisions now names the election's supporters, which Q42 listed.
   The build was deployed, and its check start reached the main menu, with no warning in the log. What the round changed waits for the game: the field tests marked 117, in both lists.
