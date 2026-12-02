. ./lib.sh
s6() { echo "$1" > ../../Temp/slip6.txt; u cs/t_slip6.cs ${2:-180}; }
