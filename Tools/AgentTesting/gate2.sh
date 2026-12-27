# More of the batch release gate, run the same before and after: "gate2.sh ties|lift39|zip|str|winch|cycle|speed".
# ties: Temp/pt/tie27.pbb run in Simulate; lift39: $LIFT39 (a build file). Prints numbers to compare.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
open(){ [ -f "../../Temp/pt/orig/$(basename "$1")" ] && cp "../../Temp/pt/orig/$(basename "$1")" "../../$1"; echo "$(cd ../..; pwd -W)/$1" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs >/dev/null; for i in 1 2 3 4; do st 15; done; }
t(){ echo "$1" > ../../Temp/b27.txt; u cs/_b27e.cs | cut -c1-200; }
s3() { echo "$1" > ../../Temp/str3.txt; u cs/t_str3.cs 180 | cut -c1-260; }
w() { echo "$1" > ../../Temp/winch.txt; u cs/t_winch.cs 180 | cut -c1-300; }
z() { echo "$1" > ../../Temp/zip.txt; u cs/t_zip.cs 180 | cut -c1-260; }
for what in "$@"; do step "gate2 $what"; case $what in
 ties) open Temp/pt/tie27.pbb; t start; st 30; for p in 1 -1; do t "power $p" >/dev/null; for i in 1 2 3; do st 40; done; t read; u cs/_b27f.cs | cut -c1-260; done; t stop >/dev/null; st 5;;
 lift39) bash lift39.sh open sim ropes "hold K" "watch 6" free "hold J" "watch 6" free stop | cut -c1-240;;
 zip) z rig; st 5; for c in cable tube bundle standoffs collar sensor loose member; do echo "$c: $(z "tie $c")"; done; st 5; z list;;
 str) for m in "finish winch 0.5" "finish pin 0"; do s3 rig >/dev/null; st 10; s3 "$m"; s3 "lines 10"; done;;
 winch) w "rig 1" ; w "step 10" >/dev/null; w "finish 0.5"; w info; w "wind 90"; w "wind -90"; w sim; w "drive 1" >/dev/null; for i in 1 2 3; do w "step 30"; done; w read; w "drive 0" >/dev/null; w "step 30" >/dev/null; w read; w stop;;
 cycle) bash lift_cycle.sh string 2>&1 | cut -c1-220;;
 speed) for i in 1 2 3; do bash batch.sh speed; done;;
esac; done
