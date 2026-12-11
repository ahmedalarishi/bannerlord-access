# How the mod's words can be translated

Research for step 5 of `docs/PLAN-2026-12.md`, done in round 129, and the trial it proposed, built in the same round on a branch of its own. It says what the game does, what follows for the mod, what the trial built, and what is still open.

How to read it:

- "Read from the game's code" means the game's own libraries, decompiled, Bannerlord v1.5.7.
- "Tried" means verified on the development machine: the game's two text libraries were loaded into a script by themselves, with small language files made for the trial, and asked directly. No game was running. Nothing of it has been heard in the game.
- "Checked" means run through the game's own engine by `tools/check-translations.ps1`, also on the development machine, also without a game.

## The short answer

- The game's own translation system fits the mod. A module puts files into a folder of a fixed name, and the game finds them by itself.
- A text is written in the code as an id with its English beside it. Every other language comes from a file. A language without a file, and an id without an entry, get the English. So a translation can come one language and one family of sentences at a time, and whatever is not translated yet sounds as it does today.
- English never changes: the game takes it from the code and ignores a file's entry for it.
- The tests cannot run the game's text engine: they load no library of the game. So the sentences go through one seam, with the game's engine behind it in the game and plain English behind it in the tests.
- The work is large. Counted by pattern: 658 texts that read like a sentence, in 77 of the mod's 201 source files, and 59 short pieces that are glued on, such as ", disabled".

## What a player hears today when the game is in another language

- The game's own words arrive in that language: the mod reads them from the screen as the game shows them.
- The mod's own words stayed English: a row's position, "disabled", "heading", every hint, every sentence of a scene.
- So a line was mixed: an option's name in German, then "selector", then its value in German, then "1 of 7".
- Since round 131 the words a row is built from, and the words of an option, are in every language the game has, as the sections below say. So are the words of a tab since round 132, and since round 137 the short words beside a row's own, the names in place of a name the game does not give, and the tutorial's trainers. Since round 139 so are more names in place of the game's, such as "Unnamed item" and a kingdom tab's, and the words of a state, such as a perk's. Every hint and every sentence of a scene is still English, but for the scene's word "you".
- A scan for places where the mod compares a text with an English word found four. All four compare names from the code, not words on the screen. A scan of a pattern, not a proof: it gives no sign that the mod breaks in another language, and none of it was tried in the game.
- Not known: which voice a screen reader uses for such a line, and how it reads English words in another language's voice. That is asked of the owner or tested, never guessed.

## What the game does

Read from the game's code, v1.5.7, unless a point says "tried".

### Languages and their files

- At its start the game goes through every active module, in loading order, and reads each file named `language_data.xml` anywhere under the module's `ModuleData\Languages`. Nothing in the module's own description file is needed for it.
- Such a file names a language by its id and lists that module's text files for it. The ids are the languages' own names: "Deutsch", "Français", "Türkçe". The game ships thirteen: English and twelve more.
- The game's own second and third modules give the id and their files, and nothing else. That is the form to follow.
- A module can add a language the game does not ship: an id nobody has yet, with its name, its language codes, and the word that it is finished. The options screen builds its list of languages from the same list. Tried: such a language was listed and could be chosen. The Harmony module, which the mod needs anyway, does this for four languages.
- For a language with a file but no entry for an id, and for a language with no file at all, the text in the code is used. Tried.
- When two files hold the same id, the one read later wins. That is how a translation module replaces the game's words, and why an id has to be the mod's alone.
- The game picks its first language from the language of Windows, and English where it knows none for it.

### A text and its id

- In the code a text is `{=id}` followed by the English. English is taken from there: for English the game reads no file's entries. Tried: an English file with other words for the same id changed nothing.
- An id is made of letters, digits, underscores and dots. Tried with dots. The game's own ids are eight random characters.
- A text of the game can be reused by its id: the mod writes the game's id with the game's English beside it and gets the game's translation. Tried: the game's "Done" came back as the German word.
- A text object follows a change of language: resolved in English and then in German, it answered in each. Tried. A resolved line does not follow: it must not be kept.
- The language can change while the game runs. When the options screen sets it, the files are read again at once.

### Values, numbers and grammar

- A value has a name in capitals between braces: `{POSITION} of {TOTAL}`. The translator may move the parts. Tried: "12 insgesamt, Nummer 3".
- A text can decide by a value: `{COUNT} {?COUNT>1}days{?}day{\?}`. The game's own texts write plurals this way, each language in its own words. Tried: a translation may hold such a choice where the English has none.
- It knows the six comparisons, and plus, minus, times and divided by. It has no remainder. A language whose plural follows the last digit of a number cannot work it out there: the game's Russian texts abbreviate the word.
- Each language can have functions of its own in its files. For eight of its thirteen languages the game also brings a processor for grammar marks. A line without a brace passes it unchanged.
- A value that was never set is spoken as nothing, with no error. Tried: "3 von ", and nothing after it.
- A fault in a translation stops nothing: the engine's parser only notes it and goes on. Checked, each in a German line. An empty translation, and a choice by a value that is never closed, give an empty line. A stray closing brace stays in the line, where a screen reader would say it. A value asked for a part after a dot, such as `{REASON.X}`, puts the engine's own English error into the line: "ERROR: X variable has not been set before." A brace left open at the end is read as if it were closed.
- A value is itself read as a text. A brace in a value damages it: "A{B" came out as "A". Tried. A name that a player typed can hold one.

### When the language is known

- The game lists the language files before it loads the modules' own code. It sets the language after that, at the end of its start. Until then every text is English.
- The first line the mod speaks, "Bannerlord Access ready.", comes after that point: the game calls the modules for it only once its start has run through. So nothing the mod says today comes too early.

## A trap

Tried. A module that is loaded after the game's own, and gives a language's name again in its `language_data.xml` without naming the grammar processor too, takes that language's processor away, for the whole game. With German the processor was gone. With the id alone it stayed.

The Harmony module gives the name, and does no harm only because it is loaded before the game's own module. The mod is loaded last. So the mod gives the id alone, and a test holds it to that.

## What follows for the mod

A proposal. What the owner has ruled on it stands in `docs/DECISIONS.md`.

1. The mod follows the language of the game's texts, asked anew for every sentence. Its words then match the words they stand beside.
2. Its files lie in its own module folder under `ModuleData\Languages`, one folder for each language, declared with the id alone.
3. An id begins with the mod's name and says what the text is for. It never changes once a release has carried it. A text whose meaning changes gets a new id.
4. The English stays in the code, beside its id, as the one source. A file with every id and its English is made from the code for translators, and a test holds that file to the code.
5. An English text holds named values and nothing else: no choice by a value, no function. What depends on a number is chosen in the code, between two texts, and the number goes into both as a value. A translator can then decide by it in their own language.
6. One seam. A sentence is an id, its English and its named values. In the tests, and for English in the game, the mod's own few lines put the values into the English, so English is spoken exactly as today. For every other language the game's engine does it.
7. In the game the seam protects the line. A brace in a value is kept from the engine. An answer that is empty, that is the engine's own error text, or that holds a fault the engine went past, is replaced by the English, with a line in the log.
8. A row keeps the mod's order in every language: the distinguishing word first. Its pieces are translated one by one, and the position is one text of its own.
9. Guards, each seen failing first: every id is unique and has the mod's prefix; an id that was released is still there; every value a translation names exists in its English; every brace closes; a declaration holds the id alone.
10. One check outside the tests, on a machine with the game: every text and every translation is run through the game's own engine, as in this research, and the English has to come out as the mod's own lines make it. What agrees with itself is not thereby right.
11. The setup program runs without the game and can use none of this. Its texts follow Windows, by a way of their own, later.

## The size of the work

Counted by the pattern of `tests/BannerlordAccess.Tests/Repository/GameFacingText.cs`, over all of the mod's code. A count of a pattern, not a proof: some of what it finds is written to the log and never spoken.

- 658 texts that read like a sentence, in 77 of 201 source files: 452 under `src/BannerlordAccess/Narration`, 96 under `src/BannerlordAccess/Services`, 61 under `src/BannerlordAccess/Audio`, 30 under `src/BannerlordAccess/Hooks`, and 19 elsewhere.
- 74 of them have a hole for a value.
- 59 short pieces that are glued to a line, 50 of them different: ", disabled", ", heading", ", selected", " of ".
- The setup program: 95 texts in 9 files.

Step 6 of the plan is done: round 135 moved the scene's sentences into pure builders under `src/BannerlordAccess/Services`, each with its tests, and round 136 merged them into `main`. Where they stand, and how a family takes them on:

- They are plain English, constants and lines put together, such as `src/BannerlordAccess/Services/PlayerBodyWords.cs` and `src/BannerlordAccess/Services/CameraViewWords.cs`. None is a text of the mod's own yet, so every language hears them in English.
- A family takes them on in their builder, as round 137 took on the trainers' names in theirs: each line becomes a text of the mod's own, its English word for word beside its id, said through `src/BannerlordAccess/Services/Words.cs`.
- A constant that a caller or a test names becomes a method then: a text is said anew each time, in the language of that moment.
- The builders stand in Services, beside the words a row is built from and the short words of round 137, so they can take those words instead of writing their own. The scene names the player "you" in a seat, as the short words do in a row: since round 139 it takes that word from them.
- Then, as for every family: the guard of one home learns the builder's forms, each language comes in a commit of its own, and the guard of every word of a family lists the builder once every language has it.

## A trial

Built in round 129 on a branch of its own. It was tried in the game in round 130, and by the owner's word `main` carries it since. One small family: the words a row is built from, heard on every screen.

- The seam: `src/BannerlordAccess/Abstractions/ITextLanguage.cs`, with the game's engine behind it in `src/BannerlordAccess/Abstractions/Adapters/GameTextLanguage.cs`. The rules of points 6 and 7 are `src/BannerlordAccess/Services/Translator.cs`. The mod's words are said from `src/BannerlordAccess/Services/Words.cs`, which the mod's start hands the game's engine; until then, and in the tests, it speaks English.
- The words: nine texts in `src/BannerlordAccess/Services/RowWords.cs`, which stood under `Narration` until round 137. A row's place, "3 of 7"; "disabled", alone and with the game's reason; "heading"; "submenu"; "selected"; "Unnamed choice"; "Menu is empty"; "Nothing focused". The comma between a row's parts stays the mod's, so a row keeps its order in every language.
- One language file, German: `_Module/ModuleData/Languages/DE/strings.xml`, with its declaration beside it. The deploy and the package carry the folder. Its words are the assistant's; a native speaker checks them before a release carries them.
- The guards of point 9, each seen failing first, but one: an id that a release carried is still there. No release has carried an id yet. Another guard holds that no screen glues one of these words itself; it found two places that a search had missed.
- Tests that hear rows in German: a list, the options screen, a chosen row, the campaign start screen, and English again after it. They set the one language of the whole mod, so they run alone, after the others, and a guard holds that.
- Not in the trial: the file for translators of point 4; ", locked", ", you", and the kinds of an option, such as "toggle" and "on"; the places of tabs; every sentence of a scene. In the game "selector" stayed English beside the German, as this says. The kinds of an option came next, below. ", locked" and ", you" came with the fourth family, in round 137.

To hear it, the game's language is set to Deutsch. Every row then ends in German words, and everything else the mod says is as before. In English every line is as it was: the tests hold that.

## The second family: the words of an option

Built in round 131, the same way as the trial: through the same seam, with the same guards, into the same German file. Not heard in the game yet.

- The home: eight texts in `src/BannerlordAccess/Narration/OptionWords.cs`. What kind of option a row is, whether a switch is on, and the group that a group's first row opens.
- Who takes them from there: the game's options screen, the campaign start screen, and the checkboxes of the event log, of the clan screen's panels and of the smithy. Before, 15 lines in 5 files wrote them by hand. The guard of one home now holds both families, each declared with the forms its words take.
- The German, and where each word came from. Each word is plain German, by the rules above. Where a German screen reader names the same control, its word was read from the German catalog of NVDA 2026.3.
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
- Each folder has the game's name for it, and each declaration names the language by the game's id alone: so a language keeps the game's grammar processor where it has one, as the trap above says.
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
- Who takes them from there: the options screen's tab line, the kingdom screen and the smithy. A tab's place, such as "2 of 5", is a row's place from `RowWords`, after the mod's own comma, so the game's name for the tab comes first in every language. The appearance screen takes its tabs' places from there too.
- The word for a tab is the game's own in all 12 languages: the question the appearance screen asks before it resets a tab names one. Read from the game's files, v1.5.7.
- "Not narrated yet" is a plain phrase in each language; several take NVDA's word for unavailable, or for reading aloud. Each language's commit says where its words came from.
- What a native speaker should look at first: where the game's word for a tab is not NVDA's, in Italian, Portuguese and both Chinese; the name before the word "tab", as with a group, which is unusual in the Romance languages, Polish and Russian; and every "Not narrated yet".
- A subagent did the work in a scratch copy, tests first: 35 new tests, each seen failing first, and 37 breaks on purpose, all caught. The check against the game's engine below takes every text in every language.

## The signs

- The sign between a group's name and its first row now stands in the language file, with the words: "{GROUP} group. {ROW}". The code added the period before. In English nothing changed.
- In Japanese, the period after a group's name and the colon before a reason are now "、". NVDA's Japanese keeps "、" silent where a word follows, and says the period "ピリオド" and the colon "コロン" at its default level. Read from NVDA's files, version 2026.3: never heard.
- A guard holds every Japanese text of the mod's to the signs NVDA's Japanese says aloud at that level. Its list was read from NVDA's symbol file, merged with the English one as NVDA merges them.
- Every other language keeps the period and its colon: NVDA says neither there at its default level.
- Still spoken in Japanese: the period the mod's code puts between two sentences, as between a tab's name and "Not narrated yet". It is no text of a language file. `docs/BACKLOG.md` has it.

## The game's own marks

- Built in round 132. The game's Japanese and Chinese end a sentence in "。", and write the exclamation mark, the question mark and the colon wide: "！", "？" and "：". The rule that knows them has one home, `src/BannerlordAccess/Services/SentenceMarks.cs`: "。" is a full stop like the period, and each wide mark is what its plain one is.
- Counted in the game's files, v1.5.7, in its own six modules: of 21290 Japanese texts, 8015 end in "。", 328 in "！", 564 in "？" and 78 in "："; the two Chinese are alike. No text ends in a wide period or a wide semicolon, so those are no marks here. Korean writes the plain marks.
- Every place that takes a period off a game's text before it goes on, or asks whether a text ends a sentence, asks that rule now: a row's reason before its place, sentences joined, the screens and the sentence builders, the journal and the smithy. An incident's choice of outcomes keeps the game's wide colon and adds no second one. What English players hear is unchanged.
- Left as they are, on purpose: the place that takes off a period the mod itself put after its own English, and the join of a label and its value, which turns the wide colon into the plain one.
- A subagent did the work in a scratch copy, tests first: 71 new tests, each seen failing first, and 35 breaks on purpose, all caught again once the work was on `main`. Its counts were made again from the game's files and agree.
- Not heard yet: how NVDA says the mod's plain period and colon after Japanese or Chinese text. What the work found on the way is in `docs/BACKLOG.md`.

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
- 37 breaks on purpose, in a second scratch copy. 34 were caught by a test at once. One, the trainers' table made before their words, was refused by the compiler. One, a list's row that cannot be read said as an empty line, passed every test: a test was added, and it catches it now. One broke no rule: a grammar mark in a Polish word, which the game's engine reads; the check below gave the word without it.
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
  - The character sheet's heading "Character", and "at" before a perk's level. Manage Troops' count, health and "{NAME} cannot be changed.". "This role cannot be changed." and "This formation's type cannot be changed.". The share's hint and its other sentences. The kingdom's "Clans" before its clans. The battle's order panel's "active".

## The check against the game's engine

Point 10, built with the trial: `tools/check-translations.ps1`. The tests load no library of the game, so they hold the files to their rules and run the translator over a fake engine. The check runs the real one, on a machine with the game.

- It builds the mod, and loads the game's two text libraries and the mod's library into a process of its own. No game runs, and nothing in the game's folder changes.
- It hands the game's loader the folder of the game's Native module and the mod's module folder, as the game does at its start, before any module's code is loaded. Read from the game's code, v1.5.7.
- In English and in each language the module declares, it says every text of the mod's through the mod's own translator and its adapter: once with every value a number of its own, once with every value a text of its own that holds a brace.
- A finding is what a player would hear wrongly: a line the engine could not give or gave with a fault, a value missing from the line, an untranslated text that is not the English, a translated id the code does not have, a language the game does not take. In English it also holds the engine's reading of each text to the mod's own line.
- It found every fault planted in a copy of the German file that a player would hear, and a language the game does not know. The faults the engine reads as if they were right, such as a brace left open at the end, are the tests' to find. The repository's own files give no finding.
- `-ModuleDir` points it at a copy of the files, for a translator. `-Lines` prints every line said.

## What the research could not settle

- What a screen reader does with a line in two languages, and with a language its voice does not speak.
- The names of keys. The mod reads a key by its place on the keyboard, and a hint names it as an English keyboard labels it: the brackets, Slash, Period. On another keyboard other signs stand there. What a hint should say then is more than a question of translation.
- Numbers with a decimal point. The mod writes them the English way in every language.
- Whether translators of the game's modules take readable ids as gladly as random ones.
- A language written from right to left. Speech does not care; whether the game's own screens show it was not looked at.
