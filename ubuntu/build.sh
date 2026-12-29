#!/bin/bash
# Builds the Ubuntu version into dist/. Needs the .NET 10 SDK.
# VPET_ROOT can point to an existing clone of LorisYounger/VPet; otherwise the VPet submodule is downloaded (about 1 GB).
set -euo pipefail
cd "$(dirname "$(readlink -f "$0")")"
export PATH="$HOME/.dotnet:$PATH" DOTNET_CLI_TELEMETRY_OPTOUT=1
port=$(readlink -f ..)
if [ -z "${VPET_ROOT:-}" ]; then
    git -C "$port" submodule update --init --depth 1 --filter=blob:none -- VPet
fi
vpet=$(readlink -f "${VPET_ROOT:-$port/VPet}")
core=$vpet/VPet-Simulator.Windows/mod/0000_core
[ -d "$core" ] || { echo "Không thấy $core" >&2; exit 1; }

rm -rf dist/app
dotnet publish "$port/VPet-Simulator.MutiPlatform" -c Release -r linux-x64 --self-contained -p:VPetRoot="$vpet" -m:4 -o dist/app
rm -rf dist/app/mod
mkdir -p dist/app/mod
# Hard links avoid a second copy of 1.2 GB; install.sh makes the real copy.
cp -rl "$core" dist/app/mod/ 2>/dev/null || cp -r "$core" dist/app/mod/
cp -r lang/vi dist/app/mod/0000_core/lang/
for p in ChatAI NhacNho; do
    dotnet build "plugins/$p" -c Release -o "dist/app/mod/$p/plugin"
    cp "plugins/$p/info.lps" "dist/app/mod/$p/"
done
cp "$port/VPet-Simulator.MutiPlatform/Res/vpeticon.png" dist/app/vpet.png
cp "$port/LICENSE" dist/app/LICENSE
cp install.sh Setting.default.lps README.md dist/
echo "Xong. Cài đặt: $PWD/dist/install.sh"
