#!/bin/sh
# The merge gate: clean Release build (analyzers run with warnings as errors),
# every test project on every target framework, then tools/ci-linux.sh (the GitHub
# Actions Linux job) in Linux Docker (tools/ci-local.sh).
#
#   sh tools/gate.sh              # everything
#   SKIP_LINUX=1 sh tools/gate.sh # Windows/host only, e.g. when Docker is not running
#
# Exit code is non-zero when any part fails. Summary lines are printed at the end.
set -u
cd "$(dirname "$0")/.." || exit 1
LOG="${TMPDIR:-/tmp}/bitflow-gate-$$"
mkdir -p "$LOG"
FAIL=0

dotnet build Xpleria.BitFlow.slnx -c Release --no-incremental > "$LOG/build.log" 2>&1 || FAIL=1
echo "build exit=$FAIL"
grep -E "^ +[0-9]+ (Warning|Error)\(s\)" "$LOG/build.log" | tail -2

# With Docker running here, the integration tests must run: a skip would hide a failure.
if docker info > /dev/null 2>&1; then export BITFLOW_REQUIRE_DOCKER=1; fi
dotnet test Xpleria.BitFlow.slnx -c Release --no-build > "$LOG/test.log" 2>&1 || FAIL=1
unset BITFLOW_REQUIRE_DOCKER
grep -E "Passed!|Failed!|Skipped!" "$LOG/test.log"

if [ "${SKIP_LINUX:-0}" = "1" ]; then
  echo "linux SKIPPED (SKIP_LINUX=1)"
else
  sh tools/ci-local.sh > "$LOG/linux.log" 2>&1 || FAIL=1
  grep -E "^ +[0-9]+ (Warning|Error)\(s\)|Passed!|Failed!|Skipped!|CI_LOCAL_EXIT" "$LOG/linux.log"
fi

echo "logs: $LOG"
echo "GATE_EXIT=$FAIL"
exit $FAIL
