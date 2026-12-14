#!/usr/bin/env bash
# Benchmarks a compiled mdsharp executable on the benchmark document (PROJECT.md "Performance").
# Measures the warm run from process start until the browser opener has been spawned and has
# returned, using a $BROWSER that exits immediately.
#
# Fails when the mean is above 300 ms, or more than 20% above the baseline in build/bench-baseline.txt.
# --report-only prints the result and never fails, for shared CI runners too noisy for either
# check; on GitHub Actions it also writes the result to the job summary.
# Usage: build/bench.sh path/to/mdsharp [--update-baseline | --report-only]
set -euo pipefail

bin="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
repo="$(cd "$(dirname "$0")/.." && pwd)"
baseline_file="$repo/build/bench-baseline.txt"
budget_ms=300
work="$(mktemp -d)"

export HOME="$work/home" XDG_CACHE_HOME="$work/home/.cache" BROWSER=true
mkdir -p "$HOME"
cp "$repo/tests/fixtures/bench/benchmark.md" "$work/benchmark.md"

hyperfine --shell=none --warmup 5 --runs 30 --export-csv "$work/bench.csv" \
  "$bin $work/benchmark.md" > /dev/null

# Read the mean and standard deviation by column name: older hyperfine versions call them
# "mean" and "stddev", newer ones "time_wall_clock_mean" and "time_wall_clock_stddev". Both are in seconds.
column_ms() {
  awk -F, -v want="$1" '
    NR == 1 { for (i = 1; i <= NF; i++) if ($i == want || $i == "time_wall_clock_" want) col = i }
    NR == 2 { printf "%.1f", $col * 1000 }' "$work/bench.csv"
}
mean_ms="$(column_ms mean)"
stddev_ms="$(column_ms stddev)"
echo "bench: mean ${mean_ms} ms ± ${stddev_ms} ms (budget ${budget_ms} ms)"

if [ "${2:-}" = "--report-only" ]; then
  if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
    echo "Benchmark: mean ${mean_ms} ms ± ${stddev_ms} ms (target ${budget_ms} ms on macOS arm64; not enforced on shared runners)" >> "$GITHUB_STEP_SUMMARY"
  fi
  exit 0
fi

if [ "${2:-}" = "--update-baseline" ]; then
  echo "$mean_ms" > "$baseline_file"
  echo "bench: baseline updated to ${mean_ms} ms"
  exit 0
fi

status=0
if awk -v m="$mean_ms" -v b="$budget_ms" 'BEGIN { exit !(m > b) }'; then
  echo "bench: FAIL: ${mean_ms} ms is over the ${budget_ms} ms budget" >&2
  status=1
fi

baseline_ms="$(tr -d '[:space:]' < "$baseline_file")"
limit_ms="$(awk -v b="$baseline_ms" 'BEGIN { printf "%.1f", b * 1.2 }')"
echo "bench: baseline ${baseline_ms} ms, regression limit ${limit_ms} ms"
if awk -v m="$mean_ms" -v l="$limit_ms" 'BEGIN { exit !(m > l) }'; then
  echo "bench: FAIL: ${mean_ms} ms is more than 20% above the baseline" >&2
  status=1
fi

[ "$status" -eq 0 ] && echo "bench: PASS"
exit "$status"
