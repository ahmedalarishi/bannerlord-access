# Round 127: the log names no account and no sound device

Started 2026-12-09. State: open.

## The owner's word

Given in the assistant's words, as always. Both are answers to the two questions that closed round 126, given after its record was finished.

1. The log of the last session, which still lies in the old place, is deleted after the next session's log has been read under Documents. Nothing is to be done about it now.
2. The mod's log writes paths without the account's name, and it logs the sound device without its name. That answers question Q60.

## What the reading found

Read before anything was built, in the mod's code, in the sound library's own file and in the logs set aside in round 126.

- The account's name can reach the log only in text that is made while the game runs: a path inside the user's profile. The build itself writes nobody's folder into the library: since round 98 every source path is mapped, so a stack trace names none.
- Three ways such a path gets in. The line on the sound library's settings repeats the places the library looked in, and one of them is inside the profile: it is written each time the sound output opens. The reason behind a warning is an exception's message, which holds the file's full path. And the game's own folder, where a player has installed the game inside their profile.
- Every line reaches the log's file through one place, the file's sink. A path can be shortened there for every line at once, also for lines that later rounds add. The log service is the wrong place: the tests make one in 133 places, and each would have to be handed the folders.
- The sound device's name stood in one line, the one that describes the opened output. Nothing speaks it: the sound check's spoken line names the rendering only.
- The library's own warnings are passed into the mod's log word for word, and several of them name a device. Read from the texts in the library's file, v1.25.2: the library lists every sound device of the machine by name in its own log, in a few fixed forms of line, and it names one again when it opens it.
- The sound library's own log is the library's file, in the game's folder. It names every sound device and holds full paths. The mod sets how much the library writes there, and reads its settings back from it. It is not the mod's log, and it is left as it is. That is a finding for the owner.
- The setup program keeps a small log beside itself: a line at each start through Steam's Play button, which names the game's program by its path, and a line for what went wrong on the way.
- The log's rotation: where the log of the session before cannot be kept, the catch says nothing. Round 126 put that on the backlog, to wait for this answer.

## Progress

- Done: the record opened, the reading.
- No question had to be asked before the building. The two that were foreseen turned out to be the assistant's to settle, and the reply names them: the device gets no short code in place of its name, and what the manual says about a log is plain wording.
- Written and green in the working folder, to be committed one concern at a time: the short names for the user's own folders in every line of the log; the warning where the log of the session before could not be kept; the output's line without the device's name; the library's words without device names; the setup program's log by the same rule; a check from outside the mod, which the check start runs over the log of the session it started.
- Next: the breaks in a scratch clone, a deploy, check starts with the sound check and with a fault planted, the documents, the three checks, the push, this record finished.
