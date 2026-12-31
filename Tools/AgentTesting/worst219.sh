# worst219.sh NAME UP: the worst axle gap, speed and knock over up, hold, down, hold, up
cd "$(dirname "$0")"; . ./lib.sh; g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs >/dev/null; }
bash drift219.sh $1 0 1 keep | tail -1 | cut -c1-40; for w in $2 $2 $((0-$2)) $((0-$2)) $2 0; do g "drive $w"; echo 600 > ../../Temp/rec219.txt; echo "$1 drive $w: $(u cs/_worst219.cs)"; done; g stop
