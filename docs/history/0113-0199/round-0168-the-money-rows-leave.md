# Round 168: the money rows leave the clan screen, and four answers on the inventory

Started 2026-12-24. State: open.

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

## Progress

- Done: this record is open.
- Next: a test first, that after the renown comes the first tab's heading and no money. Then the rows leave `Narration/KnownScreens.Clan.cs`.
- Then the documents: the manual, the decisions (all five answers), the open questions (Q129 to Q133 leave), the backlog (the four builds that wait, and the gold's tooltip on the map), the field tests, the status.
- Then the three checks, the push, and a deploy with its check starts once the game is closed.
