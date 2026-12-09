# How the mod's words can be translated

Research for step 5 of `docs/PLAN-2026-12.md`, done in round 129. Nothing here is built. It says what the game does, what follows for the mod, and what is still open.

How to read it:

- "Read from the game's code" means the game's own libraries, decompiled, Bannerlord v1.5.7.
- "Tried" means verified on the development machine: the game's two text libraries were loaded into a script by themselves, with small language files made for the trial, and asked directly. No game was running. Nothing of it has been heard in the game.

## The short answer

- The game's own translation system fits the mod. A module puts files into a folder of a fixed name, and the game finds them by itself.
- A text is written in the code as an id with its English beside it. Every other language comes from a file. A language without a file, and an id without an entry, get the English. So a translation can come one language and one family of sentences at a time, and whatever is not translated yet sounds as it does today.
- English never changes: the game takes it from the code and ignores a file's entry for it.
- The tests cannot run the game's text engine: they load no library of the game. So the sentences go through one seam, with the game's engine behind it in the game and plain English behind it in the tests.
- The work is large. Counted by pattern: 658 texts that read like a sentence, in 77 of the mod's 201 source files, and 59 short pieces that are glued on, such as ", disabled".

## What a player hears today when the game is in another language

- The game's own words arrive in that language: the mod reads them from the screen as the game shows them.
- The mod's own words stay English: a row's position, "disabled", "heading", every hint, every sentence of a scene.
- So a line is mixed: an option's name in German, then "selector", then its value in German, then "1 of 7".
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
- A translation whose braces are broken gives a broken line, with no error. Tried.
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
7. In the game the seam protects the line. A brace in a value is kept from the engine. An answer that is empty, or that is the engine's own error text, is replaced by the English, with a line in the log.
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

Step 6 of the plan moves the scene's sentences into testable code as plain English. The form of the seam should be settled before that step, so that those sentences move once.

## A trial

One small family: the words a row is built from, which are heard on every screen. The position, "disabled", "heading", "selected", "submenu" and their like, about a dozen.

- On a branch, as the plan says, until the owner's word.
- It brings the seam, the guards, one language file, and the check against the game's own engine.
- To hear it, the game is set to that language. Every row then ends in that language's words, and everything else is as before.
- It is in German. Its words are the assistant's, and a native speaker checks them before a release carries them.

## How the game's engine was asked

For whoever repeats it. A script loads `TaleWorlds.Library.dll` and `TaleWorlds.Localization.dll` from the game's `bin\Win64_Shipping_Client` into a process of its own. It hands `LocalizedTextManager.LoadLocalizationXmls` the folder of the game's Native module and the folders of trial modules that hold nothing but language files. It sets the language with `MBTextManager.ChangeLanguage`, makes a `TextObject`, sets its values and asks for its text. The script and its files were not kept: the check of point 10 takes their place when the trial is built.

## What the research could not settle

- What a screen reader does with a line in two languages, and with a language its voice does not speak.
- The names of keys. The mod reads a key by its place on the keyboard, and a hint names it as an English keyboard labels it: the brackets, Slash, Period. On another keyboard other signs stand there. What a hint should say then is more than a question of translation.
- Numbers with a decimal point. The mod writes them the English way in every language.
- Whether translators of the game's modules take readable ids as gladly as random ones.
- A language written from right to left. Speech does not care; whether the game's own screens show it was not looked at.
