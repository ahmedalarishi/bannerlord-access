# Third-party notices

Bannerlord Access is distributed together with a few components made by others. Each of
them keeps its own license. The project's own license covers the project's own work and
changes nothing about theirs.

This file says, for each one: what it is, which file it is, under which license it comes,
and where its source is.

## Inside the mod's folder

### Tolk

- What: the library that hands speech to the running screen reader.
- File: `bin\Win64_Shipping_Client\Tolk.dll`, unmodified. SHA-256
  `c4fb11d3ed236f27532c7ab8370ebde75133f322a069450f17e38d7548197225`.
- License: GNU Lesser General Public License, version 3. The texts are in
  `Licenses\Tolk\LICENSE.txt` and, because that license builds on it,
  `Licenses\Tolk\COPYING-GPL-3.0.txt`.
- Source: <https://github.com/dkager/tolk>. Copyright (c) 2014-2016, Davy Kager.
- Where the file came from: the Tolk project publishes no builds of its own. This is the
  stock 64-bit build that Tolk-based games and mods redistribute. The project's source
  code has not changed since 2019, so its repository is the source of this build; which
  exact commit it was built from is not recorded.
- You may replace the file with a build of your own under the same name.

### NVDA controller client

- What: the small library through which Tolk talks to NVDA.
- File: `bin\Win64_Shipping_Client\nvdaControllerClient64.dll`, unmodified, identical to
  the file in Tolk's repository (`libs/x64`).
- License: GNU Lesser General Public License, version 2.1. The text is in
  `Licenses\Tolk\LICENSE-NVDA.txt`.
- Source: the NVDA project, <https://github.com/nvaccess/nvda>, under
  `extras/controllerClient`. Copyright (c) NV Access Limited and the NVDA contributors.
- You may replace the file with a build of your own under the same name.

### System Access client

- What: the small library through which Tolk talks to the System Access screen reader.
  It asks whether System Access is running and hands it text to speak or to show in
  braille. Tolk looks for it by name when it starts and does without it when it is
  missing.
- File: `bin\Win64_Shipping_Client\SAAPI64.dll`, unmodified, identical to the file in
  Tolk's repository (`libs/x64`).
- License of this file: none is stated. It is an older build, made by Serotek, and came
  without a license text; Tolk's documentation says only that client libraries come
  under their own license. The makers' own notes for the library say that an
  application has to ship the library with it.
- Its makers have since published the library themselves, source and a build: version
  1.0.0 under the MIT license, February 2025, at
  <https://github.com/PneumaSolutions/sa-api>. Their notes say that build may be given
  the old file's name. Replacing the file here with that build is planned; until then
  this is the old one.
- The mod works without this file; only System Access needs it.

### OpenAL Soft

- What: the library that mixes the mod's sound cues and places them around the listener.
- File: `bin\Win64_Shipping_Client\BannerlordAccess.OpenALSoft.dll`: OpenAL Soft 1.25.2,
  unmodified, under a file name of the mod's own. Its name in the release is
  `bin/Win64/soft_oal.dll`. SHA-256
  `3963b06e319180700be0bcc0d027336664bb3a4975876b4a5442f10746fab5b4`.
- License: GNU Library General Public License, version 2 or, at your option, any later
  version (`Licenses\OpenAL Soft\COPYING.txt`). Parts of it come under the BSD 3-Clause
  license (`BSD-3Clause.txt`) and the PFFFT license (`LICENSE-pffft.txt`).
- Source for exactly this version: <https://github.com/kcat/openal-soft/tree/1.25.2>.
  Copyright (c) the OpenAL Soft authors.
- More: `Licenses\OpenAL Soft\README.md` (where the file came from and what was checked).
- You may replace the file with a build of your own under the same name.

## Inside the setup program

`BannerlordAccess.Setup.exe` carries the same three speech libraries as the mod (Tolk,
the NVDA controller client, the System Access client), so that it can speak before
anything is installed. It unpacks them to a folder of its own under the user's local
application data and loads them from there. Their licenses are the ones above. The
program's source is in this repository, so anyone can build it with other versions of
those libraries.

## In a release package that includes Harmony

A release package may include the Bannerlord community's Harmony module, as its makers
publish it, in `Modules\Bannerlord.Harmony`. All of the following come under the MIT
license, whose text stands below once.

- Bannerlord.Harmony: Copyright (c) 2020-2024 BUTR Team.
  <https://github.com/BUTR/Bannerlord.Harmony>
- Harmony (`0Harmony.dll`): Copyright (c) 2017 Andreas Pardeike.
  <https://github.com/pardeike/Harmony>
- Mono.Cecil: Copyright (c) 2008 - 2015 Jb Evain; Copyright (c) 2008 - 2011 Novell, Inc.
  <https://github.com/jbevain/cecil>
- MonoMod: Copyright (c) 2015 - 2020 0x0ade. <https://github.com/MonoMod/MonoMod>
- iced, as `MonoMod.Iced.dll`: Copyright (C) 2018-present iced project and contributors.
  <https://github.com/icedland/iced>
- System.ValueTuple: Copyright (c) .NET Foundation and Contributors.
  <https://github.com/dotnet/runtime>

The MIT license:

> Permission is hereby granted, free of charge, to any person obtaining a copy of this
> software and associated documentation files (the "Software"), to deal in the Software
> without restriction, including without limitation the rights to use, copy, modify,
> merge, publish, distribute, sublicense, and/or sell copies of the Software, and to
> permit persons to whom the Software is furnished to do so, subject to the following
> conditions:
>
> The above copyright notice and this permission notice shall be included in all copies
> or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED,
> INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A
> PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT
> HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF
> CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR
> THE USE OR OTHER DEALINGS IN THE SOFTWARE.

## Used to build and test, never distributed

- Harmony as a compile-time reference (the `Lib.Harmony` package, MIT).
- The game's interfaces as reference assemblies (the `Bannerlord.ReferenceAssemblies`
  packages of the BUTR Team): compiled against, never copied into a release.
- xunit (Apache License 2.0), Microsoft.NET.Test.Sdk, System.Reflection.MetadataLoadContext
  and Microsoft.NETFramework.ReferenceAssemblies (MIT): the tests' tools.

## What is not in here

- **No file of the game.** The mod reads the game's texts and data while the game runs;
  it ships none of them.
- **No sound files.** The mod's cue sounds are made by its own code while it runs.
- **No code of other mods.** Ideas from other accessibility mods are used and credited in
  `README.md`; their code is not copied.

Mount & Blade II: Bannerlord is a trademark of TaleWorlds Entertainment. This project is
not affiliated with TaleWorlds and is not endorsed by it.
