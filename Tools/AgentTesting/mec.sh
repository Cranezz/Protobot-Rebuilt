# Mecanum drive tests: source lib.sh, then m "command" runs t_mec.cs with that command (see its header).
. ./lib.sh
m() { echo "$1" > ../../Temp/mec.txt; u cs/t_mec.cs ${2:-180}; }
