#!/bin/bash
# Installs or updates VPet for the current user. Saves and settings are kept.
set -euo pipefail
here=$(dirname "$(readlink -f "$0")")
data=${XDG_DATA_HOME:-$HOME/.local/share}
app=$data/VPet

[ -x "$here/app/VPet-Simulator.MutiPlatform" ] || { echo "Không thấy $here/app, hãy chạy build.sh trước." >&2; exit 1; }
if pgrep -u "$(id -u)" -f "^$app/VPet-Simulator.MutiPlatform" >/dev/null; then
    echo "VPet đang chạy. Hãy thoát VPet rồi cài lại." >&2; exit 1
fi

# The game keeps its saves in its own folder, so nothing is ever deleted here.
mkdir -p "$app" "$data/applications"
# The game keeps new plugins off. One that comes with an update is turned on once; turning it off later is respected.
if [ -e "$app/Setting.lps" ] && [ ! -e "$app/mod/HanhDong" ]; then
    sed -i -E '/hanhdong:/!s/^(onmod|passmod):\|/&hanhdong:|/' "$app/Setting.lps"
fi
cp -r --remove-destination "$here/app/." "$app/"
[ -e "$app/Setting.lps" ] || cp "$here/Setting.default.lps" "$app/Setting.lps"

# flock: a second click must not start a second game on the same save file.
cat > "$data/applications/vpet.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=VPet
Comment=Thú cưng ảo trên màn hình
Exec=flock -n "$app/.lock" "$app/VPet-Simulator.MutiPlatform"
Path=$app
Icon=$app/vpet.png
Categories=Game;
Terminal=false
DESKTOP

desktop=$(xdg-user-dir DESKTOP 2>/dev/null || true)
if [ -d "$desktop" ] && [ "$desktop" != "$HOME" ]; then
    install -m 755 "$data/applications/vpet.desktop" "$desktop/vpet.desktop"
    # Without this GNOME shows the icon but refuses to start it.
    gio set "$desktop/vpet.desktop" metadata::trusted true ||
        echo "Nhấp chuột phải vào biểu tượng VPet trên Desktop và chọn Allow Launching."
fi

echo "Đã cài vào $app. Mở bằng biểu tượng VPet trên Desktop hoặc trong danh sách ứng dụng."
echo "Hoạt ảnh thuộc bản quyền nhóm VUP-Simulator, nguồn: https://github.com/LorisYounger/VPet"
