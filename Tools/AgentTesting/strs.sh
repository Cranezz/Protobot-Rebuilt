# #48: "strs.sh": the open build's string, 1, 3 and 6 turns of each kind: length, wound, how it lies (cs/t_strs.cs), its pull.
cd "$(dirname "$0")"; . ./lib.sh
sx(){ echo "$1" > ../../Temp/strs.txt; u cs/t_strs.cs; }
for k in VEX PARA LINE BRAID; do for n in 1 3 6; do sx "kind $k" >/dev/null; sx "turns $n" >/dev/null; sx state | grep "^String\|SPOOL" | sed 's/ round r.*| out/ out/' | cut -c1-170; done; sx pull | head -2 | cut -c1-160; done; sx "kind VEX" >/dev/null; sx "turns 3" >/dev/null
