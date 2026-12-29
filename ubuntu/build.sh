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
for p in ChatAI NhacNho HanhDong; do
    dotnet build "plugins/$p" -c Release -o "dist/app/mod/$p/plugin"
    cp "plugins/$p/info.lps" "dist/app/mod/$p/"
done

# Speech models and yt-dlp for the Chat AI plugin, about 125 MB. Kept in the cache, checked against known sums.
cache=${XDG_CACHE_HOME:-$HOME/.cache}/vpet-voice voice=dist/app/mod/ChatAI/voice
mkdir -p "$cache" "$voice/asr" "$voice/tts"
fetch() { # url sha256
    local file=$cache/${1##*/}
    echo "$2  $file" | sha256sum --check --status 2>/dev/null && return
    curl -fL --retry 3 -o "$file.part" "$1"
    echo "$2  $file.part" | sha256sum --check --quiet
    mv "$file.part" "$file"
}
sherpa=https://github.com/k2-fsa/sherpa-onnx/releases/download
fetch $sherpa/asr-models/sherpa-onnx-zipformer-vi-int8-2025-04-20.tar.bz2 48d0fdc9b3515eb9b00c4dfec2883207ee5ebe5c95b1959e7afce87fc3391938
fetch $sherpa/tts-models/vits-piper-vi_VN-vais1000-medium-int8.tar.bz2 60e8b82a27cfb9bfa527f5789f0879d02ec73a7397659973b937c823c326d5dd
fetch $sherpa/asr-models/silero_vad.int8.onnx c36d490aff5ab924ca6c7aeec4d8f6bd3d22db6fa17611b9c5b17eae58ac3a20
fetch https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp_linux 57fb976d662123be366065e364f0f4a8924007c2988c7b1ca3b309201333cc7a
tar xjf "$cache"/sherpa-onnx-zipformer-vi-int8-2025-04-20.tar.bz2 -C "$voice/asr" --strip-components=1 --exclude=test_wavs
python3 -I plugins/ChatAI/bpe-vocab.py "$voice/asr/bpe.model" > "$voice/asr/bpe.vocab"
cp plugins/ChatAI/hotwords.txt "$voice/asr/"
tar xjf "$cache"/vits-piper-vi_VN-*.tar.bz2 -C "$voice/tts" --strip-components=1
cp "$cache/silero_vad.int8.onnx" "$voice/vad.onnx"
install -m 755 "$cache/yt-dlp_linux" "$voice/yt-dlp"

cp "$port/VPet-Simulator.MutiPlatform/Res/vpeticon.png" dist/app/vpet.png
cp "$port/LICENSE" dist/app/LICENSE
cp install.sh Setting.default.lps README.md dist/
echo "Xong. Cài đặt: $PWD/dist/install.sh"
