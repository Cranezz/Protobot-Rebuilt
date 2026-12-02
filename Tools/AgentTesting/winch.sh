# Standoff winch + screw ratchet tests: source lib.sh, then w "command" runs t_winch.cs with that command (see its header).
. ./lib.sh
w() { echo "$1" > ../../Temp/winch.txt; u cs/t_winch.cs ${2:-180}; }
