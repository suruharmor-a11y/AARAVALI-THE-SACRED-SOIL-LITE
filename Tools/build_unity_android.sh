#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_EDITOR="${UNITY_EDITOR:-}"
OUTPUT="$ROOT/build/Android/ARAVALI-The-Sacred-Soil-Lite.apk"
LOG="$ROOT/build/Android/unity-build.log"

if [[ -z "$UNITY_EDITOR" || ! -x "$UNITY_EDITOR" ]]; then
  echo "Set UNITY_EDITOR to the executable Unity 6000.0.28f1 Editor path." >&2
  exit 2
fi

mkdir -p "$(dirname "$OUTPUT")"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$ROOT" \
  -executeMethod Aaravali.Lite.Editor.AaravaliBuildAutomation.BuildAndroidDevelopmentApk \
  -logFile "$LOG" -quit

test -s "$OUTPUT" || {
  echo "Unity exited without producing the expected ARM64 IL2CPP APK. See $LOG" >&2
  exit 1
}
echo "Android development APK created: $OUTPUT"
echo "Build log: $LOG"
