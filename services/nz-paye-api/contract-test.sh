#!/usr/bin/env bash
# Contract tests: start the API, send it requests generated from openapi.yaml
# with Schemathesis, and fail if any response does not match the contract.
# The same command runs locally and in CI. Needs the .NET SDK and Docker.
set -euo pipefail

cd "$(dirname "$0")"

SCHEMATHESIS_IMAGE="schemathesis/schemathesis:4.34.4"
PORT="${PORT:-8080}"
OUTPUT_DIR="src/NzPayeApi/bin/Release/net10.0"

# In CI (Linux) the container shares the runner's network. On macOS
# (OrbStack or Docker Desktop) the container reaches the host by name.
if [[ "$(uname)" == "Linux" ]]; then
  docker_network="--network=host"
  api_host="localhost"
else
  docker_network="--network=bridge"
  api_host="host.docker.internal"
fi

echo "Building the API..."
dotnet build src/NzPayeApi --configuration Release --nologo --verbosity quiet

echo "Starting the API on port ${PORT} (Production settings)..."
api_log="$(mktemp)"
(cd "$OUTPUT_DIR" && ASPNETCORE_URLS="http://localhost:${PORT}" exec dotnet NzPayeApi.dll) >"$api_log" 2>&1 &
api_pid=$!

stop_api() {
  kill "$api_pid" 2>/dev/null || true
  wait "$api_pid" 2>/dev/null || true
  rm -f "$api_log"
}
trap stop_api EXIT

echo "Waiting for /health/ready..."
for _ in $(seq 1 30); do
  if curl --silent --fail "http://localhost:${PORT}/health/ready" >/dev/null; then
    break
  fi
  if ! kill -0 "$api_pid" 2>/dev/null; then
    echo "The API stopped before it was ready:"
    cat "$api_log"
    exit 1
  fi
  sleep 1
done

if ! curl --silent --fail "http://localhost:${PORT}/health/ready" >/dev/null; then
  echo "The API was not ready after 30 seconds:"
  cat "$api_log"
  exit 1
fi

echo "Running Schemathesis against the contract..."
docker run --rm "$docker_network" \
  --volume "$PWD/openapi.yaml:/spec/openapi.yaml:ro" \
  "$SCHEMATHESIS_IMAGE" \
  run /spec/openapi.yaml \
  --url "http://${api_host}:${PORT}" \
  --checks all
