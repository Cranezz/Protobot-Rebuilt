# drift219.sh FILE "FLAGS": where the base is over 8 s standing in Simulate with a set of Sandbox's test switches (_flags219.cs), then the base set again
cd "$(dirname "$0")"; . ./lib.sh; BASE="SharesByLoad=1 DrumLeadOff=0 StandoffRideOff=0 SensorsRideOff=0 GuideNutsOff=0"; f=$1; shift; bash open219.sh "$f" >/dev/null; for i in 1 2 3; do echo 30 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; done
for t in "$@"; do echo "$BASE $t" > ../../Temp/flags219.txt; u cs/_flags219.cs >/dev/null; echo "## $t"; echo sim > ../../Temp/b35.txt; u cs/_b35.cs >/dev/null
for i in 1 2 3 4 5; do echo 25 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; u cs/_who219.cs | grep "^MAIN\|^t \|^motors" | cut -c1-90 | tr '\n' ' '; echo; done; echo stop > ../../Temp/b35.txt; u cs/_b35.cs >/dev/null; echo 5 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null; done
echo "$BASE" > ../../Temp/flags219.txt; u cs/_flags219.cs >/dev/null
