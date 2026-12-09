. ./lib.sh
cl() { echo "$1" > ../../Temp/cutlift.txt; u cs/_cutlift.cs ${2:-120}; }
cl load; sleep 60
cl "info $1"
cl "saw $1 ${2:-0}"; sleep 20
cl "info $1"
