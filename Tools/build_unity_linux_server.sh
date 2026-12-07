#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_EDITOR="${UNITY_EDITOR:-}"
OUTPUT="$ROOT/Builds/LinuxServer/AaravaliServer.x86_64"
LOG="$ROOT/Builds/LinuxServer/unity-build.log"

if [[ -z "$UNITY_EDITOR" || ! -x "$UNITY_EDITOR" ]]; then
  echo "Set UNITY_EDITOR to the executable Unity 6000.0.28f1 Editor path." >&2
  exit 2
fi

mkdir -p "$(dirname "$OUTPUT")"
"$UNITY_EDITOR" -batchmode -nographics -projectPath "$ROOT" \
  -executeMethod Aaravali.Lite.Editor.AaravaliBuildAutomation.BuildLinuxDedicatedServer \
  -logFile "$LOG" -quit

test -s "$OUTPUT" && test -d "$ROOT/Builds/LinuxServer/AaravaliServer_Data" || {
  echo "Unity exited without producing the expected Linux Dedicated Server build. See $LOG" >&2
  exit 1
}
echo "Linux dedicated-server build created: $OUTPUT"
echo "Build log: $LOG"
