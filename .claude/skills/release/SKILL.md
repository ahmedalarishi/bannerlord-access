---
name: release
description: Package and publish a release of Bannerlord Access. Only the owner starts this.
disable-model-invocation: true
---

# Publishing a release

Nothing is published, made public or pushed by force without the owner's word, given for this release. A release cannot be taken back: what was downloaded stays downloaded.

The steps are in `docs/BUILDING-RELEASE.md`. That is their one home.

## Before the first public release

The same section has a list, "Before a first public release". Every point of it is settled, or the owner has said in this conversation that it may wait. Read the list to them if they ask where things stand.

## For every release

1. The whole test suite passes, and the build that is packaged is the one that was checked in the game.
2. The module's version in `_Module/SubModule.xml` is higher than the last release's. The update check compares version numbers.
3. `tools/package.ps1` builds the two files into `dist`.
4. The privacy scan reads both files, one run for each: `tools/privacy-scan.ps1 -NoHistory -Built` with one file. Never both in one command; the build guide says why. Under "built file" it may name the repository's public name, and the owner's name in the license text that the package carries. Anything else is told to the owner before going on.
5. Say to the owner exactly what will be published: the two file names, their sizes, the version, and the address. Wait for their yes.
6. Publish with the one command of the build guide.
7. Afterwards: install from the published release with the setup program, on this machine, and start the game once.

## Never

- Never switch the private repository to public. The public one was made for that, and the build guide says why.
- Never publish from the private repository: the command names the public one.
- Never upload a file that the scan has not read.
