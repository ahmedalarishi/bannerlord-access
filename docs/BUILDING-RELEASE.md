# The setup program and a release

A part of the build guide, `docs/BUILDING.md`: the setup program, how a release is made, and what waits before the first public one. Only the owner starts a release.

`src\BannerlordAccess.Setup` builds `BannerlordAccess.Setup.exe`, the player's installer: one
file with the speech libraries inside it. Opened by hand it is a window of buttons. Steam's
Play button runs it with the `play` verb, which shows nothing and starts the game with the
mod. For scripts it has quiet verbs:

```powershell
BannerlordAccess.Setup.exe status
BannerlordAccess.Setup.exe install
BannerlordAccess.Setup.exe check
BannerlordAccess.Setup.exe update
BannerlordAccess.Setup.exe achievements on
BannerlordAccess.Setup.exe warsails on
```

`install` uses an unpacked mod package beside the program when there is one; otherwise it
downloads the latest release, which is also what a repair is. With no release to fetch, a
mod that is already installed is checked in place. `--feed <address>` after a verb points the release lookup
somewhere else: another web address, or a release description file in a folder on this
computer, whose downloads may be files there too. That is how a release is checked before
it is published.

A release has two files, built into `dist\` by:

```powershell
powershell -ExecutionPolicy Bypass -File tools\package.ps1
```

- `BannerlordAccess.Setup.exe`, under the same name in every release, so the address
  `https://github.com/ahmedalarishi/bannerlord-access/releases/latest/download/BannerlordAccess.Setup.exe`
  always fetches the newest. The front page gets its download link back with the first
  release: it is that address.
- `BannerlordAccess-v<version>.zip`, the mod's package: `Modules\BannerlordAccess`, and
  `Modules\Bannerlord.Harmony` when the script could fetch BUTR's Harmony release (it needs
  7-Zip to unpack it; `-SkipHarmony` leaves it out). The setup program uses a bundled
  Harmony only when none is installed.

Before publishing, read the two files for anything private, one run for each:

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scan.ps1 -NoHistory -Built dist\BannerlordAccess.Setup.exe
```

```powershell
powershell -ExecutionPolicy Bypass -File tools\privacy-scan.ps1 -NoHistory -Built dist\BannerlordAccess-v0.1.0.zip
```

Never both files in one command with a comma between them. Started this way, the shell does
not read that as a list. Until round 113 the second file's name then became the file the
report is written to, and the report would have been written over the package. The script
now stops at a word that belongs to no parameter, and a test holds that.

Under "built file" the report may name the repository's public name and nothing else. A
build maps every folder path it writes into a program or a debug file to `/_/`
(`ContinuousIntegrationBuild` in `Directory.Build.props`), so a release carries nobody's
account folder; this scan is the proof for the files about to be uploaded.

Publishing is then one command, with the version from `_Module\SubModule.xml` as the tag. It
names the public repository, since the folder knows two and a release could land in the private
one otherwise. The tag is made at the newest commit of `main` there, so that has to be the
commit that the two files were built from:

```powershell
gh release create v0.1.0 --repo ahmedalarishi/bannerlord-access dist\BannerlordAccess.Setup.exe dist\BannerlordAccess-v0.1.0.zip --title "Bannerlord Access 0.1.0"
```

The setup program's update check and its install-by-download read the latest release of the
public repository. They find nothing until the first one is out.

## Before a first public release

No version is published yet, and none is without the owner's word. This is the list of
what has to be settled first. The number in brackets is the round whose record has the
reasons.

1. One check start with the bundled Harmony in place of the Workshop copy. The bundled
   copy has never run on game version 1.5.7 here. [103]
2. The setup program is one file. It has to carry the project's license text and the
   libraries' notices inside itself, and say where it unpacks them. [101]
3. A release offers the source of the LGPL libraries (Tolk, the NVDA client, OpenAL Soft)
   beside their built files, or at least the links the notices give. [101]
4. The privacy scan with `-Built` over each of the release's two files. The release's
   `Licenses\LICENSE.txt` carries the owner's name, as `LICENSE` does by their word:
   accept it for that built file in `tools\privacy-allow.txt`. [105]
5. Done: the public repository. It was made new and empty, and the whole history was pushed
   into it. The private one is never switched: GitHub can still hand out the commits that a
   forced push removed, and its list of pushes names where they end. How new work gets there
   is in `docs/BUILDING-PRIVACY.md`, under "Making a round public". [106, 123, 170, 173]
6. TaleWorlds' own terms about mods, read in a browser: its website answers automated
   reading with a bot check. [101]
7. Done: what in the history told of a person or of a computer is out of it. [99, 172, 173]
8. Screen readers that Tolk does not know: decide whether the first release speaks to
   them directly. The facts are in `docs/BACKLOG.md`. [105]
9. A version number that moves. The update check compares version numbers, and the
   module's has been `v0.1.0` since the first day. Each release raises it in
   `_Module\SubModule.xml` and is tagged with it. [112]
10. A changelog for players. [113]
11. Continuous integration, under these conditions: the test suite is fast first; three
    green runs in a row before it is trusted; no secrets in it; read-only permissions;
    the .NET version pinned. The plan of round 170, `docs/PLAN-ROUND-170.md`, has what a
    trial measured, what it would cost and save, and what has to come first. Its shape is
    ruled in `docs/DECISIONS.md`, and nothing of it is built. [113, 170]
12. Take `LogAttackTiming=true` out of the settings file in the game folder once the
    timing work is done. This is tidying, not a condition. [103]
13. The front page says in two places that no version is out yet, at its top and under
    "Starting up", and so does the player guide, under "Installing the mod". With the first
    version the front page gets its download link, and all three go. [173, 176, 178]
14. Whether the front page says that the installer is given out in this repository alone, and
    whether a release's text names the SHA-256 of its two files, so that a player can hold a
    download against it. [173]
15. The sound output that opens slowly, or not at all. The path beacon and pulses are on from
    the start, so it meets every new player in their first scene. Q75 of
    `docs/OPEN-QUESTIONS.md` belongs to it, and in `docs/BACKLOG.md` stands what was
    measured. Where the output does not open, both are off for that session alone. [174, 175, 178]
