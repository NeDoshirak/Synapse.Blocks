#!/usr/bin/env bash
# Run from any directory. The same checks run on pull requests and release tags.
set -euo pipefail
cd "$(dirname "$0")/.."
results_dir=${RESULTS_DIR:-"$PWD/artifacts/tests"}
mkdir -p "$results_dir"
results_dir=$(cd "$results_dir" && pwd)
printf '\n[1/4] Restore and build .NET solution\n'
dotnet restore Synapse.Blocks.slnx
dotnet build Synapse.Blocks.slnx --no-restore -c Release
printf '\n[2/4] Test .NET services, student client and core\n'
dotnet test Synapse.Blocks.slnx --no-build -c Release --results-directory "$results_dir" --logger trx
printf '\n[3/4] Install teacher client dependencies and lint\n'
cd frontend/teacher
npm ci --no-audit --no-fund
npm run lint
printf '\n[4/4] Test teacher client\n'
npm test -- --run --reporter=default --reporter=junit --outputFile.junit="$results_dir/teacher.xml"
