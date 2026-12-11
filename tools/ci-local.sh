#!/bin/sh
# Runs tools/ci-linux.sh (the commands GitHub Actions runs) in the .NET SDK Linux image,
# on a clean copy of the working tree (no bin/obj/.git), so Linux-only failures such as
# file-name casing show up before a push. Docker is not available inside the container,
# so the Docker integration tests skip there; the host run of tools/gate.sh covers them.
#
#   sh tools/ci-local.sh
#
# Requires Docker. Prints CI_LOCAL_EXIT=<code> last.
set -u
cd "$(dirname "$0")/.." || exit 1
IMAGE="mcr.microsoft.com/dotnet/sdk:10.0"

ARCHIVE="${TMPDIR:-/tmp}/bitflow-ci-src-$$.tar"
tar --force-local -cf "$ARCHIVE" --exclude=.git --exclude=bin --exclude=obj \
  --exclude=outputs --exclude=TestResults --exclude=test-results --exclude=node_modules --exclude=.ref .

docker run --rm \
  -v "$(cygpath -w "$ARCHIVE" 2>/dev/null || echo "$ARCHIVE"):/src.tar:ro" \
  "$IMAGE" sh -c "mkdir -p /build && cd /build && tar -xf /src.tar && CI=true sh tools/ci-linux.sh"
CODE=$?
rm -f "$ARCHIVE"
echo "CI_LOCAL_EXIT=$CODE"
exit $CODE
