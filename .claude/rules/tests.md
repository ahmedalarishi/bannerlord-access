---
paths:
  - "tests/**"
---

# Rules for tests

## Red, then green

- A test is seen failing before the code that makes it pass.
- A check that cannot fail protects nothing. Each new rule is broken on purpose once, and its tests have to fail. That run happens in a scratch clone, with `tools/dev/break-on-purpose.py`, and never in the real folder: a run that is cut off would leave a broken rule there.
- A break has to compile, and it has to change what the code does. A break that leaves a field unread does not compile here; a break that changes nothing proves nothing.
- A test that is not caught: ask first whether the code it broke is needed, then whether the test asserts after each step.
- After a build error, a run with `--no-build` answers for the last build that worked. Build first, then believe.
- A change that must not alter what is said is proven by two records of the same tests, one before it and one after: `tools/dev/compare-speech.py` says how.

## What a test may use

- The tests run offline: no game process, and no assembly of the game loaded to run. The game's reference assemblies are read as metadata only.
- A fake stands for a seam and lives in `tests/BannerlordAccess.Tests/Fakes`. A fake of a view model carries the game's own member names, so the real reflection code runs over it. It is marked `StandsFor` with the game type, and `FakeContractTests` holds each of its members to that type; a member only the fake has is marked `OnlyInTheFake`. An enum may carry the mark too, and a member that leads to another marked fake has to lead there in the game.
- A screen's tests derive from `ScreenBuilderTests`, which fails a test on any warning the builder logs: a default can read the same as the right value, and then only the warning tells.
- A test presses a row through the list, as Space does: `Press(source, row)` in a screen's tests, and `new ListNavigator(source).Activate(row)` elsewhere. The list asks for the row's reason against it; the row's own action does not. A guard holds it.
- The repository's root is `RepositoryTree.Root`, which a guard holds. `RepositoryTree.Text(name)` gives a file's text.
- A PowerShell script runs over many cases through `ScriptDriver`, a Python script through `PythonDriver`, and one that builds has `StandInForDotnet` in dotnet's place. A test that needs git makes a `SmallRepository`. No test starts the game, asks Windows for its process, or closes a program that it did not start.
- Each program that a test or its script starts costs every run. `ProgramsOfARunTests` holds their number: let the cases of a class share one.
- A public test method cannot take a type that is not public: write a theory's cases as words or numbers.
- No blocking wait on a task: the analyzer refuses it. Use a plain thread with a time limit.
- Classes run side by side. What there is one of for all of them, the clock, the mod's language, the patches' way in, has a collection, and a test that uses it names that collection: `tests/BannerlordAccess.Tests/Repository/OneClassAtATimeTests.cs` lists them and holds it.
- A made-up path in a test names what the privacy scan knows to be nobody's: `Someone` as the account under `Users`, `Folder`, `Path` or `Example` as the first folder on a drive, and `server` as the host of a network share. `tools/PrivacyScan/Core/RuleCatalog.cs` has the lists. Any other is a finding at the push, and then an entry in `tools/privacy-allow.txt` for good.

## The guards over the repository

`tests/BannerlordAccess.Tests/Repository` holds the guards over the documents, the history, the scripts, and the comment by which a source file says what it is. Licenses and bundled libraries are guarded under `Services`, private things under `PrivacyScan`. When a guard fails, mend what it found. A guard is loosened only with a reason written beside the number.

## Numbers

A number in a commit message or a record is counted, never estimated: run the count and copy it.

Check word of this file: plumb.
