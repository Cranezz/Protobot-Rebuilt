# Build 195's regressions, stepped: the player's lifts (#29, #33, #35), the rigged cascade, the demo robot's arm.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
open(){ mkdir -p ../../Temp/pt; T=reg$(date +%H%M%S).pbb; cp "$1" ../../Temp/pt/$T; echo "$(cd ../..; pwd -W)/Temp/pt/$T" > ../../Temp/openfile.txt; u cs/t_openfile.cs; for i in $(seq 1 13); do st 30; done; }
IN="C:/Dev/ProtobotRebuiltV2/Bug Reports/Inbox"
gl(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs | cut -c1-170; }
cr(){ echo "$1" > ../../Temp/cascrun.txt; u cs/t_casc_run.cs | cut -c1-220; }
b3(){ echo "$1" > ../../Temp/b33.txt; u cs/_b33.cs | cut -c1-260; }
for t in "$@"; do echo "######## $t"; case $t in
 29) open "$(ls -d "$IN"/2026-12-14\ 1121*/*/build.pbb | head -1)"; u cs/_heldcheck.cs | head -4 | cut -c1-200; gl sim; st 30; gl read; gl "drive 1"; for i in 1 2 3 4; do st 30; gl read; done; gl "drive -1"; for i in 1 2 3 4; do st 30; gl read | head -1; done; gl stop;;
 33) open "$(ls -d "$IN"/2026-12-20*/*/build.pbb | head -1)"; u cs/_heldcheck.cs | head -4 | cut -c1-200; b3 sim; st 30; b3 read; b3 "drive 1"; for i in 1 2 3; do st 30; b3 read; done; b3 "drive -1"; for i in 1 2 3; do st 30; b3 read; done; b3 stop;;
 casc) open "C:/Users/kille/Downloads/THE robot (cascade rigged).pbb"; u cs/_heldcheck.cs | head -4 | cut -c1-200; cr sim; st 30; cr read; for k in 1 2; do cr "drive 1"; for i in 1 2 3 4 5; do st 30; done; cr read; cr "drive -1"; for i in 1 2 3 4 5; do st 30; done; cr read; done; cr stop;;
esac; done
