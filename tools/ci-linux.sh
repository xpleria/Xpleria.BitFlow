#!/bin/sh
# The Linux build-and-test commands, shared by GitHub Actions (.github/workflows/ci.yml)
# and the local Docker run (tools/ci-local.sh), so the two cannot drift.
# Runs from the repository root. Needs the .NET 10 SDK; installs the ASP.NET Core 8
# runtime next to it when missing (the net8.0 test targets, incl. SignalR, need it).
set -ex
cd "$(dirname "$0")/.."

if ! dotnet --list-runtimes | grep -q "Microsoft.AspNetCore.App 8\."; then
  curl -sSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --runtime aspnetcore --channel 8.0 --install-dir "$(dirname "$(readlink -f "$(command -v dotnet)")")"
fi
dotnet --list-runtimes

dotnet restore Xpleria.BitFlow.slnx
dotnet build Xpleria.BitFlow.slnx --no-restore --configuration Release
dotnet test Xpleria.BitFlow.slnx --no-build --configuration Release \
  --logger "trx;LogFilePrefix=results" --results-directory test-results
