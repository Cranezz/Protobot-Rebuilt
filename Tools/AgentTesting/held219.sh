# held219.sh NAME: drives up and records at the top, down and records at the bottom (240 steps each, one line per 40)
cd "$(dirname "$0")"; . ./lib.sh; g(){ echo "$1" > ../../Temp/gamblift.txt; u cs/_gamblift.cs >/dev/null; }; r(){ echo "$1" > ../../Temp/rec219.txt; u cs/_rec219.cs; }
bash drift219.sh $1 ${2:--1} 2 keep | tail -1 | cut -c1-120; r "900 100"; r "240 40"; g "drive $((0-${2:--1}))"; echo down; r "900 100"; r "240 40"; g stop
