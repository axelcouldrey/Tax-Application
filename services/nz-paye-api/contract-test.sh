#!/usr/bin/env bash
# Contract tests: build the container image, run it, send it requests
# generated from openapi.yaml with Schemathesis, and fail if any response
# does not match the contract. Testing the image means we test exactly what
# would be deployed. The same command runs locally and in CI. Needs Docker.
set -euo pipefail

cd "$(dirname "$0")"

SCHEMATHESIS_IMAGE="schemathesis/schemathesis:4.34.4"
IMAGE="nz-paye-api:contract-test"
NAME="nz-paye-api-contract-test"
NETWORK="nz-paye-api-contract-test"
PORT="${PORT:-8080}"

cleanup() {
  docker rm --force "$NAME" >/dev/null 2>&1 || true
  docker network rm "$NETWORK" >/dev/null 2>&1 || true
}
trap cleanup EXIT
cleanup

echo "Building the image..."
docker build --quiet --tag "$IMAGE" . >/dev/null

# The API and Schemathesis share a private Docker network, so Schemathesis
# reaches the API by name on any OS. The port is also published on localhost
# so this script can check readiness.
docker network create "$NETWORK" >/dev/null

# --read-only: the container can't write to its own filesystem, as it will
# run in Kubernetes. If the app needed to write files, this would catch it.
echo "Starting the API container on port ${PORT}..."
docker run --detach --name "$NAME" --network "$NETWORK" --read-only \
  --publish "127.0.0.1:${PORT}:8080" "$IMAGE" >/dev/null

echo "Waiting for /health/ready..."
for _ in $(seq 1 30); do
  if curl --silent --fail "http://localhost:${PORT}/health/ready" >/dev/null; then
    break
  fi
  if [[ "$(docker inspect --format '{{.State.Running}}' "$NAME")" != "true" ]]; then
    echo "The API stopped before it was ready:"
    docker logs "$NAME"
    exit 1
  fi
  sleep 1
done

if ! curl --silent --fail "http://localhost:${PORT}/health/ready" >/dev/null; then
  echo "The API was not ready after 30 seconds:"
  docker logs "$NAME"
  exit 1
fi

# By default the generated requests are the same on every run, so a PR check
# never fails at random for a bug the PR didn't cause. EXPLORE=true uses
# random requests instead, to hunt for new bugs outside the PR gate.
generation_mode="--generation-deterministic"
if [[ "${EXPLORE:-false}" == "true" ]]; then
  generation_mode=""
fi

echo "Running Schemathesis against the contract..."
docker run --rm --network "$NETWORK" \
  --volume "$PWD/openapi.yaml:/spec/openapi.yaml:ro" \
  "$SCHEMATHESIS_IMAGE" \
  run /spec/openapi.yaml \
  --url "http://${NAME}:8080" \
  --checks all \
  $generation_mode
