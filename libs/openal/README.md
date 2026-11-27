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

## Licenses

- OpenAL Soft: GNU Library General Public License, version 2 or later (`COPYING.txt`).
  The library is shipped as its own file so that anyone may replace it with a build of
  their own: put a 64-bit OpenAL Soft library in the mod's `bin\Win64_Shipping_Client`
  folder under the file name above.
- Parts of it: BSD 3-Clause (`BSD-3Clause.txt`) and the PFFFT license
  (`LICENSE-pffft.txt`).
- The built-in ear data for binaural sound is, by the library's own `docs/hrtf.txt` at
  this version, based on the KEMAR measurements published by the MIT Media Lab.

## Updating it

Download the new release's archive, compare its checksum with the one GitHub shows, take
`bin/Win64/soft_oal.dll`, copy it here under our file name, and write the new numbers
into this file and into `NativeLibraryTests`. The tests name what changed in what it
needs.
