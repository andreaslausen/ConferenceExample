#!/usr/bin/env bash
# Runs Stryker.NET for the Domain unit test projects (the Domain layer only, per the test strategy)
# and fails below the mutation score required by stryker-config.json.
#
# Usage: ./scripts/run-mutation-tests.sh              # every *.Domain.UnitTests project
#        ./scripts/run-mutation-tests.sh <name>...    # only these, e.g. ConferenceExample.Talk.Domain.UnitTests
#        ./scripts/run-mutation-tests.sh --list       # print the project names (CI builds its matrix from it)
set -euo pipefail

REPO_ROOT=$(git rev-parse --show-toplevel)
cd "$REPO_ROOT"

# Found by name, so that a new project cannot be forgotten.
mapfile -t ALL_PROJECTS < <(find src/backend -name '*.Domain.UnitTests.csproj' -printf '%h\n' | sort)

if [ ${#ALL_PROJECTS[@]} -eq 0 ]; then
  echo "No *.Domain.UnitTests project found under src/backend." >&2
  exit 1
fi

if [ "${1:-}" = "--list" ]; then
  printf '%s\n' "${ALL_PROJECTS[@]##*/}"
  exit 0
fi

UNIT_TEST_PROJECTS=()
if [ $# -eq 0 ]; then
  UNIT_TEST_PROJECTS=("${ALL_PROJECTS[@]}")
else
  for NAME in "$@"; do
    MATCH=""
    for PROJECT in "${ALL_PROJECTS[@]}"; do
      if [ "${PROJECT##*/}" = "$NAME" ]; then MATCH="$PROJECT"; fi
    done
    if [ -z "$MATCH" ]; then
      echo "Unknown project '$NAME'. Known projects:" >&2
      printf '  %s\n' "${ALL_PROJECTS[@]##*/}" >&2
      exit 1
    fi
    UNIT_TEST_PROJECTS+=("$MATCH")
  done
fi

echo "🧬 Running Mutation Testing with Stryker.NET"
echo "=============================================="
echo ""

FAILED_PROJECTS=()
PASSED_PROJECTS=()

for PROJECT in "${UNIT_TEST_PROJECTS[@]}"; do
  echo ""
  echo "──────────────────────────────────────────────────────────────"
  echo "Running mutation tests for: $(basename "$PROJECT")"
  echo "──────────────────────────────────────────────────────────────"
  echo ""

  cd "$REPO_ROOT/$PROJECT"

  if dotnet stryker --config-file "$REPO_ROOT/stryker-config.json"; then
    PASSED_PROJECTS+=("$PROJECT")
    echo "✅ PASSED: $(basename "$PROJECT")"
  else
    FAILED_PROJECTS+=("$PROJECT")
    echo "❌ FAILED: $(basename "$PROJECT")"
  fi

  cd "$REPO_ROOT"
done

echo ""
echo "=============================================="
echo "📊 Mutation Testing Summary"
echo "=============================================="
echo ""
echo "Passed: ${#PASSED_PROJECTS[@]}/${#UNIT_TEST_PROJECTS[@]}"
echo "Failed: ${#FAILED_PROJECTS[@]}/${#UNIT_TEST_PROJECTS[@]}"
echo ""

if [ ${#PASSED_PROJECTS[@]} -gt 0 ]; then
  echo "✅ Passed Projects:"
  for PROJECT in "${PASSED_PROJECTS[@]}"; do
    echo "   - $(basename "$PROJECT")"
  done
  echo ""
fi

if [ ${#FAILED_PROJECTS[@]} -gt 0 ]; then
  echo "❌ Failed Projects:"
  for PROJECT in "${FAILED_PROJECTS[@]}"; do
    echo "   - $(basename "$PROJECT")"
  done
  echo ""
  echo "Mutation score threshold of 100% was not met for the above projects."
  exit 1
fi

echo "🎉 All mutation tests passed with 100% mutation score!"
