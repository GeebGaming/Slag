# copies the game's Assets into the separate test project on E: (never the other way), so tests stay out of the editor that is open
S="$(cd "$(dirname "$0")/../.." && pwd -W)"; D=E:/SlagSceneTest
for f in Assets Packages ProjectSettings; do MSYS_NO_PATHCONV=1 robocopy "$S/$f" "$D/$f" /E /NFL /NDL /NJH /NJS /NP >/dev/null; [ $? -lt 8 ] || { echo "copy failed: $f"; exit 1; }; done; echo synced
