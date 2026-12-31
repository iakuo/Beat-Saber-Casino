#!/bin/bash
# install.sh -- waits (up to 2 h) for Beat Saber to close, then installs the current build over one of my earlier builds.
cd "$(dirname "$0")/.."; mkdir -p build/staged; cp build/plugin/BeatGamesCasino.dll build/staged/; G="/z/SteamLibrary/steamapps/common/Beat Saber/Plugins/BeatGamesCasino.dll"; h(){ sha1sum < "$1" | cut -c1-40; }; OLD=$(h "$G"); NEW=$(h build/staged/BeatGamesCasino.dll)
for i in $(seq 1 1440); do
  if ! tasklist //FI "IMAGENAME eq Beat Saber.exe" | grep -q "Beat Saber"; then sleep 3
    [ "$(h "$G")" = "$OLD" ] || { echo "installed file changed, left alone"; exit 1; }; [ "$(h build/staged/BeatGamesCasino.dll)" = "$NEW" ] || { echo "build changed, left alone"; exit 1; }
    cp build/staged/BeatGamesCasino.dll "$G" && [ "$(h "$G")" = "$NEW" ] && { echo "installed $NEW"; exit 0; }
  fi; sleep 5
done; echo "game still open after 2 hours, not installed"; exit 1
