# OpenAL Soft

The mixing core under the mod's sound cues: it opens the sound device, mixes on its own
native thread and places sounds around the listener. The mod loads it only when a sound
cue or the sound check is switched on.

## The file

- `x64/BannerlordAccess.OpenALSoft.dll`: the 64-bit OpenAL Soft library, unmodified, under
  a file name of our own. Its name in the release is `bin/Win64/soft_oal.dll`. The other
  name keeps it apart from any other copy of OpenAL in the game's process, because a
  library is found by its bare file name.
- 3,834,368 bytes. SHA-256:
  `3963b06e319180700be0bcc0d027336664bb3a4975876b4a5442f10746fab5b4`.

## Where it came from

- Release 1.25.2 of OpenAL Soft, published by the project on 2026-05-12:
  <https://github.com/kcat/openal-soft/releases/tag/1.25.2>
- The archive `openal-soft-1.25.2-bin.zip`, 18,574,944 bytes, downloaded on 2026-11-27.
  Its SHA-256 matched the one GitHub shows for the file:
  `67a0c4b800bd860c93c04f38caf8cbe4875f9c84700ac430efc451f70e265434`.
- The source for exactly this version: <https://github.com/kcat/openal-soft/tree/1.25.2>

## What was checked before it was first loaded

- It is a 64-bit Windows library.
- It needs only libraries that are part of Windows: `AVRT.dll`, `KERNEL32.dll`,
  `msvcrt.dll`, `ole32.dll`, `SHELL32.dll`, `USER32.dll`, `WINMM.dll`. No runtime to
  install.
- **It is not digitally signed.** The project does not sign its builds. What stands for it
  is the checksum above, taken from the project's own release page.
- Its version resource says 1.25.1 although it comes from the 1.25.2 release. The
  library's own answer at run time is what the mod logs.
- Calls newer than the classic interface (the scheduled start, reopening a device, the
  calls that name their context) are not exported by name. They are reached through
  `alGetProcAddress` and `alcGetProcAddress`.

The tests keep watch over this: `NativeLibraryTests` fails when the file is missing, when
its checksum differs from the one written here, or when it starts to need a library that
is not on the list.

## What the mod tells the library, and how it checks that it was heard

OpenAL Soft reads settings files the mod did not write: `alsoft.ini` in the user's
roaming application-data folder, which applies to every program that uses the library,
and `alsoft.ini` beside the program that runs. A setting there beats what a program asks
for through the library's own interface: in a try such a file's
`sources` replaced the number of voices the mod had asked for (round 102).

The library reads the file named by the environment variable `ALSOFT_CONF` last, and a
later file wins, key by key. So at each start the mod writes its own settings file,
`BannerlordAccess.OpenALSoft.ini`, into the `Logs` folder of its module folder in the game
and names it to the library.
It pins what the mod's sound depends on and such a file could change:

- `hrtf-mode = full`: each sound gets the ear filters of its own direction.
- `default-hrtf = Built-In HRTF`: the ear data inside the library, which the tests and
  the hearing quiz are measured with.
- `sources = 1024`: a ceiling above any number of voices the mod asks for.
- `cf_level = 0`: no blending of left and right in the plain stereo rendering.
- `hrtf-paths`: the folder with the mod's own ear data (`EarData` beside the settings
  file), followed by a comma. The comma matters: without it the library lists only the
  files in that folder and drops its own built-in ear data from the list. Which ear data
  a device renders with is chosen by name when the device is opened.

Two more variables go with it: `ALSOFT_LOGFILE` (the library's own log, `OpenALSoft.log`
in the same folder) and `ALSOFT_LOGLEVEL = 3`, at which the library says which settings
files it read, what each set, and which rendering it ended up with. After opening a
device the mod reads that log back. Its settings file not read last, a pinned setting
missing, or a binaural rendering other than the full one becomes a warning that is
logged and spoken; a settings file elsewhere is named in the log with what it sets.

The library writes that log from more than one of its threads and does not hold the
file while one of them writes. When two write at once, a line loses its start, a piece
of a line stands alone, two lines run into one, or a line is lost. On the development
machine, at a device's first opening while the machine was busy, 9 of 150 logs were
damaged so (round 131), and in one test run the lost line was the one that names the
loaded ear data. In the ten of those logs that were kept, the settings files were named
before the library's thread that watches for devices started. So the mod counts the lines
the library cannot have written as they stand, and reads two lines run into one as two.
Where an opening with damage does not say which rendering it gives, the mod's log notes
that the rendering is not confirmed: no warning is spoken for a line the damage may have
taken (`LibraryLog`).

In that detail the library also lists every sound device of the machine by name in its
own log, and several of its warnings name one. A headset's name can hold a person's.
So the mod takes those names out of every word that it carries from the library's log
into its own: `<sound device>` stands in their place (round 127, `LibraryLog`). The
library's own log stays as the library wrote it. It names the sound devices, and it
holds the full path of the settings file in the roaming application-data folder.

The variables are set through the C runtime the library reads them with. Its import
table names msvcrt's `_wgetenv` and no Windows call for the environment, and that
runtime answers from a copy of the environment it makes once. Set through .NET alone,
the variables did arrive in the test process, where nothing had asked the runtime
before; in the game's process that cannot be counted on, so the mod calls the runtime's
own `_wputenv_s`. The folders may have letters of any script: this was tried,
and the settings arrive.

## Licenses

- OpenAL Soft: GNU Library General Public License, version 2 or later (`COPYING.txt`).
  The library is shipped as its own file so that anyone may replace it with a build of
  their own: put a 64-bit OpenAL Soft library in the mod's `bin\Win64_Shipping_Client`
  folder under the file name above.
- Parts of it: BSD 3-Clause (`BSD-3Clause.txt`) and the PFFFT license
  (`LICENSE-pffft.txt`).
- The built-in ear data for binaural sound is, by `hrtf.txt` in the library's own documentation at
  this version, based on the KEMAR measurements published by the MIT Media Lab.

## Updating it

Download the new release's archive, compare its checksum with the one GitHub shows, take
`bin/Win64/soft_oal.dll`, copy it here under our file name, and write the new numbers
into this file and into `NativeLibraryTests`. The tests name what changed in what it
needs.

Then read the new library's texts for the lines in which it names a sound device, and
hold `LibraryLog` against them. How those lines begin, and where the name ends in each,
was read from the texts inside this version's file: its lines that list, open, create
or remove a device. A line in a form that `LibraryLog` does not know gives no name,
and that device would then stand in the mod's log wherever a warning names it.
