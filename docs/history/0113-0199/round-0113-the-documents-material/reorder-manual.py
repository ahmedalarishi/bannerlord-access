"""Round 113: put the manual's sections in the order a player meets things.

Sections move whole: a section is a line that begins with "## " and everything up to the
next such line, its smaller headings included. Nothing inside a section is touched.
prove-manual-reorder.py, which shares no code with this script, checks the result.

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/reorder-manual.py PLAYING.md
"""
import io
import sys

ORDER = [
    # Getting started
    "## Setup",
    "## Recommended game setting for combat",
    "## The mod's options",
    # What every screen has in common
    "## Menus and screens",
    "## Typing text",
    "## Saved games",
    "## The message log",
    "## Event news banners",
    "## Loading screens",
    "## Feedback sounds",
    # A new game
    "## Starting a Sandbox campaign",
    "## The appearance screen",
    # In a scene: the first place a campaign puts the player is the training field
    "## Missions: moving through the 3D world",
    "## Missions: looking around",
    "## Missions: items and equipment",
    "## Missions: combat",
    "## Keys to avoid in missions",
    "## The training field (tutorial)",
    # The campaign map
    "## Campaign map",
    "## Random events while traveling",
    "## The quest journal",
    "## Finishing the tutorial: Radagos' hideout",
    "## Choosing who comes along: the Manage Troops popup",
    # In a town
    "## Trading: buying and selling",
    "## Bartering: proposals and deals",
    "## Board games in taverns",
    "## Tournaments",
    # Battles
    "## Battle deployment",
    "## Battles: commanding your troops",
    # Your people and your realm
    "## The party screen",
    "## The character sheet",
    "## The clan screen",
    "## The kingdom screen",
    "## The encyclopedia",
    # Sound
    "## Sound cues: the sound check",
    "## Sound cues: the path beacon",
    "## Sound cues: the sweep",
    "## Sound cues: the hearing quiz",
    # Help
    "## Troubleshooting",
    "## What is not done yet",
]


def main():
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    path = sys.argv[1]
    text = io.open(path, encoding="utf-8", newline="").read().replace("\r\n", "\n")
    lines = text.split("\n")
    if lines[-1] == "":
        lines.pop()

    starts = [index for index, line in enumerate(lines) if line.startswith("## ")]
    opening = lines[:starts[0]]
    sections = {}
    for number, start in enumerate(starts):
        end = starts[number + 1] if number + 1 < len(starts) else len(lines)
        block = lines[start:end]
        while block and block[-1] == "":
            block.pop()
        if lines[start] in sections:
            raise SystemExit("Two sections are named %s" % lines[start])
        sections[lines[start]] = block

    missing = [name for name in ORDER if name not in sections]
    unplaced = [name for name in sections if name not in ORDER]
    if missing or unplaced or len(set(ORDER)) != len(ORDER):
        raise SystemExit("The order does not fit the manual. Not in the manual: %s. Not in the order: %s." % (missing, unplaced))

    while opening and opening[-1] == "":
        opening.pop()
    out = list(opening)
    for name in ORDER:
        out.append("")
        out.extend(sections[name])
    io.open(path, "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")
    print("%d sections placed" % len(ORDER))


if __name__ == "__main__":
    main()
