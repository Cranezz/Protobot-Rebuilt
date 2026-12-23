source lib.sh >/dev/null; echo "$1" | tr ';' '\n' > ../../Temp/gs.txt; u cs/_gs.cs; [ -n "$2" ] && { echo "$2" > ../../Temp/shot.txt; u cs/_shotstep.cs; u cs/_pause.cs >/dev/null; }; true
