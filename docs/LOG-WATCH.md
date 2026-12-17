# What every log is read for

These need no test of their own. They are looked for whenever a log of the owner's is read: the skill `field-report` leads here. The number in brackets is the round that asked for it.

- Any warning or error line. A clean session has none, and each one names what failed.
- A folder of the user's own or a sound device named in a line: run `tools/log-privacy.ps1` over each log. [127]
- A sweep that was answered in words alone, or dropped ("Sweep dropped: the game stood still in the middle of it."). For the first, search for "without sounds": it stands in three lines, "Sweep without sounds: ..." twice and "Sweep of ... without sounds: ..." once. [111]
- An order's line spoken twice. For Move, Charge and Engage the game's line comes first, a few milliseconds before the mod's (F12). For any other order the two would differ by a letter. [111, 134]
- A "Path beacon:" line right after a bracket press with no tracking line before it. [109]
- The sound output taking seconds to open ("opened in N ms" in the thousands). It did nine times: eleven seconds, three, four, four, two, three and a half, twelve, sixteen and three. The line names what each step took. The fourth time 3689 of 4071 ms were the step that opens the device, which has also opened in under a second; the fifth time 2181 of 2365 ms went into loading the library, and the ninth 2876 of 3099. Such an opening also writes the warning "The sound device has been opening for 3 seconds." [110, 119, 124, 126, 129, 130, 136, 144, 145, 149]
- In such an opening, what the line "Sound library prepared:" says. The sixth and the seventh time, 2602 of 3523 ms and 10801 of 12342 ms went "on the library's files", the step that lays the library's settings and the mod's ear data into the game's folder. Since round 144 a file that is already right is left alone. The eighth time both were left as they were, and the step still took 6903 of 16310 ms, with 7900 ms more for loading the library: the writing was not the cause. [136, 144, 145]
- Since round 145 that line ends in what each of the step's five parts took: "making the folders", "composing what the two files hold", "comparing or writing the two files", "deleting the library's old log" and "naming the settings to the library". In a slow opening the part that took the time says where to look: composing is the processor's work alone, and the folders, the two files and the old log wait for the drive. The ninth time all five together took 38 ms, and the library's loading was the slow step. [145, 149]
- A minute of beacon course reads above a millisecond each on a short route, or a single read far above 18 ms. [109]
- With pulses on: "Pulse looks at the scene" or "Pulse reads of the things that are due" at a millisecond or more on average, which would speak for a limit on the reads; and in the line that begins "Pulses in", beats that passed for want of a voice, or more than four things at once. Four things seldom fill eight voices, so more than a few passed beats in a minute would be a fault. The first session with pulses, in round 145's log: 0.178 and 0.056 ms on average, no beat passed, and six at once at the most, which was the limit then. [144, 145]
- On a horse, a spoken direction and a "Path beacon:" line that disagree by more than a few degrees. [109]
- A "Way to" line that ends in "none": it names which of the game's answers left no way. Seen three times one to two meters from a fighter at an arena's edge, before the line could say, and six times in round 145's log from one spot at an arena's edge: "the game says no, between two faces". Since round 145 the line also says on which island of the mesh each face lies and how high, and what the game answers from the body's own place. A start's face on another island than the target's, meters above the body, would be the platform that the arena's files show there. [129, 145]
- A "Slow key press:" line: the mod's work in the frame that key went down took more than 8 milliseconds, there. Each such line is a fact for the open question of a cache of the game's members. [115]
- A gap of a quarter second on the game's thread. The log's last line, "Log lines this session:", counts the lines that kept the game's thread over 1, 8, 50 and 200 ms: any over 50 speaks for a thread of the log's own. The first two sessions with a scene had none over 1 ms. "Slow log line:" names the part and the thread. [108, 121, 124, 126]
- "Horse turn ended" always as "not finished": the engine would not be taking the held turn. [107]
- "Sound device paused" more than rarely while the game runs smoothly: the watchdog's limit would be too tight. [107]
- A spoken "Warning:" in the sound check's ready line, or "The sound library says" in the log: the sound output did not read back as asked. [102]
- "damaged line" in the sound output's line: the sound library wrote its own log from two threads at once. How often in the game, and whether its rendering was then left unconfirmed. [131]
- "Scene mode:" lines, since round 146: which mode the game gives a battle, an arena's round, a brawl, a hideout and a tournament, and in which order. The combat mode follows them: "Combat mode on." or "Combat mode off." comes right after such a line, or with the first frame in which the scene has the keys. One that comes with no such line before it was the player's key, spoken as "Interrupt". [146, 148]
- "What the game asked of its keys, in a scene:": how many questions a frame has there, 33 at the main menu; and the keys that were kept from the game, with how often. A key under "Kept from it" that is none of J, K, L, I, H, P, B and Tilde would be a fault. [148]
- "The game does not ask the filter in front of its keys": the combat mode is not available from then on. The line names what stands there. [148]
- A companion read under "Neutral", or a townsman under "Friendly". Since round 145 also an arena's fighter under "Friendly", or a spectator in any list. [106, 145]
- "Reached" for a person followed by "too far to talk to", or for a horse followed by "Nothing to interact." [97, 98]
- A screen announced twice in a row when it comes back ("Screen back in charge" right after a restore). [94]
- In the attack timing log: an attack by a rider. Field battles, a hideout and a thrown stone have been seen. [105, 134]
- "has no property or field": a name the game no longer has. [88]
- "Cleared a stuck game popup." more than rarely: a new writer of the time lock. [59]

## Expected, and no fault

The game's layers that hold no rows are logged as unregistered, "No descriptor for". In a scene, the parts of the battle display, such as the crosshair, the kill feed and the walk-mode control; on the map its bar, nameplates and trackers; anywhere the tooltips and hints; at the start the game's version and its video. One session of round 134 had 27 such kinds in 164 lines. [96, 134]
