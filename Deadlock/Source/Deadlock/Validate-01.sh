#!/bin/sh
set -eu
cd "$(dirname "$0")"
root=$(pwd -P)
version=6000.3.31f1
case "$(uname -s)" in
    Darwin) editor="/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity" ;;
    *) editor="$HOME/Unity/Hub/Editor/$version/Editor/Unity" ;;
esac
editor=${UNITY_EDITOR:-$editor}
mkdir -p Logs
rm -f Logs/01-passed.txt
if [ ! -x "$editor" ]; then
    echo "Set UNITY_EDITOR to the Unity executable for $version." >&2
    exit 2
fi
echo "Checking Deadlock on the Web target. First import may take several minutes."
"$editor" -batchmode -nographics -quit -projectPath "$root" -buildTarget WebGL \
    -executeMethod Deadlock.Editor.FoundationCheck.Run -logFile "$root/Logs/01-editor.log" || {
    code=$?
    echo "Unity exited with code $code. See $root/Logs/01-editor.log" >&2
    exit "$code"
}
if [ ! -f Logs/01-passed.txt ] || ! grep -q '^PASS 01 ' Logs/01-passed.txt; then
    echo "No validation result. See $root/Logs/01-editor.log" >&2
    exit 1
fi
cat Logs/01-passed.txt
