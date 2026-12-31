#!/bin/bash
# duo.sh <part> -- two copies of the casino play with each other. 1 pot wheel and race, 2 rocket, slots and plinko, 3 the other machines
cd "$(dirname "$0")/.."; export BGC_PART=$1; o(){ grep -E "error CS[1-9]|exit|FAIL|LOGERR|DONE|PREVIEW ok|PREVIEW note" | cut -c1-330 | sed "s/^/$1 /"; }
BGC_SIDE=a tools/unity.sh Play duo 90 u1 2>&1 | o A & BGC_SIDE=b tools/unity.sh Play duo 90 u2 2>&1 | o B & wait
