#!/bin/bash
set -euo pipefail

root=$(cd "$(dirname "$0")/../.." && pwd)
output=${1:-"$root/Builds/Playtest-$(date +%Y%m%d-%H%M%S)"}
mkdir -p "$output"
output=$(cd "$output" && pwd)
scratch=$(mktemp -d "${TMPDIR:-/tmp}/ant-passage-playtest.XXXXXX")
trap 'rm -rf "$scratch"' EXIT

version=$(awk '/^m_EditorVersion:/ { print $2; exit }' "$root/ProjectSettings/ProjectVersion.txt")
unity=${UNITY_EDITOR:-"/Applications/Unity/Hub/Editor/$version/Unity.app/Contents/MacOS/Unity"}
rsync -a "$root/Assets" "$root/Packages" "$root/ProjectSettings" "$scratch/"
mkdir -p "$scratch/Assets/Editor"
cp "$root/Tools/Playtest/Build.cs" "$scratch/Assets/Editor/PlaytestBuild.cs"
cp "$root/Tools/Playtest/Player.cs" "$scratch/Assets/Scripts/AntPassage/PlaytestPlayer.cs"

export ANTPASSAGE_PLAYTEST_OUTPUT="$output"
"$unity" -batchmode -quit -nographics -buildTarget StandaloneOSX -projectPath "$scratch" \
    -executeMethod PlaytestBuild.Run -logFile "$output/build.log"
cd "$output"
"$scratch/Harness.app/Contents/MacOS/Ant Passage Playtest" -screen-width 390 -screen-height 844 \
    -logFile "$output/player.log"
printf 'Playtest results: %s\n' "$output"
