---
name: listening-test
description: Make sound files that the owner judges by ear, without the game, for a cue sound or a sound system of Bannerlord Access. Use when a sound is new or changed and its numbers need a listener's verdict.
---

# Making a listening test

A measure says what reaches each ear. Only a listener says whether a sound is pleasant, whether a code can be learned, and what their own ears make of it. A listening test asks the listener exactly one thing for each file.

## The form the owner asked for

- One question for each file. Never a folder of files with one open question.
- The values are spoken inside the file, next to the sound: the meters before a ping, the direction before a cue.
- A file may test its listener: it plays without saying what comes, and says it afterwards. The answer is then heard in the file itself.
- Two things to compare go into one file, back to back, named only "Way one." and "Way two.". Which is which stands in a text file beside it, for afterwards.
- The files go into `dist\sound-auditions\listen next`, numbered, with a `questions.txt` that has one question for each file. Files that were answered leave that folder.

## How a scene is made

1. A scene is written on a time line in `tests/BannerlordAccess.Tests/Audio/Auditions.cs`. A scene of a whole system is not written sound by sound: the real system is played over a scripted stretch, and what it plays is laid into the scene (`BeaconScript.cs`, `StageScript.cs` beside it).
2. `AuditionTests` holds the scene to numbers first: that what follows its words is what they say, which sounds it plays, from where and when, and that every answer it speaks is right. That is read off the scene and renders nothing. A sign that is new is measured as it leaves the library too, in every rendering, in `RenderedCodesTests`: on the few short sounds that show it, never on a whole scene, because every run of the tests pays for it. Nothing reaches the listener that was not measured.
3. A spoken label has to fit the quiet slot the scene keeps for it, or the file is refused. Write several short labels: a colon and a sentence break cost more time than a comma.
4. `tools/render-auditions.ps1` writes the files, in each rendering, and refuses a scene that is all but silent or reaches full scale. `docs/SOUND-AUDITIONS.md` says what it writes and what the scenes are.

## Before offering a sound

Measure what it can still say. A sound that seems the obvious softer choice can fail a code: a single tone has no brightness to lose, so behind the listener it can only be quieter.

## The answer

The owner's verdict goes into the round's record in your own words, and what it settles goes into `docs/SOUND-ENGINE.md`. The files that await an answer are items of `docs/FIELD-TESTS.md`, under "Sound files that await your ear".
