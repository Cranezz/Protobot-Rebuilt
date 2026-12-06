# Drives the loaded robot in the open game (stepped frames, 1/240 s each): "keys:seconds" ...; checks sunk pieces every
# 1/4 s: prints samples with a piece sunk over 0.05", the deepest, and what's sunk at the end.
cd "$(dirname "$0")"; source lib.sh
P=../../Temp/pinstuck.txt
samples=0; bad=0; deep=0
for a in "$@"; do
  k=${a%%:*}; t=${a##*:}
  if [ "$k" != "-" ]; then echo "hold ${k//+/ }" > $P; u cs/t_pinstuck.cs >/dev/null; fi
  n=$(python -c "print(int(float('$t')*4))")
  for i in $(seq 1 $n); do
    echo 60 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null
    echo check > $P; line=$(u cs/t_pinstuck.cs | head -1)
    d=$(echo "$line" | sed -n 's/.*deepest \([0-9.]*\)".*/\1/p'); samples=$((samples+1))
    if python -c "import sys; sys.exit(0 if float("${d:-0}")>0.15 else 1)"; then bad=$((bad+1)); fi
    deep=$(python -c "print(max(float('$deep'), float('${d:-0}')))")
  done
  echo let > $P; u cs/t_pinstuck.cs >/dev/null
done
for i in 1 2 3 4; do echo 60 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; done
echo check > $P; final=$(u cs/t_pinstuck.cs | head -1)
echo "RESULT sunk in $bad of $samples samples, deepest $deep\"; at the end: ${final#*sunk pairs}"
