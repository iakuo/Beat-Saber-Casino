#!/bin/bash
# new_counter.sh game-folder: forgets the saved Bloqs counter in a test copy, as on a first start
. "$(dirname "$0")/../build/env.sh"; python - "$(cygpath -m "$BGC_WORK/$1/UserData/CountersPlus.json")" <<'P'
import json,sys; j=json.load(open(sys.argv[1],encoding='utf-8-sig')); j['CustomCounters'].pop('Casino Bloqs',None); j['MissedConfig']['CanvasID']=-1; json.dump(j,open(sys.argv[1],'w'),indent=2)
P
