#!/usr/bin/env bash

# Appends the CRAP section to the quality PR comment, reading the report that
# `dotnet-crap analyze` produced. The metric itself is the tool's; this only selects which
# of its rows the comment shows and formats them.
#
# Scope is the production files the PR touched: a CRAP backlog of 40 methods is not
# actionable review feedback, whereas "the method you just edited is complex and
# uncovered" is. The full report ships as the `crap-report` artifact either way.
#
# Usage: crap-comment.sh <report.json> <changed-files.txt> <output.md> [repo] [sha]
#   [repo] [sha]  used to turn each row into a link to the exact line on GitHub

set -euo pipefail

REPORT="${1:-crap/crap-report.json}"
CHANGED="${2:-}"
OUT="${3:-coverage/comment.md}"
REPO="${4:-}"
SHA="${5:-}"

if [[ ! -f "$REPORT" ]]; then
    echo "No CRAP report at $REPORT — skipping section" >&2
    exit 0
fi

python3 - "$REPORT" "$CHANGED" "$OUT" "$REPO" "$SHA" <<'PY'
import json
from statistics import mean, median
import pathlib
import sys

report_path, changed_path, out_path = sys.argv[1], sys.argv[2], sys.argv[3]
repo = sys.argv[4] if len(sys.argv) > 4 else ""
sha = sys.argv[5] if len(sys.argv) > 5 else ""

report = json.loads(pathlib.Path(report_path).read_text())
threshold = report.get("threshold", 30)

changed = set()
changed_known = bool(changed_path) and pathlib.Path(changed_path).is_file()
if changed_known:
    changed = {
        line.strip().replace("\\", "/")
        for line in pathlib.Path(changed_path).read_text().splitlines()
        if line.strip()
    }


# Same filter as scripts/ai-precheck.sh and the CRAP gate in quality.yml. Test code is
# covered by nothing, so CRAP collapses to complexity squared there; generated migrations
# carry no coverage rows at all. Neither is a real breach.
GENERATED = ("/Migrations/", ".g.cs", ".Designer.cs")


def production(method):
    path = (method.get("filePath") or "").replace("\\", "/")
    return "/tests/" not in path and not any(part in path for part in GENERATED)


# crap-mark-unmatched.sh flags methods whose coverage the tool could not attribute.
# They read 0% and so score as complexity squared, which is not a real breach.
def scorable(method):
    return production(method) and method.get("coverageMatched", True)


def touched(method):
    # No list at all means the diff could not be read, so fall back to reporting
    # everything. An empty list is a real answer: this PR changed no C#.
    if not changed_known:
        return True
    if not changed:
        return False
    path = (method.get("filePath") or "").replace("\\", "/")
    return any(path.endswith(c) or c.endswith(path) for c in changed)


analysed = [m for m in report.get("methods", []) if scorable(m)]
unmatched = [m for m in report.get("methods", []) if production(m) and not m.get("coverageMatched", True)]
crappy = [m for m in analysed if m.get("isCrappy")]
scores = [m.get("crap", 0) for m in analysed] or [0]
in_diff = [m for m in crappy if touched(m)]
in_diff.sort(key=lambda m: -m.get("crap", 0))

badge = {"critical": "🔴", "high": "🟠", "medium": "🟡"}

lines = [
    "",
    "### 🧪 CRAP",
    "",
    f"`{len(analysed):,}` production methods analysed · "
    f"average **{mean(scores):.1f}** · median **{median(scores):.0f}** · "
    f"**{len(crappy)}** above the threshold of {threshold}."
    + (f" `{len(unmatched):,}` skipped, coverage not attributable." if unmatched else ""),
    "",
]

if not in_diff:
    lines += [
        "No C# changed in this pull request. ✅"
        if changed_known and not changed
        else "No method this PR touches exceeds the threshold. ✅",
        "",
    ]
else:
    lines += [
        f"#### {len(in_diff)} touched by this PR",
        "",
        "`CRAP = complexity² × (1 − coverage)³ + complexity` — high means **complex and",
        "under-tested**. Adding tests or simplifying both bring it down.",
        "",
        "| | CRAP | Method | Complexity | Coverage | File |",
        "| --- | ---: | --- | ---: | ---: | --- |",
    ]
    def row(method):
        name = f"{method.get('className', '?')}.{method.get('methodName', '?')}".replace("|", "\\|")
        full = (method.get("filePath") or "").replace("\\", "/")
        # The report holds absolute runner paths, so trim back to the repository root.
        rel = full.rsplit(f"{repo.split('/')[-1]}/", 1)[-1] if repo else full
        line_no = method.get("lineNumber", "")
        label = f"{rel.split('/')[-1]}:{line_no}"
        where = (
            f"[`{label}`](https://github.com/{repo}/blob/{sha}/{rel}#L{line_no})"
            if repo and sha
            else f"`{label}`"
        )
        return (
            f"| {badge.get(method.get('severity'), '⚪')} "
            f"| {method.get('crap', 0):.0f} "
            f"| `{name}` "
            f"| {method.get('complexity', 0)} "
            f"| {method.get('coverage', 0):.0%} "
            f"| {where} |"
        )

    lines += [row(m) for m in in_diff[:15]]
    lines.append("")

    if len(in_diff) > 15:
        lines += [
            f"<details><summary>{len(in_diff) - 15} more</summary>",
            "",
            "| | CRAP | Method | Complexity | Coverage | File |",
            "| --- | ---: | --- | ---: | ---: | --- |",
        ]
        lines += [row(m) for m in in_diff[15:]]
        lines += ["", "</details>", ""]

with pathlib.Path(out_path).open("a", encoding="utf-8") as handle:
    handle.write("\n".join(lines))

print(f"CRAP section appended: {len(in_diff)} touched, {len(crappy)} total above {threshold}")
PY
