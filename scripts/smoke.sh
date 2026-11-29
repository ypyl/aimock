#!/usr/bin/env bash
# Proves the published package works: installs the given version into a
# throwaway ASP.NET Core app, mounts the endpoints, and asks for an answer.
#
#   bash scripts/smoke.sh <version> [package-source]
#
# The source defaults to nuget.org. The rehearsal runs it against a local
# folder feed, before anything is published.
#
# Exit status: 0 when the package installs and serves, 1 otherwise.

set -uo pipefail

version=${1:-}
source_url=${2:-https://api.nuget.org/v3/index.json}
if [[ -z "$version" ]]; then
  echo "usage: bash scripts/smoke.sh <version> [package-source]" >&2
  exit 1
fi

root=$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)
work="$root/.tmp/smoke-$RANDOM$RANDOM"
port=$((5200 + RANDOM % 200))
mkdir -p "$work"
trap 'rm -rf "$work"' EXIT

fail() { printf 'smoke: FAIL %s\n' "$*" >&2; exit 1; }

printf 'smoke: Aimock %s from %s\n' "$version" "$source_url"

dotnet new web --output "$work/app" --force >/dev/null 2>&1 || fail "could not scaffold a consumer app"

cd "$work/app" || fail "could not enter the consumer app"
dotnet add package Aimock --version "$version" --source "$source_url" >"$work/add.log" 2>&1 \
  || { cat "$work/add.log"; fail "package $version did not install from $source_url"; }

cat > Program.cs <<'EOF'
using Aimock;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddAimock();
var app = builder.Build();
app.MapAimock();
app.Run();
EOF

dotnet build >"$work/build.log" 2>&1 || { tail -20 "$work/build.log"; fail "the consumer app did not build"; }

dotnet run --no-build --urls "http://127.0.0.1:$port" >"$work/run.log" 2>&1 &
server=$!
cleanup() {
  kill "$server" 2>/dev/null
  wait "$server" 2>/dev/null
  # The server keeps its output folder open on Windows; retry before giving up.
  for _ in 1 2 3 4 5; do
    rm -rf "$work" 2>/dev/null && return 0
    sleep 0.5
  done
}
trap cleanup EXIT

for _ in $(seq 1 40); do
  curl -fsS "http://127.0.0.1:$port/healthz" >/dev/null 2>&1 && break
  sleep 0.5
done

health=$(curl -fsS "http://127.0.0.1:$port/healthz" 2>/dev/null) || fail "healthz did not answer"
answer=$(curl -fsS -X POST "http://127.0.0.1:$port/v1/chat/completions" \
  -H 'Content-Type: application/json' \
  -d '{"model":"gpt-4o-mini","messages":[{"role":"user","content":"smoke ping"}]}' 2>/dev/null) \
  || fail "chat completions did not answer"

printf '%s' "$answer" | grep -q 'smoke ping' || fail "the answer did not carry the request"
printf 'smoke: healthz %s\n' "$health"
printf 'smoke: chat    %s\n' "$(printf '%s' "$answer" | cut -c1-120)..."
printf 'smoke: ok\n'
