# What could be built: the languages

The part of `docs/BACKLOG.md` for the mod's words in the game's languages: what stands, what is still English, and what a language asks for besides. How the translation works is in `docs/TRANSLATION.md`, and each family's account in `docs/TRANSLATION-FAMILIES.md`.

The number in brackets is the round whose record has the details.

## What stands

- Translation of the mod's words. `docs/TRANSLATION.md` has the research, the proposal and the size of the work. In every language of the game's: the words a row is built from, and the words of an option, such as "selector" and "on", since round 131, German since round 130; the words of a tab, such as "Audio tab", since round 132; the short words after a row's own, such as ", locked" and ", you", the names in place of one the game does not give, and the tutorial's trainers, since round 137. [129, 130, 131, 132, 137]
- The translation's fifth family, in every language of the game's since round 139: a perk's states, a share's lock, a locked troop's reason, more names in place of the game's, and the scene's "you". [139]
- The translation's sixth family, in every language of the game's since round 142: "Selected:" and "you have", in `src/BannerlordAccess/Services/LabelWords.cs`. Its account is in `docs/TRANSLATION-FAMILIES.md`. [142]
- The fifth family's two homes, `src/BannerlordAccess/Services/FallbackNames.cs` and `src/BannerlordAccess/Services/StateWords.cs`, stand apart so that each language could come in a commit of its own. Its names in place of the game's belong with those of `src/BannerlordAccess/Services/ShortWords.cs`: one commit folds them together, with the ids unchanged. [139]
- Three words for a row the mod cannot name: "Unnamed choice", "Unnamed item" and "Unnamed option". One word would change English, so it waits for the owner's word. [139]

## Still English

- From round 147: the words of a move and the sentences around them in `src/BannerlordAccess/Services/MoveWords.cs`, such as "Moved", "to the discard pile", "Offered", "Upgraded", "Recruited", "one" and "Nothing moved."; "U unequips it." on a thing you wear; "wounded" and the "of" of a list's size on the party screen; the heading "Chosen" in recruiting. [147]
- From round 148: the combat mode's five sentences in `src/BannerlordAccess/Services/CombatMode.cs`, such as "Combat mode on.". [148]
- From round 149: the console's words in `src/BannerlordAccess/Services/ConsoleWords.cs`; the encyclopedia's kinds inside it, such as "Hero" and "Settlement"; the battle's end, "Press Tab for the results, then Enter to continue." and "You are down. The battle is over."; on the appearance screen "Left and Right change it." and "Left and Right switch the category."; in a trade "None on the other side." and "Move it to your side first, then equip it from your items."; the "of" of a raid's count. [149]
- From round 149 as well: at the edge of an area the seconds, the way back and "Back inside.", in `src/BannerlordAccess/Services/AreaEdgeWords.cs`. The warning itself is the game's, in its language. [149]
- From round 150: the names of the signs in `src/BannerlordAccess/Services/SignWords.cs`, such as "backslash"; in a text field "blank" and "unselected", in `src/BannerlordAccess/Services/CaretWords.cs`. Its "selected" is the rows' word, which is translated. [150]
- Found with the sixth family: in the same lines as its words, "not enough", a recipe's "from", the order panel's "and", "None selected." and "All selected.", and the trade's "price", "cost" and "stock"; in the smithy, "Refined", "Not enough ... and ...", "smelted, N left" with its "none", "Smith:", "stamina", "skill", and "Sort:" with "Sort: none". [142]
- Found with the fifth family: "Skill", "Perk", "Entry", "Troop", "Volunteer", "Clear Selection" and a scene's "someone" where the game gives no name; "at" before a perk's level; in Manage Troops a row's count and health, and "{NAME} cannot be changed."; "This role cannot be changed." and "This formation's type cannot be changed."; a share's hint; the kingdom screen's "Clans" before its list of clans; the order panel's "active". [139]
- From round 158: in the encyclopedia the labels that its pages have no title for, "Mentor", "More friends", "More enemies", "Facts", "More facts", "History", "Upgrades to", "Upgrades from" and a troop's "Skills"; "Digits only." under an amount that is typed, in `src/BannerlordAccess/Services/TypedAmount.cs`; a barter's "to offer", and its four titles, "fiefs", "prisoners", "items" and "other", which the screen has in the game's language (`BarterVM.FiefLbl` and its like). [158]
- From round 158: the words of the map's notices in `src/BannerlordAccess/Services/MapNoticeWords.cs`, such as "Notices", "Put away." and the question before an offer is put away, and "declines the offer" in `src/BannerlordAccess/Services/MapNoticeKinds.cs`. The word "Decision" is the game's, in its language. [158]
- From round 158 as well: on the map "in sight", "out of sight" and "hostile parties", in `src/BannerlordAccess/Services/SightWords.cs`, and "hostile", "yours", "allied", "troops" and "tournament" in a row of the brackets, in `src/BannerlordAccess/Services/MapPlateComposer.cs`; "unknown" for the game's question marks; the hint of a menu that waits; "ready" and "Siege camp ready." in `src/BannerlordAccess/Services/SiegeWords.cs`. [158]
- From rounds 158 and 159: the turn to the map in `src/BannerlordAccess/Services/MenuHint.cs`, such as "Map.", "On the map.", "Time stands still.", "Ctrl plus M turns to the map." and "The map's keys work here already."; and "Not while a menu is open.", "Time stands still in this menu." and "Arriving." in `src/BannerlordAccess/Narration/MapTravelNavigator.cs`. [158, 159, 162]
- From round 159: on a hero's row of the party screen "choose with Left and Right, then U does it.", "could not be opened. Nothing was done." and "did not work.", in `src/BannerlordAccess/Services/HeroCardWords.cs`. The buttons' names and the reasons are the game's. [159]
- From rounds 158 and 159: on a story notice "A story notice is up." in `src/BannerlordAccess/Services/ScreenRefusals.cs`, and what is said of its keys in `src/BannerlordAccess/Services/StoryNoticeWords.cs`, such as "Down goes to", "Enter presses", "No button chosen yet." and "Press Enter to continue." The buttons' names are the game's. [159]
- From round 160: in a child's education the words of its keys, in `src/BannerlordAccess/Narration/EducationScreen.cs`, and "Left for later. Its notice stays on the map."; there and in character creation what F1 adds to the game's words, "Skill points", "Focus points" and "increased", in `src/BannerlordAccess/Services/ChoicesPanelWords.cs`. [160]
- From round 160: "your party is here" in `src/BannerlordAccess/Services/MapTravelComposer.cs`, and at the end of a campaign what is said of the keys, in `src/BannerlordAccess/Narration/KnownScreens.CampaignEnd.cs`. That screen's title, categories, numbers and button are the game's, in its language. [160]
- From round 160: on an offer of marriage "Offer accepted." and "Offer declined.", in `src/BannerlordAccess/Narration/MarriageOfferList.cs`; "Heir" before the list of heirs, in `src/BannerlordAccess/Narration/HeirList.cs`; and what is said of the keys of both, in `src/BannerlordAccess/Narration/KnownScreens.Dynasty.cs`. Titles, labels, names and buttons are the game's, in its language. [160]
- From round 160: the army's panel, its popup's keys and the short list, "Notices or army.", in `src/BannerlordAccess/Services/ArmyPanelWords.cs` and `src/BannerlordAccess/Services/NoticesOrArmyWords.cs`. Labels, names and what the mouse shows are the game's. [160]
- From round 162: "Right opens its saves." on the save screen, in `src/BannerlordAccess/Narration/KnownScreens.Journal.cs`. [162]

## What a language asks for besides

- A line break after a word ends a sentence where a script has capitals to tell it by. Japanese, Chinese and Korean have none, and there two lines of the game's still run together. Japanese breaks a line inside a sentence as well, so the mark would have to be told from the text, not from the break. [149]
- The smithy's line adds a period after a question mark, in `src/BannerlordAccess/Services/WeaponDesignLine.cs`. [132]
- The join of a label and its value turns the game's wide colon into a plain one with no space after it: "食物：12" becomes "食物:12". [132]
- The wide comma "，" ends 4 texts of the game's Simplified Chinese and 8 of its Traditional, v1.5.7. Nothing of the mod's knows it yet. [132]
- The mod's own signs in Japanese: the period the code puts between two sentences, as between a tab's name and "Not narrated yet", is spoken "ピリオド" by NVDA's Japanese at its default level, and "。" would be spoken "マル". The signs inside a text of the language file were mended in round 132: `docs/TRANSLATION-FAMILIES.md`, under the signs. [131, 132]
- The names of keys on a keyboard that is not an English one: a hint names the brackets, Slash and Period, and other signs stand on those keys there. [129]
- The setup program in the language of Windows: it runs without the game and cannot use the game's translation files. [129]

## Tests and tools

- The offline tests could hold each translation to the values its English text names. A first row of a group without {ROW} would lose the row; today only the check against the game's engine finds that. [132]
- `tools/dev/break-on-purpose.py` stops when the console cannot print a test's name, such as a Japanese one on a console of another code page. Started with `python -X utf8` it runs through. [132]
