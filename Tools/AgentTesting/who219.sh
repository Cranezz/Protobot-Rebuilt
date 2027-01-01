# who219.sh FILE [N]: what moves by itself in a build, N looks
cd "$(dirname "$0")"; . ./lib.sh; bash open219.sh "$1" | tail -1; for i in 1 2 3 4; do echo 30 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; done; echo sim > ../../Temp/b35.txt; u cs/_b35.cs; echo
for i in $(seq 1 ${2:-5}); do echo 30 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; u cs/_who219.cs | cut -c1-330; echo; done; echo stop > ../../Temp/b35.txt; u cs/_b35.cs; echo
