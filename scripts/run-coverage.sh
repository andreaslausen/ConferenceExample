#!/usr/bin/env bash
# Runs the Domain unit tests and fails if the line or branch coverage of the Domain layer is below
# 100 %.
# The report is written to TestResults/coverage/report/index.html.
#
# Usage: ./scripts/run-coverage.sh
#   CONFIGURATION=Release NO_BUILD=true ./scripts/run-coverage.sh   # reuse an existing build (CI)
set -euo pipefail

REPO_ROOT=$(git rev-parse --show-toplevel)
cd "$REPO_ROOT"

CONFIGURATION="${CONFIGURATION:-Debug}"
OUTPUT="$REPO_ROOT/TestResults/coverage"
rm -rf "$OUTPUT"

# A Domain project without unit tests would not show up in the report at all, so it has to fail here.
mapfile -t DOMAIN_PROJECTS < <(find src/backend -name '*.Domain.csproj' | sort)
for PROJECT in "${DOMAIN_PROJECTS[@]}"; do
  TESTS="$(dirname "$PROJECT").UnitTests/$(basename "$PROJECT" .csproj).UnitTests.csproj"
  if [ ! -f "$TESTS" ]; then
    echo "❌ No unit test project for $PROJECT (expected $TESTS)" >&2
    exit 1
  fi
done

FAILED=0
mapfile -t TEST_PROJECTS < <(find src/backend -name '*.Domain.UnitTests.csproj' | sort)
for PROJECT in "${TEST_PROJECTS[@]}"; do
  dotnet test "$PROJECT" \
    --configuration "$CONFIGURATION" \
    ${NO_BUILD:+--no-build} \
    --collect:"XPlat Code Coverage" \
    --settings src/backend/coverage.runsettings \
    --results-directory "$OUTPUT/raw/$(basename "$PROJECT" .csproj)" || FAILED=1
done

dotnet reportgenerator \
  "-reports:$OUTPUT/raw/**/coverage.cobertura.xml" \
  "-targetdir:$OUTPUT/report" \
  "-reporttypes:Html;MarkdownSummaryGithub;TextSummary" \
  "-assemblyfilters:+ConferenceExample.*.Domain" \
  minimumCoverageThresholds:lineCoverage=100 \
  minimumCoverageThresholds:branchCoverage=100 || {
  echo "❌ Line or branch coverage of the Domain layer is below 100 %." >&2
  FAILED=1
}

cat "$OUTPUT/report/Summary.txt"
exit "$FAILED"
