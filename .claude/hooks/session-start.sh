#!/bin/bash
# SessionStart hook for Claude Code cloud sessions: makes the repository buildable and testable.
#   - installs the .NET SDK and runtimes (the container has none)
#   - starts the Docker daemon (acceptance tests use Testcontainers, build-docs.sh uses Docker)
#   - restores the local dotnet tools (CSharpier, Stryker) and the frontend dependencies
set -euo pipefail

if [ "${CLAUDE_CODE_REMOTE:-}" != "true" ]; then
  exit 0
fi

cd "${CLAUDE_PROJECT_DIR:-.}"

DOTNET_DIR=/usr/local/dotnet
DOTNET_CHANNEL=11.0

# ── .NET ──────────────────────────────────────────────────────────────────────
# The SDK builds the solution; the GA runtimes are what the pinned tools (CSharpier) and the
# OpenAPI generator at build time ask for, so they are installed next to the SDK.
dotnet_hashes="$DOTNET_DIR/.session-start.sha256"
if ! sha256sum --check --status "$dotnet_hashes" 2>/dev/null; then
  rm -f "$dotnet_hashes"

  installer="$(mktemp)"
  curl -fsSL https://dot.net/v1/dotnet-install.sh -o "$installer"
  bash "$installer" --channel "$DOTNET_CHANNEL" --install-dir "$DOTNET_DIR" --no-path
  bash "$installer" --channel "$DOTNET_CHANNEL" --runtime dotnet --install-dir "$DOTNET_DIR" --no-path
  bash "$installer" --channel "$DOTNET_CHANNEL" --runtime aspnetcore --install-dir "$DOTNET_DIR" --no-path
  rm -f "$installer"

  ln -sf "$DOTNET_DIR/dotnet" /usr/local/bin/dotnet
  sha256sum .claude/hooks/session-start.sh > "$dotnet_hashes"
fi

export DOTNET_ROOT="$DOTNET_DIR"
export PATH="$DOTNET_DIR:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1

# Local dotnet tools from .config/dotnet-tools.json
tools_hashes="$HOME/.nuget/.session-start-tools.sha256"
if ! sha256sum --check --status "$tools_hashes" 2>/dev/null; then
  rm -f "$tools_hashes"
  dotnet tool restore
  mkdir -p "$(dirname "$tools_hashes")"
  sha256sum .claude/hooks/session-start.sh .config/dotnet-tools.json > "$tools_hashes"
fi

# ── Frontend ──────────────────────────────────────────────────────────────────
frontend_hashes=src/frontend/node_modules/.session-start.sha256
if ! sha256sum --check --status "$frontend_hashes" 2>/dev/null; then
  rm -f "$frontend_hashes"
  (cd src/frontend && npm install)
  sha256sum .claude/hooks/session-start.sh src/frontend/package.json src/frontend/package-lock.json \
    > "$frontend_hashes"
fi

# ── Docker daemon ─────────────────────────────────────────────────────────────
# Must run every session: a daemon does not survive into a new container.
if command -v dockerd >/dev/null && ! docker info >/dev/null 2>&1; then
  nohup dockerd > /var/log/dockerd.log 2>&1 &
  for _ in $(seq 1 30); do
    docker info >/dev/null 2>&1 && break
    sleep 1
  done
  docker info >/dev/null 2>&1 || echo "WARNING: Docker daemon did not start, see /var/log/dockerd.log" >&2
fi

# ── Environment for the session ───────────────────────────────────────────────
if [ -n "${CLAUDE_ENV_FILE:-}" ]; then
  {
    echo "export DOTNET_ROOT=$DOTNET_DIR"
    echo "export PATH=$DOTNET_DIR:\$PATH"
    echo "export DOTNET_CLI_TELEMETRY_OPTOUT=1"
  } >> "$CLAUDE_ENV_FILE"
fi
