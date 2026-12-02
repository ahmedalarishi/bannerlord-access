"""Round 113: check where-it-went.txt against the old status and against the new documents.

Nothing tracked may be lost when the old status is rewritten. This script holds the two sides
against each other and fails on any of these:

  - an entry of the old status without a line, with two lines, or a line for an entry that is not there;
  - a place that does not exist: a document, an item of the field-test list, an open question;
  - an entry that carried a mark of untested work and now names neither a place that tracks it
    nor the round that confirmed it;
  - a dropped entry without a reason;
  - an item of the field-test list or an open question that no line leads to;
  - a phrase of the log that no source file holds, or whose named place does not hold it.

Usage, from the repository's folder:
  python docs/history/0113-0199/round-0113-the-documents-material/count-where-it-went.py <commit> [--pending] [--list=<file>]

<commit> is the commit whose CLAUDE.md and PLAYING.md hold the old texts (b02bc1f).
With --pending, a rule file or a skill that is not written yet is reported and not counted as a fault.
The round is finished only when the script passes without --pending.
With --list=<file> another list is read in place of where-it-went.txt: that is how the script
itself was tried, on copies of the list with a fault planted in each.
"""
import importlib.util
import io
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))

DOCUMENTS = {
    "FIELD-TESTS": "docs/FIELD-TESTS.md",
    "OPEN-QUESTIONS": "docs/OPEN-QUESTIONS.md",
    "BACKLOG": "docs/BACKLOG.md",
    "DECISIONS": "docs/DECISIONS.md",
    "KEYS": "docs/KEYS.md",
    "SOUND-ENGINE": "docs/SOUND-ENGINE.md",
    "BUILDING": "docs/BUILDING.md",
    "STATUS": "docs/STATUS.md",
    "CODE-MAP": "docs/CODE-MAP.md",
    "PLAN": "docs/PLAN-2026-12.md",
    "PLAYING": "PLAYING.md",
    "README": "README.md",
    "CLAUDE": "CLAUDE.md",
}
TRACKING = ("FIELD-TESTS", "OPEN-QUESTIONS", "BACKLOG", "SOUND-ENGINE", "BUILDING")
WATCH_HEADING = "## Still being watched for in the logs"


def read(relative):
    path = os.path.join(ROOT, relative.replace("/", os.sep))
    if not os.path.isfile(path):
        return None
    with open(path, encoding="utf-8") as handle:
        return handle.read()


def load_old_entries(commit):
    spec = importlib.util.spec_from_file_location("old_status", os.path.join(HERE, "list-old-status.py"))
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    found = module.entries(commit)
    marked = {key for key, text in found if any(mark in text for mark in module.MARKS)}
    return [key for key, _ in found], marked


def item_ids(text, letter_pattern):
    return set(re.findall(r"^- \*\*(" + letter_pattern + r")\.\*\*", text, flags=re.MULTILINE))


def place_file(place):
    """The file a place stands for, or None for history, code and dropped."""
    words = place.split()
    if words[0] in DOCUMENTS:
        return DOCUMENTS[words[0]]
    if words[0] == "rule" and len(words) == 2:
        return ".claude/rules/%s.md" % words[1]
    if words[0] == "skill" and len(words) == 2:
        return ".claude/skills/%s/SKILL.md" % words[1]
    return None


SOURCE_LINES = []


def source_holds(phrase):
    """Whether one line of the source holds the phrase, or all of its longer words.

    A log line is often put together from pieces ("Object {used or released}: ..."), so a phrase
    as it reads in the log need not stand in the source letter for letter.
    """
    if not SOURCE_LINES:
        for folder, _, names in os.walk(os.path.join(ROOT, "src")):
            if os.sep + "bin" in folder or os.sep + "obj" in folder:
                continue
            for name in names:
                if name.endswith(".cs"):
                    with open(os.path.join(folder, name), encoding="utf-8", errors="replace") as handle:
                        SOURCE_LINES.extend(handle.read().split("\n"))
    words = [word for word in re.findall(r"[A-Za-z_]+", phrase) if len(word) > 3]
    for line in SOURCE_LINES:
        if phrase in line or (len(words) > 1 and all(word in line for word in words)):
            return True
    return False


def main():
    arguments = [arg for arg in sys.argv[1:] if not arg.startswith("--")]
    if len(arguments) != 1:
        raise SystemExit(__doc__)
    pending_allowed = "--pending" in sys.argv
    sys.stdout = io.TextIOWrapper(sys.stdout.buffer, encoding="utf-8", newline="\n")

    old_ids, marked = load_old_entries(arguments[0])
    faults, pending = [], []

    field_tests = read(DOCUMENTS["FIELD-TESTS"]) or ""
    questions = read(DOCUMENTS["OPEN-QUESTIONS"]) or ""
    test_ids = item_ids(field_tests, r"[A-Z]\d+")
    question_ids = item_ids(questions, r"Q\d+")
    if WATCH_HEADING not in field_tests:
        faults.append("the field-test list has no heading '%s'" % WATCH_HEADING)

    lines, new_items, log_lines = {}, [], []
    other_list = [arg[len("--list="):] for arg in sys.argv if arg.startswith("--list=")]
    with open(other_list[0] if other_list else os.path.join(HERE, "where-it-went.txt"), encoding="utf-8") as handle:
        for number, raw in enumerate(handle, 1):
            line = raw.strip()
            if not line or line.startswith("#"):
                continue
            parts = [part.strip() for part in line.split("|")]
            head = parts[0]
            if head.startswith("new "):
                new_items.append((number, head[4:].strip(), parts[1] if len(parts) > 1 else ""))
                continue
            if head == "log" or head.startswith("log "):
                place = head[3:].strip()
                phrase = parts[1] if len(parts) > 1 else ""
                reason = parts[2] if len(parts) > 2 else ""
                log_lines.append((number, place, phrase, reason))
                continue
            if len(parts) != 3:
                faults.append("line %d: expected 'id | places | note'" % number)
                continue
            if head in lines:
                faults.append("line %d: a second line for %s" % (number, head))
                continue
            lines[head] = (number, [place.strip() for place in parts[1].split(";") if place.strip()], parts[2])

    for key in old_ids:
        if key not in lines:
            faults.append("no line for the old entry %s" % key)
    for key in lines:
        if key not in old_ids:
            faults.append("line %d: %s is no entry of the old status" % (lines[key][0], key))

    used_tests, used_questions, by_place = set(), set(), {}
    existing = {}

    def exists(relative):
        if relative not in existing:
            existing[relative] = read(relative) is not None
        return existing[relative]

    for key, (number, places, note) in lines.items():
        if not places:
            faults.append("line %d: %s names no place" % (number, key))
        for place in places:
            words = place.split()
            name = words[0]
            by_place[name] = by_place.get(name, 0) + 1
            if name in ("history", "code"):
                continue
            if name == "dropped":
                if not note:
                    faults.append("line %d: %s is dropped without a reason" % (number, key))
                continue
            relative = place_file(place)
            if relative is None:
                faults.append("line %d: %s names an unknown place '%s'" % (number, key, place))
                continue
            if not exists(relative):
                message = "line %d: %s names %s, which is not there" % (number, key, relative)
                (pending if pending_allowed and name in ("rule", "skill") else faults).append(message)
            if name == "FIELD-TESTS":
                for word in words[1:]:
                    if word == "watch":
                        continue
                    if word not in test_ids:
                        faults.append("line %d: %s names the field test %s, which is not in the list" % (number, key, word))
                    used_tests.add(word)
            elif name == "OPEN-QUESTIONS":
                for word in words[1:]:
                    if word not in question_ids:
                        faults.append("line %d: %s names the question %s, which is not in the list" % (number, key, word))
                    used_questions.add(word)
            elif len(words) > 1 and name in DOCUMENTS:
                faults.append("line %d: %s gives ids for %s, which has none" % (number, key, name))
        if key in marked:
            tracked = any(place.split()[0] in TRACKING for place in places)
            confirmed = re.search(r"\bround \d+", note) is not None
            if not tracked and not confirmed:
                faults.append("line %d: %s carried a mark of untested work, and names neither a place that tracks it "
                              "nor the round that confirmed it" % (number, key))

    for number, item, origin in new_items:
        words = item.split()
        if len(words) != 2 or words[0] not in ("FIELD-TESTS", "OPEN-QUESTIONS") or not origin:
            faults.append("line %d: a new item is 'new FIELD-TESTS X1 | where it comes from'" % number)
            continue
        if words[0] == "FIELD-TESTS":
            if words[1] not in test_ids:
                faults.append("line %d: the field test %s is not in the list" % (number, words[1]))
            used_tests.add(words[1])
        else:
            if words[1] not in question_ids:
                faults.append("line %d: the question %s is not in the list" % (number, words[1]))
            used_questions.add(words[1])

    for item in sorted(test_ids - used_tests):
        faults.append("the field test %s is reached from no line" % item)
    for item in sorted(question_ids - used_questions):
        faults.append("the question %s is reached from no line" % item)

    log_by_place = {}
    for number, place, phrase, reason in log_lines:
        if not place or not phrase:
            faults.append("line %d: a log line is 'log <place> | <phrase>'" % number)
            continue
        log_by_place[place.split()[0]] = log_by_place.get(place.split()[0], 0) + 1
        if place == "dropped":
            if not reason:
                faults.append("line %d: the log phrase '%s' is dropped without a reason" % (number, phrase))
            continue
        if not source_holds(phrase):
            faults.append("line %d: no source file holds the log phrase '%s'" % (number, phrase))
        if place == "code":
            continue
        relative = place_file(place)
        if relative is None:
            faults.append("line %d: unknown place '%s' for a log phrase" % (number, place))
            continue
        text = read(relative)
        if text is None:
            message = "line %d: the log phrase '%s' is to stand in %s, which is not there" % (number, phrase, relative)
            (pending if pending_allowed and place.split()[0] in ("rule", "skill") else faults).append(message)
        elif phrase not in text:
            faults.append("line %d: %s does not hold the log phrase '%s'" % (number, relative, phrase))

    letters = {}
    for key in old_ids:
        letters[key[0]] = letters.get(key[0], 0) + 1
    print("Old entries: %d (%s)" % (len(old_ids), ", ".join("%s %d" % pair for pair in sorted(letters.items()))))
    print("Lines: %d" % len(lines))
    print("Entries that carried a mark of untested work: %d" % len(marked))
    print("Places named, by kind: %s" % ", ".join("%s %d" % pair for pair in sorted(by_place.items())))
    print("Field tests in the list: %d, reached: %d" % (len(test_ids), len(test_ids & used_tests)))
    print("Open questions in the list: %d, reached: %d" % (len(question_ids), len(question_ids & used_questions)))
    print("Log phrases: %d (%s)" % (len(log_lines), ", ".join("%s %d" % pair for pair in sorted(log_by_place.items()))))
    for message in pending:
        print("PENDING  " + message)
    for message in faults:
        print("FAULT    " + message)
    if faults:
        print("NOT COUNTED OUT: %d faults" % len(faults))
        raise SystemExit(1)
    print("COUNTED OUT%s" % (", with %d places still to be written" % len(pending) if pending else ""))


if __name__ == "__main__":
    main()
