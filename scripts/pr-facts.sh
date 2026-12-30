#!/usr/bin/env bash
# Collects the facts every pull request description has to state, straight from the diff:
# new/removed handlers, new/changed domain and integration events, changed API endpoints and database changes.
#
# Usage: ./scripts/pr-facts.sh [base-ref]      (default: origin/main; for a stacked PR pass its parent branch)
#
# The output is raw material for the PR template (.github/pull_request_template.md), not the
# description itself: the link "command handler -> domain event" and the reading of the database
# changes still have to be checked by hand (see .claude/skills/pr-description/SKILL.md).
set -euo pipefail

BASE="${1:-origin/main}"
cd "$(git rev-parse --show-toplevel)"

if ! git rev-parse --verify --quiet "$BASE" >/dev/null; then
  echo "Base '$BASE' not found. Run: git fetch origin main" >&2
  exit 1
fi

MERGE_BASE=$(git merge-base "$BASE" HEAD)
BACKEND='src/backend'

# Files changed since the merge base, committed or not (the PR is written before the final commit, too).
changed() { # <status-filter> <pathspec...>
  local filter="$1"
  shift
  git diff --name-only --diff-filter="$filter" "$MERGE_BASE" -- "$@"
}

kind_of() { # file name -> Command | Query | Event
  case "$1" in
    *CommandHandler.cs) echo "Command" ;;
    *QueryHandler.cs) echo "Query" ;;
    *) echo "Event" ;;
  esac
}

echo "# Facts for the PR description"
echo "# base: $BASE (merge base $(git rev-parse --short "$MERGE_BASE"))"
echo

# ── Handlers ───────────────────────────────────────────────────────────────────
echo "## Handlers"
handler_files() { # <status-filter>
  changed "$1" "$BACKEND" | grep -E '/I[A-Za-z0-9]+Handler\.cs$' | grep -v -E 'Tests' || true
}
HANDLERS=$(
  for status in A D; do
    label=$(if [ "$status" = A ]; then echo "new    "; else echo "removed"; fi)
    while IFS= read -r file; do
      [ -z "$file" ] && continue
      name=$(basename "$file" .cs)
      name="${name#I}"
      printf '%s\t%s\t%s   (%s)\n' "$label" "$(kind_of "$name.cs")" "$name" "$(dirname "$file" | sed "s#^$BACKEND/##")"
    done < <(handler_files "$status")
  done
)
if [ -n "$HANDLERS" ]; then sort -t$'\t' -k2,2 -k1,1 <<<"$HANDLERS"; echo "(columns: new/removed, Command/Query/Event, handler)"; else echo "(no handler added or removed)"; fi
echo
echo "## Domain events"
EVENT_RE='/Events/[A-Za-z0-9]+Event\.cs$'
EVENTS=$(
  for status in A M D; do
    label=$(case $status in A) echo "new    " ;; M) echo "changed" ;; D) echo "removed" ;; esac)
    while IFS= read -r file; do
      [ -z "$file" ] && continue
      printf '%s\t%s   (%s)\n' "$label" "$(basename "$file" .cs)" "$(echo "$file" | sed "s#^$BACKEND/##; s#/Events/.*##")"
    done < <(changed "$status" "$BACKEND" | grep -E "$EVENT_RE" | grep -v -E 'Tests' || true)
  done
)
echo "${EVENTS:-(no domain event added, changed or removed)}"
echo
# ── Integration events ─────────────────────────────────────────────────────────
echo "## Integration events"
CONTRACT_RE='/IntegrationEvents/(Published|Consumed)/[A-Za-z0-9]+\.cs$'
# Lines "<status> <Published|Consumed> <context> <event type>"; a moved file counts as removed and new.
CONTRACTS=$(
  git diff --name-status --no-renames "$MERGE_BASE" -- "$BACKEND" |
    while IFS=$'\t' read -r status file; do
      grep -q -E "$CONTRACT_RE" <<<"$file" || continue
      if [ "$status" = D ]; then content=$(git show "$MERGE_BASE:$file"); else content=$(cat "$file"); fi
      type=$(sed -n 's/.*EventType => "\([^"]*\)".*/\1/p' <<<"$content")
      [ -z "$type" ] && continue
      case $status in A) label="new    " ;; D) label="removed" ;; *) label="changed" ;; esac
      side=$(sed -E 's#.*/IntegrationEvents/([A-Za-z]+)/.*#\1#' <<<"$file")
      context=$(cut -d/ -f3 <<<"$file")
      printf '%s\t%s\t%s\t%s\n' "$label" "$side" "$context" "$type"
    done
)
contexts_of() { # <Published|Consumed> <event type>: the contexts that declare it now
  { grep -r -l -F "EventType => \"$2\"" "$BACKEND" --include='*.cs' || true; } |
    { grep "/IntegrationEvents/$1/" || true; } | cut -d/ -f3 | sort -u | paste -sd, -
}
if [ -z "$CONTRACTS" ]; then
  echo "(no integration event contract added, changed or removed)"
else
  while IFS= read -r type; do
    publisher=$(contexts_of Published "$type")
    consumers=$(contexts_of Consumed "$type")
    echo "$type   publisher: ${publisher:--}   consumers: ${consumers:--}"
    awk -F'\t' -v type="$type" '$4 == type { print "  " $1 "  " $2 " (" $3 ")" }' <<<"$CONTRACTS"
  done < <(cut -f4 <<<"$CONTRACTS" | sort -u)
fi
echo
echo "## Command handlers that were added or changed -> domain events (read from the aggregate methods they call; verify)"
CMD_FILES=$({ changed A "$BACKEND"; changed M "$BACKEND"; } | grep -E '/[A-Za-z0-9]+CommandHandler\.cs$' | grep -v -E '/I[A-Z][A-Za-z0-9]*\.cs$|Tests' | sort -u || true)
if [ -z "$CMD_FILES" ]; then
  echo "(no command handler changed)"
elif ! command -v python3 >/dev/null; then
  echo "python3 is not installed: trace each command handler to the aggregate method it calls and the events that raises."
else
  # shellcheck disable=SC2086
  python3 -I - $CMD_FILES <<'PY'
import re, sys, pathlib

# Aggregate methods per bounded context: method name -> events raised in its body (directly or via a private helper).
def aggregate_methods(domain_dir):
    methods = {}
    for f in pathlib.Path(domain_dir).rglob("*.cs"):
        text = f.read_text(encoding="utf-8-sig")
        if "RaiseEvent(" not in text:
            continue
        # split at member declarations on 4-space indentation
        parts = re.split(r"\n(?=    (?:public|internal|private|protected)[^\n]*\()", text)
        bodies = {}
        for part in parts:
            m = re.match(r"    (?:public|internal|private|protected)[^\n(]*?\b([A-Za-z0-9_]+)\(", part)
            if m:
                bodies.setdefault(m.group(1), "")
                bodies[m.group(1)] += part
        for name, body in bodies.items():
            events = set(re.findall(r"RaiseEvent\(\s*new\s+([A-Za-z0-9_]+)", body))
            helpers = set(re.findall(r"\b([A-Z][A-Za-z0-9_]+)\(", body)) & (set(bodies) - {name})
            methods[name] = (events, helpers)
    # resolve one level of helpers
    return {
        n: sorted(ev | {e for h in hp for e in methods.get(h, (set(), set()))[0]})
        for n, (ev, hp) in methods.items()
    }

cache = {}
for path in sys.argv[1:]:
    p = pathlib.Path(path)
    ctx = p.parts[2]  # src/backend/<Context>/...
    domain = next(pathlib.Path("src/backend", ctx).glob("*.Domain"), None)
    if domain is None:
        continue
    if ctx not in cache:
        cache[ctx] = aggregate_methods(domain)
    methods = cache[ctx]
    called = sorted(set(re.findall(r"\b[A-Za-z][A-Za-z0-9_]*\.([A-Z][A-Za-z0-9_]+)\(", p.read_text(encoding="utf-8-sig"))))
    hits = [(m, methods[m]) for m in called if methods.get(m)]
    name = p.stem
    if hits:
        for m, events in hits:
            print(f"{name}  ->  {', '.join(events)}   (via {m})")
    else:
        print(f"{name}  ->  ?   (no aggregate method with a raised event found, check by hand)")
PY
fi
echo

# ── API ────────────────────────────────────────────────────────────────────────
echo "## API endpoints (from openapi.json)"
if ! command -v jq >/dev/null; then
  echo "jq is not installed: compare openapi.json by hand (git diff $BASE -- openapi.json)."
else
  old=$(git show "$MERGE_BASE:openapi.json" 2>/dev/null || echo '{"paths":{}}')
  new=$(cat openapi.json)
  list() { jq -r '.paths | to_entries[] | .key as $p | .value | to_entries[]
                  | select(.key | test("^(get|put|post|delete|patch)$"))
                  | "\(.key | ascii_upcase) \($p)\t\(.value | tojson)"' <<<"$1"; }
  old_list=$(list "$old" | sort)
  new_list=$(list "$new" | sort)
  old_keys=$(cut -f1 <<<"$old_list" | sort)
  new_keys=$(cut -f1 <<<"$new_list" | sort)
  added=$(comm -13 <(echo "$old_keys") <(echo "$new_keys"))
  removed=$(comm -23 <(echo "$old_keys") <(echo "$new_keys"))
  both=$(comm -12 <(echo "$old_keys") <(echo "$new_keys"))
  changed_ops=""
  while IFS= read -r key; do
    [ -z "$key" ] && continue
    a=$(grep -F -m1 "$key"$'\t' <<<"$old_list" | cut -f2- || true)
    b=$(grep -F -m1 "$key"$'\t' <<<"$new_list" | cut -f2- || true)
    [ "$a" != "$b" ] && changed_ops="$changed_ops$key"$'\n'
  done <<<"$both"
  [ -n "$added" ] && sed 's/^/new      /' <<<"$added"
  [ -n "$removed" ] && sed 's/^/removed  /' <<<"$removed"
  [ -n "$changed_ops" ] && sed '/^$/d; s/^/changed  /' <<<"$changed_ops"
  if [ -z "$added$removed$changed_ops" ]; then echo "(no endpoint changed)"; fi
  echo "(\"changed\" = parameters, request/response schemas or status codes differ; see: git diff $BASE -- openapi.json)"
fi
echo

# ── Database ───────────────────────────────────────────────────────────────────
echo "## Database (MongoDB)"
echo "# Collections and indexes (added '+' / removed '-' lines in the persistence code):"
git diff -U0 "$MERGE_BASE" -- "$BACKEND" ':!*/Tests/*' ':!*UnitTests*' |
  grep -E '^[+-][^+-].*(GetCollection<|CollectionName|CreateIndex|IndexKeys|DropIndex|CreateIndexModel|ExpireAfter|\.Indexes\.)' |
  sed 's/^\(.\)[[:space:]]*/\1 /' || echo "(none)"
echo
echo "# Stored document shapes (documents / read models / replicas) and the event store that changed:"
changed AMD "$BACKEND" | grep -E '(Document|StoredEvent|StoredUser|OutboxEntry)\.cs$' | grep -v -E 'Tests' |
  sed "s#^$BACKEND/#  #" || echo "(none)"
echo "# Event shape changes are database changes, too: they are the stored events (see 'Domain events' above)."
echo
echo "## Size of the diff"
git diff --stat=100 "$MERGE_BASE" | tail -n 1
