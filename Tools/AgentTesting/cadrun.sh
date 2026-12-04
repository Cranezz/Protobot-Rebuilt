#!/bin/bash
# CAD import test: [compile] then a t_cad.cs command; prints Temp/cad_out.txt and the importer's log lines.
# usage: cadrun.sh [-c] "COMMAND"
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
if [ "$1" = "-c" ]; then
  shift; state; [ "$P" = "True" ] && { u cs/t_playstop.cs >/dev/null; wait_play False 90; }
  mark=$(wc -l < "$LOG"); n0=$(grep -a -c "Domain Reload Profiling" "$LOG")
  r=$(python -I umcp.py cs cs/_reimportrecent.cs | sed 's/.*"result":"\([^"]*\)".*//'); echo "== $r"
  t0=$SECONDS
  while :; do
    sleep 5
    if tail -n +"$mark" "$LOG" | grep -a -q "error CS"; then echo "FAILED compile"; tail -n +"$mark" "$LOG" | grep -a "error CS" | sort -u | head; exit 1; fi
    [ "$(grep -a -c "Domain Reload Profiling" "$LOG")" -gt "$n0" ] && break
    [ $((SECONDS - t0)) -gt 300 ] && { echo "STALLED: no reload in 300 s"; exit 1; }
  done
  echo "compiled"; play | tail -1; sleep 15
fi
python -I umcp.py cs cs/_closemenu.cs >/dev/null 2>&1
echo "debug on" > ../../Temp/cad.txt; python -I umcp.py cs cs/t_cad.cs >/dev/null 2>&1
start=$(wc -l < "$LOG")
case "$1" in debug*|state|bakestate) echo "$1" > ../../Temp/cad.txt; python -I umcp.py cs cs/t_cad.cs | tail -1; exit 0;; esac
rm -f ../../Temp/cad_out.txt; echo "$1" > ../../Temp/cad.txt
timeout 600 python -I umcp.py cs cs/t_cad.cs >/dev/null 2>&1
last=$start; idle=0
while [ ! -f ../../Temp/cad_out.txt ]; do
  sleep 5; n=$(wc -l < "$LOG")
  if [ "$n" = "$last" ]; then idle=$((idle+5)); else idle=0; last=$n; fi
  [ $idle -ge 120 ] && { echo "STALLED: no log for 2 min"; break; }
done
cat ../../Temp/cad_out.txt 2>/dev/null
tail -n +$start "$LOG" | grep "CadImport\]\|Exception" | cut -c1-260 | tail -${LINES:-40}
