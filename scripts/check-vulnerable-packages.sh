#!/usr/bin/env bash
# Fails if a NuGet package of the solution, direct or transitive, has a known vulnerability.
#
# Usage: ./scripts/check-vulnerable-packages.sh   (needs jq)
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"
SOLUTION=src/backend/ConferenceExample.sln

# Without the audit, which would stop the restore at the first finding (warnings are errors) and
# leave no report that lists all of them.
dotnet restore "$SOLUTION" -p:NuGetAudit=false

# "dotnet list package" exits with 0 even if it finds something, so the report decides.
REPORT=$(dotnet list "$SOLUTION" package --vulnerable --include-transitive --no-restore --format json) || {
  echo "$REPORT" >&2
  exit 1
}

PROBLEMS=$(jq -r '.problems[]? | .text' <<<"$REPORT")
if [ -n "$PROBLEMS" ]; then
  echo "❌ The scan could not be completed:" >&2
  echo "$PROBLEMS" >&2
  exit 1
fi

FINDINGS=$(jq -r '
  .projects[]
  | (.path | split("/") | last) as $project
  | .frameworks[]?
  | ((.topLevelPackages // []) + (.transitivePackages // []))[]
  | . as $package
  | .vulnerabilities[]?
  | "\($project): \($package.id) \($package.resolvedVersion) (\(.severity)) \(.advisoryurl)"
' <<<"$REPORT")

if [ -n "$FINDINGS" ]; then
  echo "❌ Vulnerable NuGet packages:" >&2
  echo "$FINDINGS" >&2
  exit 1
fi

echo "✅ No known vulnerabilities in the NuGet packages of $SOLUTION."
