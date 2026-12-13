#!/usr/bin/env bash
# Smoke-tests a compiled mdsharp executable (PROJECT.md "Compiled executable smoke tests").
# Usage: build/smoke.sh path/to/mdsharp
set -euo pipefail

bin="$(cd "$(dirname "$1")" && pwd)/$(basename "$1")"
repo="$(cd "$(dirname "$0")/.." && pwd)"
# The work directory is left in the system temp directory for inspection.
work="$(mktemp -d)"

fail() { echo "smoke: FAIL: $*" >&2; exit 1; }
pass() { echo "smoke: ok: $*"; }

# An isolated home and cache, and a browser stub that records the URL it receives.
export HOME="$work/home" XDG_CACHE_HOME="$work/home/.cache" STUB_LOG="$work/stub.log"
mkdir -p "$HOME" "$work/doc"
cat > "$work/browser-stub" <<'STUB'
#!/bin/sh
printf '%s\n' "$1" >> "$STUB_LOG"
sleep 0.3
STUB
chmod +x "$work/browser-stub"
export BROWSER="$work/browser-stub"

cp "$repo/tests/fixtures/smoke.md" "$work/doc/smoke.md"
cp -R "$repo/tests/fixtures/images" "$work/doc/images"

# 1. The executable starts.
grep -Eq '^mdsharp [0-9]+\.[0-9]+\.[0-9]+' <<< "$("$bin" --version)" || fail "--version"
pass "starts: $("$bin" --version)"

# 2. It renders the fixture. Watch for listeners while the browser stub runs.
cd "$work/doc"
"$bin" smoke.md > "$work/stdout" 2> "$work/stderr" &
pid=$!
for _ in $(seq 1 100); do [ -s "$STUB_LOG" ] && break; sleep 0.05; done
if command -v lsof > /dev/null; then
  listeners="$(lsof -nP -a -i -p "$pid" 2> /dev/null || true)"
  [ -z "$listeners" ] || fail "mdsharp has network sockets open: $listeners"
  pass "no network sockets while opening"
fi
status=0
wait "$pid" || status=$?
[ "$status" -eq 0 ] || fail "exit code $status: $(cat "$work/stderr")"
[ ! -s "$work/stderr" ] || fail "unexpected stderr: $(cat "$work/stderr")"
out="$(cat "$work/stdout")"
[ -f "$out" ] || fail "printed path is not a file: $out"
pass "generated $out"

html="$(cat "$out")"
has() { grep -q -- "$1" <<< "$html" || fail "missing $2"; }

# 3 and 4. The highlighter and Mermaid engine ran, and GFM rendered.
has '<table>' "GFM table"
has 'type="checkbox"' "task list"
has '<del>strikethrough</del>' "strikethrough"
has 'markdown-alert-note' "alert"
has '🚀' "emoji"
has 'data:image/svg+xml;base64,' "embedded image"
has '<span class="hl' "highlighted code"
has '<div class="mdsharp-diagram">' "Mermaid diagram"
has '<svg' "inline SVG"
has "Content-Security-Policy" "CSP"
if grep -qi '<script' <<< "$html"; then fail "page contains a script"; fi
pass "GFM, highlighted code, and Mermaid SVG present"

# 5. The browser opener was intercepted with the file URL.
[ -s "$STUB_LOG" ] || fail "browser stub was not called"
[ "$(wc -l < "$STUB_LOG" | tr -d ' ')" = "1" ] || fail "stub called $(wc -l < "$STUB_LOG") times"
grep -q "^file://.*/smoke.html$" "$STUB_LOG" || fail "stub got $(cat "$STUB_LOG")"
pass "browser stub received $(cat "$STUB_LOG")"

# 6. Nothing is left running.
sleep 0.5
if pgrep -f "$work" > /dev/null; then fail "processes left running: $(pgrep -fl "$work")"; fi
pass "no processes left running"

# Error paths: input error (2) opens nothing; --no-open opens nothing.
: > "$STUB_LOG"
status=0; "$bin" missing.md 2> /dev/null || status=$?
[ "$status" -eq 2 ] || fail "missing file gave exit $status, expected 2"
"$bin" --no-open smoke.md > /dev/null
[ ! -s "$STUB_LOG" ] || fail "browser opened after an input error or with --no-open"
pass "exit 2 for input errors; --no-open does not open"

echo "smoke: PASS"
