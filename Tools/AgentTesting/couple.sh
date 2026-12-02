# Slip gear + differential tests: source lib.sh, then c "command" runs t_couple.cs with that command (see its header).
. ./lib.sh
c() { echo "$1" > ../../Temp/couple.txt; u cs/t_couple.cs ${2:-180}; }
