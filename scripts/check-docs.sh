#!/usr/bin/env bash
# Builds the architecture documentation and fails if the result differs from what is in docs/,
# i.e. if src/documentation/ was changed without committing the rebuilt output. Requires Docker.
#
# Usage: ./scripts/check-docs.sh
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"

./build-docs.sh

# The footer carries the build time, so that line always differs and does not count.
without_build_time() { sed '/^Last updated /d'; }
if cmp -s <(git show :docs/index.html | without_build_time) <(without_build_time <docs/index.html); then
  git checkout -q -- docs/index.html
fi

# Compared with the index, so that staged but not yet committed output counts as up to date.
CHANGED=$(git diff --name-only -- docs && git ls-files --others --exclude-standard -- docs)
if [ -n "$CHANGED" ]; then
  echo "❌ docs/ is stale. Run ./build-docs.sh and commit these files:" >&2
  echo "$CHANGED" >&2
  echo "CI uses the newest Asciidoctor image; if yours is older, first run:" >&2
  echo "  docker pull asciidoctor/docker-asciidoctor" >&2
  exit 1
fi

echo "✅ docs/ matches src/documentation/."
