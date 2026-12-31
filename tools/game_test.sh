#!/bin/bash
# game_test.sh [mode] [window|hidden] -- runs the probe in a disposable copy of the game. The copy's company name is changed, so it has its own save folder and never touches the real one.
cd "$(dirname "$0")/.."; . build/env.sh; G="${BGC_WORK:?}/${BGC_GAME:-game}"; R="$HOME/AppData/LocalLow/Hyperbolic Magnetism/Beat Saber"; T="$HOME/AppData/LocalLow/CasinoTest Magnetism/Beat Saber"
grep -q "CasinoTest Magnetism" "$G/Beat Saber_Data/globalgamemanagers" || { echo "test copy is not isolated, stopping"; exit 1; }
mkdir -p "$T"; cp -p "$R"/*.dat "$R"/*.ini "$T/"; cp build/${BGC_DLL:-plugin}/BeatGamesCasino.dll "$G/Plugins/"; cp build/probe/CasinoProbe.dll "$G/Plugins/"; rm -f "$G"/probe_*.jpg "$G"/UserData/BeatGamesCasino.wallet*
W="-batchmode"; [ "$2" = window ] && W="-screen-fullscreen 0 -screen-width 1280 -screen-height 720"
cd "$G"; echo -n 620980 > steam_appid.txt; export BGC_PROBE=${1:-fpfc} SteamAppId=620980 SteamGameId=620980 SteamOverlayGameId=620980 # already identified, so Steam never relaunches the real install
timeout ${BGC_LIMIT:-110} "./Beat Saber.exe" $W fpfc > /dev/null; echo "game exit $?"
grep -aE "PROBE|Beat Saber Casino\]" Logs/_latest.log | sed -E "s/^\[[A-Z]* @ [0-9:]* \| [^]]*\] //" | cut -c1-330; echo "--- errors:"; grep -aE "ERROR|CRITICAL" Logs/_latest.log | grep -aiE "casino|probe|camera2" | cut -c1-260 | sort -u | head -12
