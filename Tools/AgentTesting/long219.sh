# long219.sh NAME [UP]: up, 11 s held at the top, down, 6 s held at the bottom; a line every 100-300 steps
cd "$(dirname "$0")"; . ./lib.sh; g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs >/dev/null; }; r(){ echo "$1" > ../../Temp/rec219.txt; u cs/_rec219.cs | grep -v masses | sed 's# -1.[34][0-9]/0##g'; }
UP=${2:--1}; bash drift219.sh $1 $UP 2 keep | tail -1 | cut -c1-60; r "300 100"; for i in 1 2 3; do r "800 400"; done; g "drive $((0-UP))"; r "700 100"; for i in 1 2; do r "700 350"; done; u cs/_ties219.cs | head -1 | cut -c1-60; g stop
