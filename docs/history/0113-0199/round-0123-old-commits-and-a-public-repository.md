# Round 123: whether others could see the old commits once the project is public

Started and finished 2026-12-08, while round 122 was open. State: finished.

## The owner's note

Given in the assistant's words, as always.

1. A claim to check: commits that were only ever in a private repository cannot be looked up by others after the repository goes public, since they never were public. Is that so, and what does it mean for this project's release?

## What was found

- The claim is not true in general. A developer deleted a branch while a repository was private, then made it public, and the deleted commit could still be opened. GitHub Support removed it on request, within ten minutes. The source is the developer's own article of 2021.
- GitHub can still hand out a head that a forced push removed days before, by as little as the first four characters of its id. The commits behind it can be listed.
- GitHub keeps a list of every push and forced push, and the forced push names the head it removed. Of three known projects that went public later, anyone can read that list back to the first day, without signing in.
- On those three projects, none of 32 removed commits from their private time was still there, while many removed later were. So GitHub cleans up at some time. Its documentation names no time.

- GitHub's public feed was watched for 55 minutes, to catch a project on the day it goes public. All 39 that did were less than ten minutes old. None had a private past, so none could answer. How long GitHub keeps such commits stays unknown.

## What it means for this project

- The plan of round 106 already avoids the problem, and it stands: on the day of the release the history is pushed into a new, empty repository. The present one is never switched to public.
- New with this round: the new repository must not be a fork of the present one, since forks share their commits.
- Both stand in `docs/BUILDING.md`, in the steps before a first public release.

## What was verified, and how

- What GitHub hands out after a forced push was asked of GitHub itself on 2026-12-08.
- The three known projects were read without signing in, as anyone could.
- Nothing was changed on GitHub.
