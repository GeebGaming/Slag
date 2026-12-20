#!/bin/sh
set -eu
cd "$(dirname "$0")"
root=$(pwd -P)
version=6000.3.31f1
case "$(uname -s)" in
    Darwin) default="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity" ;;
    *) default="$HOME/Unity/Hub/Editor/$version/Editor/Unity" ;;
esac
export UNITY_EDITOR="${UNITY_EDITOR:-$default}"
graphics=
if [ "$(uname -s)" = "Linux" ] && [ -z "${DISPLAY:-}" ]; then graphics=-nographics; fi
mkdir -p Logs
rm -f Logs/Web-passed.txt
sh Validate-01.sh
for mode in EditMode PlayMode; do
    echo "Running $mode"
    rm -f "Logs/$mode.xml"
    "$UNITY_EDITOR" -batchmode $graphics -projectPath "$root" -buildTarget WebGL -runTests -testPlatform "$mode" -testResults "$root/Logs/$mode.xml" -logFile "$root/Logs/$mode.log"
    python3 - "Logs/$mode.xml" <<'PY'
from xml.etree.ElementTree import parse
import sys
r = parse(sys.argv[1]).getroot()
if r.get('result') != 'Passed' or int(r.get('passed','0')) < 1 or int(r.get('failed','0')) != 0:
    raise SystemExit('No successful test run found in '+sys.argv[1])
print(r.get('passed'),'checks passed')
PY
done
"$UNITY_EDITOR" -batchmode $graphics -quit -projectPath "$root" -buildTarget WebGL -executeMethod Deadlock.Editor.WebBuild.Release -logFile "$root/Logs/Web.log"
test -s Logs/Web-passed.txt && test -s Builds/Deadlock-Web.zip || exit 1
echo "Verified the build at $root/Builds/Deadlock-Web.zip. Complete Docs/Devices.md before submission."
