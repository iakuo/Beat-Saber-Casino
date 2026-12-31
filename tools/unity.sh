#!/bin/bash
# unity.sh <method> <mode> [lines] [slot] -- runs Unity headless in a short-path copy so several can run at once
cd "$(dirname "$0")/.."; [ -f build/env.sh ] && . build/env.sh; W="${BGC_WORK:-$TEMP/bgc}"; P="$W/${4:-u1}"; mkdir -p "$P/Assets/Src" build/shots build/bundle
mkdir -p "$P/Packages"; [ -d "$P/ProjectSettings" ] || cp -r unity/ProjectSettings "$P/"; [ -d "$P/Assets/TextMesh Pro" ] || cp -r unity/Assets/. "$P/Assets/"
for d in Assets/Editor Assets/Preview Assets/Shaders Assets/Tex Assets/Snd; do mkdir -p "$P/$d"; cp -ru unity/$d/. "$P/$d/"; done; cp unity/Packages/manifest.json "$P/Packages/"; rm -rf "${P:?}/Assets/Src/Logic" "${P:?}/Assets/Src/Casino"; cp -r src/Logic src/Casino "$P/Assets/Src/"; rm -f "${P:?}/Temp/UnityLockfile"
U="/c/Program Files/Unity/Hub/Editor/2022.3.22f1/Editor/Unity.exe"; L="build/unity_$1_$2_${4:-u1}.log"; export BGC_MODE=$2 BGC_OUT="$(cygpath -m "$PWD/build")"; Q=-quit; case $1 in Play*) Q=;; esac
timeout ${BGC_TIME:-170} nice -n 10 "$U" -batchmode $Q -projectPath "$(cygpath -w "$P")" -buildTarget StandaloneWindows64 -executeMethod $([[ $1 == *.* ]] && echo $1 || echo Build.$1) -logFile "$(cygpath -w "$PWD/$L")"; echo "$1 $2 exit $?"
grep -E "error CS|^PREVIEW|^VARIANT|^BUNDLE|^SETUP|Shader error" "$L" | sort -u | cut -c1-300 | head -${3:-60}
