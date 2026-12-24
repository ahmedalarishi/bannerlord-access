# Round 168: the money rows leave the clan screen, and four answers on the inventory

Started and finished 2026-12-24. State: finished.

## The owner's notes

They are the answers to the dialogs that closed rounds 166 and 167.

1. Slaughtering (Q129): U on an animal only marks it. Enter slaughters it, with everything else that Enter confirms. Escape forgets the mark.
2. What the character wears in that place (Q130): the owner's own variant of the first proposal. Behind each number stands the difference as a signed number, as in "Body Armor: 38, +3".
3. A weapon's further uses (Q131): each at the end, by its name, with what differs.
4. Period reads the card itself (Q132), and the line "Type" stays.
5. The clan screen's money rows (Q133): the owner asked for a second check, with the game's change log. Asked again with what was found: the rows leave now.
6. Building the first four waits for the owner's next notes. They test the present build first.

## What the second check found

- Read from the game's files and code, v1.5.7, a second time and from three sides. One layout alone binds the five values and the gold's tooltip, `ClanFinance.xml`. No layout in any module includes it, and no code names it. The clan screen loads one movie, "ClanScreen". That screen's own file still holds two measures named after a gold icon of a finance part, and nothing uses them.
- The change log. The maker's own site refuses automated reading, so the notes were read from Steam's news for the game. The post "Beta Patch Notes - WS v1.3.0 / BL v1.5.0", of 2026-08-19, says under "Clan and Party" that the finance screen was removed from the Clan tab. It does not say where the numbers went. The early-access notes "e1.5.0" of 2020 hold no such line: a search had first pointed there.
- The mod's rows were built in round 34, on v1.4.8, a week before that post, when the screen had them. So both are right: the rows as they were built then, and the reading of v1.5.7.
- Where a sighted player finds the numbers now: the tooltip over the gold on the map's bar (`MapInfoVM`, through `CampaignUIHelper.GetDenarTooltip`; read from the game's code, v1.5.7). The mod does not read that tooltip. It is in the backlog.

## What was done

- The clan screen reads no money. The table of the five rows and their heading left `Narration/KnownScreens.Clan.cs`. After the renown comes "Members, heading", and H from the top stops there.
- The manual says that the screen shows no money. `docs/DECISIONS-SCREENS.md` and `docs/DECISIONS-KEYS.md` have the five answers. Q129 to Q133 left the open questions. P94 is new in the field tests.
- Nothing of the first four answers is built, by the owner's word. The backlog names each, and P68 to P71 wait with the slaughter.

## What was verified, and how

Verified on the development machine:

- The new test was seen failing first, and with it the test of the whole list: 2 of 115 failed. With the rows gone, both pass. To break the new rule is to put the rows back, which is what the failing run was.
- The whole suite, 8473 tests, none failed. Each commit was built and tested by itself, and passed.
- The commits compared with each other: 2 files were changed by more than one of them, the record and the status, and no run of lines stands twice.
- The build made from d82fb1af is in the game's folder. Its three check starts reached the main menu, with no warning.
- The privacy scan found the two known lines of the local git settings, which are never pushed, and nothing else.

Not verified: the clan screen without its rows has not been heard in the game. Of the change log's post the last fifth was not read word for word; the line about the finance screen stands in the part that was.

## What is left open

- The four answers that wait to be built, with the owner's next notes.
- The gold's tooltip on the map's bar, in `docs/BACKLOG-SCREENS.md`: since this round nothing of the mod says the clan's income and expenses.
- The stand-in for the clan screen keeps the five values, which the game's view model still has: the new test needs them to be able to fail.
