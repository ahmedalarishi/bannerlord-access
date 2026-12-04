"""Where a test run's time goes, by class and by test, from a TRX result file.

Write the result file with:
  dotnet test --logger "trx;LogFileName=run.trx" --results-directory <folder>

Usage:
  python tools/dev/test-times.py <file.trx> [how many slowest tests]

xunit runs classes side by side and the tests of one class one after another, so the
slowest class sets the time the whole suite takes by the clock.
"""
import collections
import re
import sys


def seconds(text):
    h, m, s = text.split(":")
    return int(h) * 3600 + int(m) * 60 + float(s)


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    path = sys.argv[1]
    top = int(sys.argv[2]) if len(sys.argv) > 2 else 15
    with open(path, "r", encoding="utf-8-sig") as f:
        text = f.read()

    results = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*duration="([^"]+)"[^>]*outcome="([^"]+)"', text)
    if not results:
        results = [(n, d, o) for d, n, o in re.findall(
            r'<UnitTestResult [^>]*duration="([^"]+)"[^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', text)]
    total = sum(seconds(d) for _, d, _ in results)
    print("%d results, %.1f s summed, outcomes: %s" % (
        len(results), total, dict(collections.Counter(o for _, _, o in results))))

    by_class = collections.defaultdict(lambda: [0.0, 0])
    for name, duration, _ in results:
        bare = name.split("(")[0]
        cls = bare.rsplit(".", 1)[0]
        by_class[cls][0] += seconds(duration)
        by_class[cls][1] += 1

    print("--- slowest classes")
    for cls, (time, count) in sorted(by_class.items(), key=lambda kv: -kv[1][0])[:12]:
        print("%7.1f s  %4d tests  %s" % (time, count, cls.replace("BannerlordAccess.Tests.", "")))

    print("--- slowest tests")
    for name, duration, _ in sorted(results, key=lambda r: -seconds(r[1]))[:top]:
        print("%7.2f s  %s" % (seconds(duration), name.replace("BannerlordAccess.Tests.", "")[:150]))

    quick = sum(1 for _, d, _ in results if seconds(d) < 0.05)
    print("--- %d of %d tests take under 50 ms" % (quick, len(results)))


if __name__ == "__main__":
    main()
