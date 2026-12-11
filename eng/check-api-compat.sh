#!/usr/bin/env bash
# Fails when the public API of the library breaks compatibility with the published 8.0.0 package.
#
# TEMPORARY CHECK. Remove this script, its step in .github/workflows/ci.yml and its docs after 10.1.0 is
# published. Then set <PackageValidationBaselineVersion>10.1.0</PackageValidationBaselineVersion> in the
# library csproj (a baseline of 8.0.0 does not work: the target framework changed from net8.0 to net10.0).
#
# Usage (from the repo root): eng/check-api-compat.sh
set -euo pipefail

BASELINE_VERSION="8.0.0"
# SHA-512 of the published 8.0.0 package (nuget.org). A published version never changes.
BASELINE_SHA512="780f477b1e1691d1accf4703aa03ac5c4f2f0a4be9b8d3f759f4ed9f825095b466837457b511feebf49461d1f0c2acfa1f44f986a9d89e64b223a76baa0e5081"
BASELINE_URL="https://api.nuget.org/v3-flatcontainer/infrastructure.data.dapper/${BASELINE_VERSION}/infrastructure.data.dapper.${BASELINE_VERSION}.nupkg"
DLL="Infrastructure.Data.Dapper.dll"

cd "$(dirname "$0")/.."
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

echo "Downloading baseline package ${BASELINE_VERSION}"
curl -fsSL "$BASELINE_URL" -o "$work/baseline.nupkg"
echo "${BASELINE_SHA512}  $work/baseline.nupkg" | sha512sum --check --status \
  || { echo "ERROR: SHA-512 of the ${BASELINE_VERSION} package does not match." >&2; exit 1; }
unzip -q "$work/baseline.nupkg" "lib/net8.0/${DLL}" -d "$work/old"

echo "Building the current library"
dotnet tool restore
dotnet build Infrastructure.Data.Dapper/Infrastructure.Data.Dapper.csproj \
  -c Release -o "$work/new" -p:CopyLocalLockFileAssemblies=true --nologo -v quiet

# References: build dependencies plus the .NET shared framework. Without them ApiCompat checks less.
fx="$(ls -d "$(dirname "$(dotnet --list-runtimes | grep -m1 'Microsoft.NETCore.App 10\.' | sed 's/.*\[\(.*\)\]/\1/')")"/Microsoft.NETCore.App/10.* | head -1)"
echo "Comparing with ${BASELINE_VERSION} (framework: ${fx})"
output="$(dotnet tool run apicompat -- \
  -l "$work/old/lib/net8.0/${DLL}" -r "$work/new/${DLL}" \
  --left-assembly-references "$work/new,$fx" --right-assembly-references "$work/new,$fx" 2>&1)" \
  || { echo "$output"; echo "ERROR: public API is not compatible with ${BASELINE_VERSION}." >&2; exit 1; }
echo "$output"
if grep -q "Could not resolve reference" <<<"$output"; then
  echo "ERROR: ApiCompat could not resolve all references; the check is incomplete." >&2
  exit 1
fi
