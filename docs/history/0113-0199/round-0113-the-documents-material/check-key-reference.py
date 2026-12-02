"""Round 113: every key a key table reads is named in the manual's key reference, under its place.

The manual's last section lists every key by where the player is. This reads the keys that
the code's key tables read, and requires each to be named in the part of the reference that
belongs to that table. It runs one way: a key the reference names and no table reads is one
of the game's own keys.

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/check-key-reference.py .
"""
import io
import re
import sys

root = sys.argv[1]
manual = io.open(root + "/PLAYING.md", encoding="utf-8").read()
reference = manual[manual.index("## Every key, by where you are"):]
parts = {}
name = None
for line in reference.split("\n"):
    if line.startswith("### "):
        name = line[4:]
        parts[name] = ""
    elif name:
        parts[name] += line + "\n"

WORDS = {
    "OpenBraces": r"bracket", "CloseBraces": r"bracket", "Comma": r"Comma", "Period": r"Period", "Slash": r"Slash",
    "Equals": r"Equals", "Apostrophe": r"Apostrophe", "SemiColon": r"Semicolon", "Space": r"Space", "Tab": r"Tab",
    "Enter": r"Enter", "NumpadEnter": r"Enter", "Escape": r"Escape", "Home": r"Home", "End": r"End",
    "PageUp": r"PageUp", "PageDown": r"PageDown", "CapsLock": r"CapsLock", "BackSpace": r"Backspace",
    "Up": r"\bUp\b|arrow", "Down": r"\bDown\b|arrow", "Left": r"\bLeft\b|arrow", "Right": r"\bRight\b|arrow",
    "LeftShift": r"Shift", "RightShift": r"Shift", "LeftControl": r"Ctrl", "RightControl": r"Ctrl",
}
for digit in range(10):
    WORDS["D%d" % digit] = r"\b%d\b|1 to 9|digits" % digit
    WORDS["Numpad%d" % digit] = r"\b%d\b" % digit
for number in range(1, 12):
    WORDS["F%d" % number] = r"\bF%d\b|F1 to F9" % number
for letter in "ABCDEFGHIJKLMNOPQRSTUVWXYZ":
    WORDS.setdefault(letter, r"\b%s\b" % letter)

# The letters of the screen table are what is typed into the encyclopedia's search; they are no keys of their own.
TYPED = set("ABCDEFGIJKLMNPQRSTVWXYZ") | {"D0", "Apostrophe", "Minus", "BackSpace"}

TABLES = [
    ("src/BannerlordAccess/Input/NavigationHotkeys.cs", "On any menu or screen", TYPED, {"O": "Anywhere"}),
    ("src/BannerlordAccess/Input/MapTravelHotkeys.cs", "On the campaign map", set(), {}),
    ("src/BannerlordAccess/Input/MapStatusHotkeys.cs", "On the campaign map", set(), {}),
    ("src/BannerlordAccess/Input/MapLookupHotkeys.cs", "On the campaign map", set(), {}),
    ("src/BannerlordAccess/Input/SoundCheckHotkeys.cs", "Anywhere", set(), {}),
    ("src/BannerlordAccess/Input/HearingQuizHotkeys.cs", "In the hearing quiz", {"LeftControl", "RightControl"}, {}),
    ("src/BannerlordAccess/Input/ModOptionsHotkeys.cs", "On any menu or screen", set(), {"F11": "Anywhere"}),
    ("src/BannerlordAccess/Hooks/AccessMissionBehavior.cs", "In a scene", {"W", "A", "S", "D"}, {}),
    ("src/BannerlordAccess/Hooks/HarmonyPatches/CombatInputPatches.cs", "In a scene", set(), {}),
]

missing = 0
for path, part, skipped, elsewhere in TABLES:
    source = io.open(root + "/" + path, encoding="utf-8").read()
    keys = sorted(set(re.findall(r"\b(?:Input)?Key\.([A-Z][A-Za-z0-9]*)", source)))
    for key in keys:
        if key in skipped:
            continue
        where = elsewhere.get(key, part)
        if not re.search(WORDS[key], parts[where]):
            missing += 1
            print("NOT NAMED: %s of %s under '%s'" % (key, path.split("/")[-1], where))
    print("%-28s %2d keys, under '%s'" % (path.split("/")[-1], len(keys), part))
print("%d keys are not named" % missing)
