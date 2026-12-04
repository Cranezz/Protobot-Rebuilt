#!/bin/bash
# The real import window on a file: open, watch its progress text until it's done (STALLED if it stops changing),
# then print the summary. usage: cadwin.sh PATH
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
python -I umcp.py cs cs/_closemenu.cs >/dev/null 2>&1
rm -f ../../Temp/cad_out.txt; echo "open $1" > ../../Temp/cad.txt; python -I umcp.py cs cs/t_cad.cs | tail -1
echo window > ../../Temp/cad.txt
last=""; same=0; t0=$(date +%s)
while [ ! -f ../../Temp/cad_out.txt ]; do
  sleep 3; now=$(python -I umcp.py cs cs/t_cad.cs 2>/dev/null | sed 's/.*"result":"\(.*\)","compiler.*/\1/')
  if [ "$now" = "$last" ]; then same=$((same+3)); else same=0; last="$now"; echo "  $(( $(date +%s) - t0 )) s: $now" | cut -c1-160; fi
  [ $same -ge 60 ] && { echo "STALLED: window text unchanged for 60 s"; exit 1; }
done
echo "done in $(( $(date +%s) - t0 )) s"; cat ../../Temp/cad_out.txt
