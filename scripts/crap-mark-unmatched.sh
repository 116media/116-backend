#!/usr/bin/env bash
# Marks CRAP methods whose coverage the tool failed to attribute.
#
# crap4dotnet matches methods to coverage rows by name. It misses shapes the compiler
# renames: top-level statements become <Main>$, iterators and async bodies move into
# state machines, expression-tree lambdas live in display classes. Those read as 0%
# coverage and so score as complexity squared, which is how a tested method lands at
# CRAP 182. A method whose own lines are hit but which reports 0% was not matched, and
# scoring it invents a breach.
#
# Usage: crap-mark-unmatched.sh <crap-report.json> [coverage-root]
# Rewrites the report in place, adding "coverageMatched": false to those methods.
set -uo pipefail

REPORT="${1:?usage: crap-mark-unmatched.sh <crap-report.json> [coverage-root]}"
COVERAGE_ROOT="${2:-coverage}"

REPORT="$REPORT" COVERAGE_ROOT="$COVERAGE_ROOT" python3 <<'PY'
import glob, json, os, pathlib, xml.etree.ElementTree as ET
from collections import defaultdict

report_path = pathlib.Path(os.environ["REPORT"])
root_dir = os.environ["COVERAGE_ROOT"]

hits = defaultdict(dict)
for rep in glob.glob(f"{root_dir}/**/coverage.cobertura.xml", recursive=True):
    tree = ET.parse(rep).getroot()
    base = ([s.text for s in tree.iter("source")] or [""])[0].rstrip("/")
    for klass in tree.iter("class"):
        path = os.path.relpath(f"{base}/{klass.get('filename', '')}", os.getcwd())
        for line in klass.iter("line"):
            number, hit = int(line.get("number")), int(line.get("hits", 0))
            hits[path][number] = max(hits[path].get(number, 0), hit)

if not hits:
    print("no coverage reports found, nothing to mark")
    raise SystemExit(0)

report = json.loads(report_path.read_text())
methods = report.get("methods", [])

resolved = {}
def resolve(file_path):
    file_path = (file_path or "").replace("\\", "/")
    if file_path not in resolved:
        resolved[file_path] = next(
            (p for p in hits if file_path.endswith(p) or p.endswith(file_path)), None
        )
    return resolved[file_path]

# A method runs until the next one declared in the same file.
by_file = defaultdict(list)
for method in methods:
    by_file[method.get("filePath")].append(method)
span = {}
for file_methods in by_file.values():
    file_methods.sort(key=lambda m: m.get("lineNumber") or 0)
    for index, method in enumerate(file_methods):
        start = method.get("lineNumber") or 0
        following = file_methods[index + 1 :]
        end = (following[0].get("lineNumber") or 10**9) if following else 10**9
        span[id(method)] = (start, end)

marked = 0
for method in methods:
    if (method.get("coverage") or 0) != 0:
        continue
    path = resolve(method.get("filePath"))
    if not path:
        continue
    start, end = span[id(method)]
    if any(hit > 0 for number, hit in hits[path].items() if start <= number < end):
        method["coverageMatched"] = False
        marked += 1

report_path.write_text(json.dumps(report, indent=2))
print(f"{marked} method(s) marked as unmatched out of {len(methods)}")
PY
