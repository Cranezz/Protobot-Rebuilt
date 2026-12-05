#!/bin/bash
# End to end: clear the scene, import FILE in the real window, Add (once: a retried click imports twice), then the
# drive setup CadDrive makes (motor tokens and its window). usage: cad_e2e.sh [-c] FILE
cd "$(dirname "$0")"; source lib.sh >/dev/null 2>&1
[ "$1" = "-c" ] && { compile; shift; }
play
step "clear"; touch ../../Temp/closedialogs.txt; u cs/_dialogs.cs >/dev/null; rm -f ../../Temp/closedialogs.txt; u cs/_clearall.cs
step "import"; bash cadwin.sh "$1" | tail -4 || exit 1
[ -n "$GUESS" ] && { echo "click Joining" > ../../Temp/cad.txt; u cs/t_cad.cs | cut -c1-120; }
for i in $(seq 1 ${UP:-0}); do echo "click Up" > ../../Temp/cad.txt; u cs/t_cad.cs | cut -c1-120; done   # UP=N clicks Up axis N times (Z > Y > X: a Z-up model read from Inventor (Y) needs 2)
step "add"; echo "click Add" > ../../Temp/cad.txt
timeout 300 python -I umcp.py cs cs/t_cad.cs | cut -c1-200
python -I -c "import time; time.sleep(6)"
step "motors"; u cs/_motortokens.cs | tr ';' '\n'
step "dialogs"; u cs/_dialogs.cs; u cs/_dlgtext.cs
grep -a "^\[CadImport\]" "$LOG" | tail -14 | cut -c1-220
