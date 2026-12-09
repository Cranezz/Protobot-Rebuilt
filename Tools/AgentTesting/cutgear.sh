. ./lib.sh
cg() { echo "$1" > ../../Temp/cutgear.txt; u cs/_cutgear.cs ${2:-120}; }
play
cg load; sleep 45
cg info
cg "cut ${1:-toward}"; sleep 5
cg info
