# The translation's families

The families of the mod's words that came after the trial, in the order they were built, with the other languages, the signs and the game's own marks. They say where each family's words live and who takes them, where each word came from in each language, what a native speaker should look at first, and how it was proven.

How the mod's words are translated, the trial, the size of the work and the check against the game's engine stand in `docs/TRANSLATION.md`. A new family follows the rules there, and its account is added here, after the last one.

## The second family: the words of an option

Built in round 131, the same way as the trial: through the same seam, with the same guards, into the same German file. Not heard in the game yet.

- The home: eight texts in `src/BannerlordAccess/Narration/OptionWords.cs`. What kind of option a row is, whether a switch is on, and the group that a group's first row opens.
- Who takes them from there: the game's options screen, the campaign start screen, and the checkboxes of the event log, of the clan screen's panels and of the smithy. Before, 15 lines in 5 files wrote them by hand. The guard of one home now holds both families, each declared with the forms its words take.
- The German, and where each word came from. Each word is plain German, by the rules in `docs/TRANSLATION.md`. Where a German screen reader names the same control, its word was read from the German catalog of NVDA 2026.3.
  - "toggle": "Umschalter", NVDA's word for a toggle button. NVDA says "Schalter" for a button, so a switch gets the word that tells the two apart.
  - "slider": "Schieberegler", the common word. NVDA shortens it to "Schieber".
  - "selector": "Auswahl", plain German. The trial gives the same word to "Unnamed choice", "Unbenannte Auswahl".
  - "button": "Schaltfläche", the plain word for a button on a screen.
  - "number": "Zahl", plain German.
  - "on" and "off": "ein" and "aus", as a switch is marked. NVDA's own are longer: "eingeschaltet" and "ausgeschaltet".
  - "{GROUP} group": "{GROUP} Gruppe". The group's name first, as in the mod's English and as NVDA says a grouping.
- The game's own German, read afterwards in round 131 from its files, v1.5.7. Of the eight English words, the game has its own German for two, and none for "On", "Slider", "Selector", "Button", "Number" or "Group".
  - "Off" is "Aus", on a multiplayer option. It agrees with the mod's "aus".
  - "Toggle" is "Umschalten", a verb. In English it names a set of battle orders, `str_order_set_name.Toggle`. The mod's word names a kind of control, so it stays the noun "Umschalter".
  - Beside them, the game's "Enabled" is "Eingeschaltet", and its "Disabled" is "Deaktiviert".
- Tests that hear options in German: every kind on the options screen and its group, a switch read and changed, the whole way to the speech, the campaign start screen, the event log's checkbox, and English again after it. A broken German line gives the English word, with one line in the log. A missing one gives the English word too, without a log line: the game's engine gives the English then, which is a whole line. So a guard holds that the German file has every word of each family it took on.
- Not in this family. The mod's own options screen words its switches "on" and "off" in its own table, beside names of its own in English. The campaign start screen's other words: "Unnamed option", "Not available right now.", "Space picks a random seed.".

## The other languages

Built in round 131, at the owner's request: both families in every other language the game has. Not heard in the game yet.

- Eleven languages, each in a commit of its own: French, Italian, Spanish (Latin America), Portuguese (Brazil), Polish, Russian, Turkish, Chinese in its simplified and its traditional script, Japanese and Korean. With German, the 12 languages of the game's own, v1.5.7.
- Each folder has the game's name for it, and each declaration names the language by the game's id alone: so a language keeps the game's grammar processor where it has one, as the trap in `docs/TRANSLATION.md` says.
- Four subagents did the work, each in a scratch copy with no remote, tests first: each language failed the guard of every word before its 17 words went in.
- Where each word came from, in this order: the game's own word for the same use; else the word in NVDA 2026.3's catalog for that language; else a plain word. Every language has the same four plain words: "Unnamed choice", "Menu is empty", "selector" and "number". Each commit's message says how many came from each source.
- The game's own words, read from its files, v1.5.7. It has none for 12 of the 17, such as "slider" or "heading". It has "Disabled", also as the reason a campaign option cannot be changed, and "Off", the zero of a multiplayer option's number. Its "Toggle" names a set of battle orders, and its one count like "3 of 7" is a download's progress: other uses, not taken.
- Where a language leaves that order, and why:
  - "disabled": in French, Italian and Portuguese the game's word is also the word for "off", so a row could say one word twice. They take NVDA's word for a control that cannot be used: "non disponible", "non disponibile", "indisponível". Polish, Russian and Turkish too, where the game's word means "turned off". Spanish, the two Chinese, Japanese and Korean keep the game's.
  - "off": Turkish, Japanese and the two Chinese take the game's word. The others take NVDA's: in Polish and Russian the game's is an abbreviation with a period, "Wył." and "Откл."; the game's Korean reads "떠남", leaving; in Italian, Spanish and Portuguese it fits only a number, "Disattiva", "No" and "Sem". In French the two are one word.
  - "submenu" in the traditional script is NVDA's word for Hong Kong, "子選單", built on the game's word for a menu. NVDA's word for Taiwan is "子功能表".
- A native speaker checks each language before a release carries it, as for German. What the work left in doubt for one:
  - The place. In Chinese and Korean NVDA's own form puts the total first, such as "{TOTAL} 之 {POSITION}". Japanese has "{POSITION}の{TOTAL}", which NVDA's other Japanese counts turn around. Turkish "bölü" means "divided by".
  - Long words: Italian "cursore d'avanzamento", French "potentiomètre", Spanish "control deslizante", Japanese "トグルボタン", Korean "초점이 맞춰진 객체 없음".
  - Words that sound close: Spanish "deshabilitado" and "desactivado"; Korean "선택기" and "선택지".
  - A group's name comes first, as NVDA says a grouping and as the German does, where French, Italian, Spanish, Portuguese, Polish and Russian put the noun first.
- What NVDA does with the mod's own signs, read from its files, 2026.3, never heard. In Japanese, at NVDA's default level, "some", a period that ends a sentence is spoken "ピリオド", a colon "コロン" and "。" "マル": so the period after a group's name and the colon before a reason would be spoken, and the comma between a row's parts would not. In Chinese and Korean none of these is spoken at that level. Round 132 took both out of the Japanese file: below, under the signs.
- The game's Japanese and Chinese end a sentence in "。". Counted in the game's files, v1.5.7: of the 21290 Japanese texts in the game's own six modules, 8015 end in "。" and 3 in "."; the two Chinese are alike. In round 131 a search found 16 places where the mod took a period off the end of a text before it went on, as off a reason before a row's place, and none took off a "。". Round 132 mended them: below, under the game's own marks.

## The third family: the words of a tab

Built in round 132, in all 12 languages at once, the same way as the two before it. Not heard in the game yet.

- The home: two texts in `src/BannerlordAccess/Narration/TabWords.cs`. That a tab is one, "{TAB} tab", and that the mod does not read its rows yet, "Not narrated yet".
- Who takes them from there: the options screen's tab line, the kingdom screen, the smithy and, since round 146, the mod's own options screen, whose tabs have English names. A tab's place, such as "2 of 5", is a row's place from `RowWords`, after the mod's own comma, so the game's name for the tab comes first in every language. The appearance screen takes its tabs' places from there too.
- The word for a tab is the game's own in all 12 languages: the question the appearance screen asks before it resets a tab names one. Read from the game's files, v1.5.7.
- "Not narrated yet" is a plain phrase in each language; several take NVDA's word for unavailable, or for reading aloud. Each language's commit says where its words came from.
- What a native speaker should look at first: where the game's word for a tab is not NVDA's, in Italian, Portuguese and both Chinese; the name before the word "tab", as with a group, which is unusual in the Romance languages, Polish and Russian; and every "Not narrated yet".
- A subagent did the work in a scratch copy, tests first: 35 new tests, each seen failing first, and 37 breaks on purpose, all caught. The check against the game's engine in `docs/TRANSLATION.md` takes every text in every language.

## The signs

- The sign between a group's name and its first row now stands in the language file, with the words: "{GROUP} group. {ROW}". The code added the period before. In English nothing changed.
- In Japanese, the period after a group's name and the colon before a reason are now "、". NVDA's Japanese keeps "、" silent where a word follows, and says the period "ピリオド" and the colon "コロン" at its default level. Read from NVDA's files, version 2026.3: never heard.
- A guard holds every Japanese text of the mod's to the signs NVDA's Japanese says aloud at that level. Its list was read from NVDA's symbol file, merged with the English one as NVDA merges them.
- Every other language keeps the period and its colon: NVDA says neither there at its default level.
- Still spoken in Japanese: the period the mod's code puts between two sentences, as between a tab's name and "Not narrated yet". It is no text of a language file. `docs/BACKLOG-LANGUAGES.md` has it.

## The game's own marks

- Built in round 132. The game's Japanese and Chinese end a sentence in "。", and write the exclamation mark, the question mark and the colon wide: "！", "？" and "：". The rule that knows them has one home, `src/BannerlordAccess/Services/SentenceMarks.cs`: "。" is a full stop like the period, and each wide mark is what its plain one is.
- Counted in the game's files, v1.5.7, in its own six modules: of 21290 Japanese texts, 8015 end in "。", 328 in "！", 564 in "？" and 78 in "："; the two Chinese are alike. No text ends in a wide period or a wide semicolon, so those are no marks here. Korean writes the plain marks.
- Every place that takes a period off a game's text before it goes on, or asks whether a text ends a sentence, asks that rule now: a row's reason before its place, sentences joined, the screens and the sentence builders, the journal and the smithy. An incident's choice of outcomes keeps the game's wide colon and adds no second one. What English players hear is unchanged.
- Left as they are, on purpose: the place that takes off a period the mod itself put after its own English, and the join of a label and its value, which turns the wide colon into the plain one.
- A subagent did the work in a scratch copy, tests first: 71 new tests, each seen failing first, and 35 breaks on purpose, all caught again once the work was on `main`. Its counts were made again from the game's files and agree.
- Not heard yet: how NVDA says the mod's plain period and colon after Japanese or Chinese text. What the work found on the way is in `docs/BACKLOG-LANGUAGES.md`.

## The fourth family: short words, and names in place of the game's

Built in round 137, in all 12 languages at once, the same way as the families before it. Not heard in the game yet.

- Two homes, each held by the guard of one home:
  - `src/BannerlordAccess/Services/ShortWords.cs`, six texts. After a row's own words: "locked" and "unlocked", where a screen shows a lock, and "you", where it marks the player's own row. In place of a name the game does not give: "Category", "Unknown" and "Unnamed".
  - `src/BannerlordAccess/Services/PersonNames.cs`, five texts: the tutorial's trainers, from "Melee trainer" to "Veteran trainer".
- Why the trainers have a home of their own. They are names of people, read wherever the mod names a person of a scene: in the bracket lists, and in "Reached". They are no word of a row. Their home since round 134 holds each beside the game's character id it names, so another person the game names alike stays one declaration.
- Who takes the short words: the order of battle, a locked share and the player's hero; the tournament, the player's fighter; the smithy, a piece not yet unlocked and a weapon locked against smelting; the character sheet, a perk not yet earned; the appearance screen and the options screen, a tab they cannot name; and a list of the game's read by a declaration, a row without a name. Before, 12 lines in 8 files wrote them by hand.
- "selected" was a word of the row already. 20 lines in 9 files glued it by hand: 16 as a string of its own, as the backlog counted, and 4 after a value, a form the guard did not search. They take it from `RowWords` now, and the guard searches both forms.
- `RowWords` moved from Narration to Services: two sentence builders there glue "selected" too, a square of a board game and the line of a design's changed use, and a folder uses only the folders before it.
- The kingdom screen's category row had "Category" for a line that is never missing. That word is gone, not translated.

### Where the words came from

- The game's own, v1.5.7:
  - "locked": as the smelt tab's question says a weapon is locked in the inventory, and as a multiplayer class is locked for balance.
  - "you": the game's word for the player where it names a party's most skilled member, and the player is that member. Read from the game's code.
  - "Category" and "Unknown".
  - The five trainers are built from the game's word for a trainer in the tutorial's objectives, as in "Go to trainer", and from its names of the trainings. The rookie and the veteran are the objectives' own words.
- NVDA 2026.3's, where the game has none for the use: "unlocked", and "Unnamed", NVDA's word for unlabeled.
- None is plain. Ten languages take 9 words from the game and 2 from NVDA; Polish and Japanese take 8 and 3. Each language's commit says which word came from where.
- Where a language leaves that order, and why:
  - Japanese "locked" is NVDA's "ロック": the game's is a whole predicate, "ロックされています", long for the end of a row.
  - Polish "Unknown" is NVDA's "Nieznane": the game's is an abbreviation with a period, "Niezn.", as "Wył." was in round 131.
  - In Italian the smelt tab says a locked weapon is "protetto", protected, which would not fit a perk not yet earned. The word is the game's "bloccato" of a class locked for balance.
- "unlocked" in Italian, Polish and Turkish is NVDA's word for a mouse button unlocked, the pair of the word for locked. NVDA's word for unlocked alone is feminine in Italian, neuter in Polish, and "opened" in Turkish.
- A word with a gender takes the form the file's "selected" has: the masculine, and in Russian the neuter.

### What a native speaker should look at first

- "you" after a name: the game's own pronoun, the one the game addresses the player with, such as "Ihr" in German and "당신" in Korean.
- "locked" is one word for two uses, as in English: a thing not yet in reach, and a lock the player set.
- The trainers that were built rather than read: melee, ranged and mounted. And where a name puts the word for a trainer first, as in French, Italian, Spanish, Portuguese, Polish and Russian.
- "Unnamed" is NVDA's word for unlabeled, where "Unnamed choice" took a plain one in round 131. In German that gives "Unbeschriftet" beside "Unbenannte Auswahl".

### How it was proven

- 11 tests in German hear the words through the smithy's Smelt tab, the options screen, a list of the game's and the trainers' names, and English again after. Each failed first, with the English word where the German one belongs.
- 2 new tests hold the English of the options screen's "Unknown" and "Unnamed" tabs, which no test heard before.
- The guard of every word of a family holds both homes. It named all eleven words in each of the twelve languages before the first language went in.
- 37 breaks on purpose, in a second scratch copy. 34 were caught by a test at once. One, the trainers' table made before their words, was refused by the compiler. One, a list's row that cannot be read said as an empty line, passed every test: a test was added, and it catches it now. One broke no rule: a grammar mark in a Polish word, which the game's engine reads; the check in `docs/TRANSLATION.md` gave the word without it.
- A subagent did the work in a scratch copy, tests first.

### Not in this family

Found on the way, for a later family: "Unnamed item", a row past a list's end, in 9 places; "Unnamed option"; "Character", a person without a name; a perk's four other states; the two sentences of a share's lock, "Locked." and "Unlocked."; a campaign option's reason "locked, cannot be changed"; the counts "you have"; "Selected:" before the smithy's chosen weapon; and the kingdom screen's English names for a tab the game does not name. The fifth family took them on in round 139, but for "you have" and "Selected:", as its section says.

## The fifth family: names where the game gives none, and the words of a state

Built in round 139, in all 12 languages at once, the same way as the families before it. Not heard in the game yet.

- Two homes, each held by the guard of one home:
  - `src/BannerlordAccess/Services/FallbackNames.cs`, eight names the mod says where the game gives none: "Unnamed item", a row asked for past a list's end; "Unnamed option", the same on the campaign start screen; "Character", a person without a name; and the kingdom screen's five tabs, "Clans" to "Diplomacy", where the mod cannot read a tab's label.
  - `src/BannerlordAccess/Services/StateWords.cs`, seven words of a state a screen shows by its look. A perk's four states beside "locked": "ready to choose", "active", "not chosen" and "choose the earlier perk first". What Space did on a share of the order of battle: "Locked. It keeps its value while other shares move." and "Unlocked.". And why a locked row of Manage Troops cannot be changed: "locked, cannot be changed". The fourth family's list called that one a campaign option's reason.
- Why new homes: the guard of every word of a family names a home whole, once every language has it, and each language comes in a commit of its own. A later round can move the words into the short words' home, and "Character" into the trainers', in one commit: the ids stay.
- Who takes them: 9 lines in 7 files that wrote "Unnamed item" by hand, on the appearance screen, the character sheet, the encyclopedia, the journal, the party screen, the recruitment and the panels' rows; the campaign start screen; every name of a person the mod says; the kingdom's tab line; the character sheet's perks; the order of battle; and Manage Troops.
- The scene's "you", on the player's own seat and where someone follows, leads or joins the player, is the short word of round 137 now, said anew each time. The sentence around it stays English: "Stuhl, occupied by Ihr".

### Where the words came from

- The game's own, v1.5.7: "Character", as its concept of the people of its world names them; the five tabs, its own labels; "ready to choose", the tutorial's word for a perk the player can choose, "available"; "active", the perk tooltip's word for a chosen perk. Italian's tutorial has no such word for "available": its word is the character sheet's, on the perks to unlock.
- NVDA 2026.3's: "not chosen", its "not selected"; "Unlocked.", its "unlocked", which the files have since round 137, as a sentence.
- Plain, built from the files' and the game's words: "Unnamed item", in the form of "Unnamed choice", with NVDA's word for an item; "Unnamed option", with the game's word for an option of a campaign's start; "choose the earlier perk first", with the game's "Select previous group"; the share's lock, with the file's "locked" and the game's word for a troop's share where its lock's tooltip has one; "locked, cannot be changed", with the game's words for a campaign option that cannot be changed later.
- Eleven languages take 8 words from the game, 2 from NVDA and 5 plain; Polish 7, 2 and 6. Each language's commit says which came from where.
- Where a language leaves that order:
  - Polish "active" is plain, "aktywny": the game's is "Aktywn.", an abbreviation, as "Wył." and "Niezn." were, and NVDA has none.
  - Russian "Fiefs" is "Владения", written out: the game's tab says "Влад.", its sentences the whole word.
  - Spanish "active" is "activo", the masculine of the game's "Activa", as round 137 took "Desconocido", and "bloqueado" stands beside it.
- Japanese has no period, colon or "。": "、" joins the share's two sentences. A word with a gender takes the form of the file's "selected": the masculine, in Russian the neuter.

### What a native speaker should look at first

- The scene's "you" inside an English sentence: the game's own pronoun, in the form a name takes alone.
- The plain sentences: the share's lock, "choose the earlier perk first", and "locked, cannot be changed".
- "ready to choose" as the game's "available", and "not chosen" as NVDA's "not selected".
- "Unnamed option" in the same words as "Unnamed choice": Spanish, Portuguese, Polish, Turkish and both Chinese.

### How it was proven

- 13 more tests hold the English: 8 ask for a row past a list's end where no test did, one hears each state of a perk, and a tab without the game's label is one case for each tab now. They pass before and after.
- The guard of one home learned the new forms, with 26 more cases. Before the screens took the words from their homes, it named every line that wrote them by hand.
- 15 tests in German hear each word where a player hears it, the scene's "you" among them, and English again after. 13 failed first, with the English word. The other two hear "Clans", the same in German, and the scene in English again.
- The guard of every word of a family holds both homes. Before any language had the family, it named all 15 words in each of the 12 languages, 180 in all; with eleven in, the 15 of Korean alone.
- 86 breaks on purpose, in a second scratch copy. 84 were caught at once. Two took a form out of the guard of one home whose only case another form also held: a case of its own now holds each.
- `tools/check-translations.ps1`: every text in every language, no finding, and each new line as its file has it.
- A subagent did the work in a scratch copy, tests first.

### Not in this family

- Left out on purpose: "Selected:" and the counts "you have". Both stand in the smithy's code, which round 139 cuts on a branch of its own; "you have" also in the trade's list, and "Selected:" in the battle's order panel. Each gets one home later, in one go.
- Found on the way, for a later family:
  - Three words for a row the mod cannot name: "Unnamed choice", "Unnamed item" and "Unnamed option". One word would change English: the owner's word first.
  - English names where the game gives none: "Skill", "Perk", "Entry", "Troop", "Volunteer", "Clear Selection", and "someone" in a scene.
  - "At" before a perk's level. The character sheet's heading "Character", which stood here, is the game's own word since round 158. Manage Troops' count, health and "{NAME} cannot be changed.". "This role cannot be changed." and "This formation's type cannot be changed.". The share's hint and its other sentences. The kingdom's "Clans" before its clans. The battle's order panel's "active".

## The sixth family: "Selected:" and "you have"

Built in round 142, in all 12 languages at once, the same way as the families before it. Not heard in the game yet.

- The home: `src/BannerlordAccess/Services/LabelWords.cs`, two texts of the mod's own that say what a value of the game's is. "Selected: {SELECTION}" before what the game holds as chosen, and "you have {COUNT}" before the player's own count of a thing. Each text holds its value, so a language puts the value where it wants it: Korean puts the count first.
- Why a new home: the guard of every word of a family names a home whole, once every language has it, and each language comes in a commit of its own. A later round can move the two into another home in one commit: the ids stay.
- Who takes them: 6 lines in 3 files that wrote them by hand. "Selected:" on the smithy's Smelt tab and Refine tab, whose line the smith's choice on the Refine tab says too, and in the battle's order panel, after its cards. "you have" on a weapon of the Smelt tab, which the big button's row says too, after a material a recipe is short of, and on an item of the player's side of the trade.
- The count goes in as the number the game gives, so that a translation can decide by it. The trade's count and a material's were read as text before. The game's own are numbers, and it lists all nine materials, with 0 where the player has none. Read from the game's code, v1.5.7. English is the same.

### Where the words came from

- The game's own, v1.5.7:
  - "Selected:", where its texts for these screens have the word: the smithy's "No item selected." on the Smelt and Refine tabs, and the order panel's "All formations are selected!".
  - "you have": the party screen's hint of what an upgrade needs, "(You have {CURRENT_EXP_AMOUNT})", without its brackets. Russian takes "у вас" from the troop that asks for more relation, "У вас: {REL1}.": the hint's Russian says "в наличии", in stock, which the trader's side of the trade says already.
- NVDA 2026.3's: "Selected:" in Spanish and Korean, where the game has the word only as a verb inside a sentence. It is the file's row word in both.
- Plain, built from the game's words: "you have" in Turkish, "sende {COUNT} var", from the game's "(Sende Hiç Yok)", you have none; and in Japanese, "所持数 {COUNT}", from the game's word for what one holds, as in "所持デナール". In both the upgrade hint speaks of experience alone, and NVDA has no word for it.
- Eight languages take both words from the game. Spanish and Korean take one from the game and one from NVDA, Turkish and Japanese one from the game and one plain. Each language's commit says which came from where.
- Where "Selected:" is not the file's row word: Polish "Wybrano:" and Russian "Выбрано:" are the game's, where the row word is NVDA's, "zaznaczony" and "выделено". Japanese "選択済み、" is the game's, from the order panel's "全ての編隊を選択済みです！": the row word, NVDA's "選択", would sound before a value as the game's button "選択", Select.
- A word with a gender takes the masculine, as the file's "selected" does; Russian the neuter. The Polish has no gender. Japanese has no colon, "、" as in "無効、{REASON}". French writes a space before its colon and the two Chinese their wide colon, as the file's reason does.

### What a native speaker should look at first

- "Selected:" as a label before a value that can be a weapon, a recipe or formations, in the masculine: French, Italian, Spanish and Portuguese.
- Polish, Russian and Japanese, where the label is not the row word.
- The two plain words: Turkish "sende {COUNT} var" and Japanese "所持数 {COUNT}". And Russian "у вас" rather than the upgrade hint's "в наличии".
- The English words beside them on the same line, as in "Ausgewählt: 1 and 3." and "not enough Wrought Iron, Ihr habt 1".

### How it was proven

- The guard of one home learned the home's three forms, with 8 more cases: "Selected:" where a string begins with it, and "you have" before a value or where a string begins with it. Two of its cases held the old smithy lines as not named; they are named now. Before the forms, the 5 cases to be named failed; before the screens took the words from the home, it named the 6 lines in 3 files.
- Every place was held in English by a test already. They pass before and after.
- 7 tests in German hear each word where a player hears it, and an eighth hears English again after, with nothing in the log. All 8 failed first, with the English word where the German one belongs.
- The guard of every word of a family holds the home. Before any language had the family, it named both words in each of the 12 languages, 24 in all; with eleven in, the 2 of Korean.
- 28 breaks on purpose, in a second scratch copy, all caught at once. Each place in English written so that the guard of one home cannot see it, which a German test catches; each place written by hand, which the guard catches; each of the guard's three forms taken out alone; a word kept from its first call; a count misread; a word left out of a file or left in English; a Japanese colon; a value renamed; and a test class taken out of the collection that keeps a language alone.
- `tools/check-translations.ps1`: every text in every language, 47 of 47, no finding, and each new line as its file has it.
- A subagent did the work in a scratch copy, tests first.

### Not in this family

- The other English words of the same lines stay English: "not enough" before a short material; "from" in a recipe; the order panel's "and", "None selected." and "All selected."; the trade's "price", "cost" and "stock". The period after the order panel's selection stays the code's. By NVDA's files, its Japanese says such a period aloud, never heard: `docs/BACKLOG-LANGUAGES.md` has the code's periods.
- Other sentences that begin alike: the order of battle's "Selected heroes:", and the board game's "Selected" before a square, a verb there. The trade's "You have none to give back." and "None on the other side.".
- Found on the way, for a later family: the smithy's outcomes, "Refined", "Not enough" with its "and", and "smelted, 2 left" with its "none"; "Smith:", "stamina", "skill" and "Sort:".
