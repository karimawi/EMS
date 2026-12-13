#!/usr/bin/env bash
# Vercel's build step for the browser demo (vercel.json runs it). Vercel's build machines don't come with .NET, so it
# installs the SDK and the WebAssembly build tools first, then publishes src/Ems.Demo to artifacts/demo. Vercel serves
# its wwwroot folder as plain files.
set -euo pipefail
cd "$(dirname "$0")/../.."

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
# The build machine may not have ICU, and the SDK can do without it. This doesn't change anything in the demo itself.
# Culture names still have to be accepted, or every language a package's resources come in is reported as unknown.
export DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1 DOTNET_SYSTEM_GLOBALIZATION_PREDEFINED_CULTURES_ONLY=false

if ! dotnet --list-sdks 2>/dev/null | grep -q '^10\.'; then
  curl --fail --silent --show-error --location https://dot.net/v1/dotnet-install.sh --output /tmp/dotnet-install.sh
  bash /tmp/dotnet-install.sh --channel 10.0 --install-dir "$DOTNET_ROOT"
fi
dotnet --version

dotnet workload install wasm-tools

# Vercel compresses what it serves by itself, so the build skips writing its own .br and .gz copies of every file.
rm -rf artifacts/demo
dotnet publish src/Ems.Demo/Ems.Demo.csproj --configuration Release --output artifacts/demo -p:CompressionEnabled=false
