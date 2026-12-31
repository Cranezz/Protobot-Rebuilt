# open219.sh FILE: opens a copy of a build (Play running)
cd "$(dirname "$0")"; . ./lib.sh; n="o$(date +%H%M%S).pbb"; cp "$1" ../../Temp/pt/$n; echo "$(cd ../..; pwd -W)/Temp/pt/$n" > ../../Temp/openfile.txt; u cs/t_closewin.cs >/dev/null; u cs/t_openfile.cs | head -c 300
