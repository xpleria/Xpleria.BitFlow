#!/bin/sh
# Runs a bitbucket-pipelines.yml step locally in the pipeline's Docker image, on a
# clean copy of the working tree (no bin/obj/.git), so Linux-only failures such as
# file-name casing show up before a push.
#
#   sh tools/ci-local.sh            # step "Build and Test"
#   STEP="Inspect the code" sh tools/ci-local.sh
#
# Requires Docker. The script lines are read from bitbucket-pipelines.yml, so the
# local run cannot drift from the pipeline. Prints CI_LOCAL_EXIT=<code> last.
set -u
cd "$(dirname "$0")/.." || exit 1
STEP="${STEP:-Build and Test}"
IMAGE=$(awk '/^image:/ {print $2; exit}' bitbucket-pipelines.yml | tr -d '\r')

# Script lines of the named step: the "- " items under its "script:" key.
SCRIPT=$(tr -d '\r' < bitbucket-pipelines.yml | awk -v step="$STEP" '
  $0 ~ "name: " step "$" { found = 1; next }
  found && /^ *- step:/ { exit }
  found && /^ *script:/ { inscript = 1; next }
  found && inscript && /^ *[a-z]+:/ { inscript = 0 }
  found && inscript && /^ *- / { sub(/^ *- /, ""); print }')
if [ -z "$SCRIPT" ]; then
  echo "No script found for step '$STEP' in bitbucket-pipelines.yml"
  echo "CI_LOCAL_EXIT=2"
  exit 2
fi

ARCHIVE="${TMPDIR:-/tmp}/bitflow-ci-src-$$.tar"
tar --force-local -cf "$ARCHIVE" --exclude=.git --exclude=bin --exclude=obj \
  --exclude=outputs --exclude=TestResults --exclude=node_modules --exclude=.ref .

printf '%s\n' "set -ex" "mkdir -p /build && cd /build && tar -xf /src.tar" \
  "export BITBUCKET_CLONE_DIR=/build BITBUCKET_BUILD_NUMBER=0" "$SCRIPT" > "$ARCHIVE.sh"

docker run --rm \
  -v "$(cygpath -w "$ARCHIVE" 2>/dev/null || echo "$ARCHIVE"):/src.tar:ro" \
  -v "$(cygpath -w "$ARCHIVE.sh" 2>/dev/null || echo "$ARCHIVE.sh"):/ci.sh:ro" \
  "$IMAGE" sh /ci.sh
CODE=$?
rm -f "$ARCHIVE" "$ARCHIVE.sh"
echo "CI_LOCAL_EXIT=$CODE"
exit $CODE
