#!/usr/bin/env bash
# Breaking-change check: compare this branch's openapi.yaml with the version
# on the base branch, and fail if the change would break existing clients.
# The same command runs locally and in CI. Needs git and Docker.
set -euo pipefail

cd "$(dirname "$0")"

OASDIFF_IMAGE="tufin/oasdiff:v1.41.0"
BASE_REF="${BASE_REF:-origin/master}"

# "./openapi.yaml" is relative to this folder, so the script works unchanged
# in any service that copies it.
if ! git cat-file -e "${BASE_REF}:./openapi.yaml" 2>/dev/null; then
  echo "No openapi.yaml on ${BASE_REF}: this is a new contract, nothing to compare."
  exit 0
fi

base_dir="$(mktemp -d)"
trap 'rm -rf "$base_dir"' EXIT
git show "${BASE_REF}:./openapi.yaml" >"$base_dir/openapi.yaml"

echo "Comparing openapi.yaml with ${BASE_REF}..."
docker run --rm \
  --volume "$base_dir:/base:ro" \
  --volume "$PWD:/head:ro" \
  "$OASDIFF_IMAGE" \
  breaking /base/openapi.yaml /head/openapi.yaml \
  --fail-on ERR

echo "No breaking changes."
