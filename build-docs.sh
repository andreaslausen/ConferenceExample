#!/usr/bin/env bash
set -euo pipefail

REPO_ROOT=$(git rev-parse --show-toplevel)
DOCS_SOURCE="$REPO_ROOT/src/documentation"
DOCS_OUTPUT="$REPO_ROOT/docs"

mkdir -p "$DOCS_OUTPUT"

# Pinned, because CI compares the committed docs/ with a fresh build (scripts/check-docs.sh): a new
# image release would otherwise change the output without any change in this repository.
ASCIIDOCTOR_IMAGE="asciidoctor/docker-asciidoctor:1.108.0@sha256:66041d57c25cec8b54cbf8b13141a83c3cb4768d41ccb3683cab28271c6775df"

echo "Building architecture documentation with Asciidoctor..."

# Asciidoctor derives "Last updated" from the mtime of the input file, which is merely the time
# of the last checkout of arc42-template.adoc (the chapters are includes and do not count).
# Set the build time (UTC) explicitly instead.
BUILD_DATE=$(date -u +%Y-%m-%d)
BUILD_TIME=$(date -u +"%H:%M:%S UTC")

docker run --rm \
  -v "$DOCS_SOURCE":/documents \
  -v "$DOCS_OUTPUT":/output \
  "$ASCIIDOCTOR_IMAGE" \
  asciidoctor \
    --out-file /output/index.html \
    -r asciidoctor-diagram \
    -a "docdate=$BUILD_DATE" \
    -a "doctime=$BUILD_TIME" \
    /documents/arc42-template.adoc

# Copy images to docs output (replace entire folder to remove deleted files)
if [ -d "$DOCS_SOURCE/images" ] && [ "$(ls -A "$DOCS_SOURCE/images" 2>/dev/null)" ]; then
  echo "Copying images..."
  rm -rf "$DOCS_OUTPUT/images"
  cp -r "$DOCS_SOURCE/images" "$DOCS_OUTPUT/images"
fi

echo "Documentation built successfully: $DOCS_OUTPUT/index.html"
