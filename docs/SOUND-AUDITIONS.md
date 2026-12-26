# Sound auditions: judging the cues without the game

The mod's sounds can be judged by ear without starting the game. This page says what the script writes, what the scenes are and how they are made. It was a section of `docs/BUILDING.md` until round 144. The plan the scenes serve is `docs/SOUND-ENGINE.md`; a listening test for the owner is the skill `listening-test`.

```powershell
tools\render-auditions.ps1
```

This writes the audition scenes as sound files into `dist\sound-auditions` (or the
folder given with `-Into`), in three renderings to compare: a `binaural` folder (for
headphones, with the sound library's own ear data), a `head model` folder (for
headphones, with the mod's own head model) and a `stereo` folder (plain left and
right). Beside them, `index.txt` says what each file holds and what to judge in it, and
`measurements.txt` has the scenes' numbers.
Each file says in words what comes next ("Ahead.", "Behind.") and then plays it.

- The scenes live in `tests\BannerlordAccess.Tests\Audio\Auditions.cs`, written on a time
  line (`SoundScene.cs`): each of the plan's codes once by itself (left and right, eight
  directions, ahead and behind, above and below, near and far, a turn), then two kinds of
  sound, a crowd, a steady tone going around, where a click would be heard first, and
  far against behind, the two signs that could be mistaken for each other. Two more
  came from a listener's asks (round 105): an approach with the meters spoken before
  each stretch, so the pitch can be judged against a number, and the ping against the
  sound check's tick used as a cue.
- Two scenes are the path beacon (round 108): how it sounds on course, a
  little and far to each side, and behind, each with its meaning said first, and a
  walk with a bend in it. They are not written sound by
  sound: `BeaconScript.cs` plays the game's frames to the real `PathBeacon`, sixty a
  second, over a scripted walker (`BeaconWalk`), writes down what it plays, and lays
  that into the scene. A listener hears the beacon as the game plays it, and a change
  to the beacon changes these files with it.
- Five more are the sweep of what is around the player (round 111): from left to
  right, ahead and behind, near and far, twelve things, and a sweep while the path
  beacon ticks. `StageScript.cs` plays the game's frames to the real `SurroundSweep`
  and the real `PathBeacon` under one `SoundDirector`, in the order the game ticks
  them, and lays what they play into the scene. The line a sweep says afterwards is
  laid in as a spoken label at the moment the screen reader would say it. Some of
  these scenes play a sweep the listener is not told about first, and say what it
  was afterwards: a listener can check their own hearing with no one else in the room.
- Four more are the sounds of people (round 121): which is which, near and far; each
  ahead and behind; three sweeps of a town square; and a sweep while the path beacon
  goes on, which is an option. A sound that comes without a word has a number, so a
  listener can name the ones they missed. The tests hold each of them to the person that
  the answer names, and every cue, as it reaches the ears, to be closest to itself.
- Five more are pulses (round 144): one person who comes closer; four people, with an
  enemy among them or not; a crowd of two and of four; pulses beside the path beacon;
  and pulses with a sweep. `StageScript.cs` plays the real `Pulses` too, after the
  beacon, as the game ticks them. The tests hold an enemy's pace to the distance,
  everyone else to a calm pace and a beat of their own (round 146), and the growl to
  the side the spoken answer names.
- A spoken label has to fit the quiet slot the scene keeps for it, or the file is
  refused. A long introduction is several short labels in a row: each gets its own
  slot.
- A `compare` folder holds scenes played two ways back to back in one file, for a
  listener who is not told which way is which: the file says only "Way one." and
  "Way two.", and `which is which.txt` beside it has the answer for afterwards. The
  first one sets "ahead and to the right" against "right", the pair that is the
  hardest, in two renderings. The second is from round 146 and plays the real pulses
  two ways: four people who are no enemies, two of whom begin together, with a pace
  of one's own and with one pace for all. Round 145's two, the pace of the distance
  against the calm pace and a shorter calm pace against a longer one, are answered
  and gone. A test keeps a file's name, its question and its spoken labels from
  giving the ways away.
- What a scene plays is held to numbers in every run of the tests, and nothing of it is
  rendered for that: `AuditionTests` reads off it which sounds come, from where and when.
  The mod's codes as they leave the library are measured on a few short sounds:
  `RenderedCodesTests`.
- The scenes are many minutes of sound, so they are rendered only where they are written,
  by `AuditionFiles.cs`. There each one is held to what makes a file fit to be heard, in
  every rendering: it sounds, and it stays below full scale. One that does not is refused
  by its name, and the script fails.
- The spoken labels come from a voice Windows brings (the first English "Microsoft"
  voice). They are laid into quiet slots of the scene and are no part of what the tests
  measure. A screen reader's own speech bridge is never chosen: it would speak through
  the screen reader and not into the file.
- A lesson from the first run: Windows' speech synthesizer must work on a thread of its
  own. On a test's thread it registers an operation that it never completes, and the
  test run then never ends, though every file is written.
