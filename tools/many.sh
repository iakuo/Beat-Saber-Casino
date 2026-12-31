#!/bin/bash
# many.sh mode mode ... -- runs Play checks two at a time and prints only what matters
cd "$(dirname "$0")/.."; run() { for m in "${@:2}"; do BGC_TIME=${BGC_TIME:-130} tools/unity.sh Play $m 250 $1 > build/r_$m.txt; done; }
a=(); b=(); i=0; for m in "$@"; do if ((i++ % 2)); then b+=($m); else a+=($m); fi; done; run u1 "${a[@]}" & run u2 "${b[@]}"; wait
for m in "$@"; do echo "$m: $(grep -c 'PREVIEW ok' build/r_$m.txt) ok, $(grep -h 'DONE\|exit' build/r_$m.txt | tr '\n' ' ')"; grep -h "FAIL\|LOGERR\|error CS" build/r_$m.txt | head -8; done
