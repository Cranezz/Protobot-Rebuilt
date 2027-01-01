# flag61.sh FILE "FLAGS"...: #61's string lift driven up with each set of switches (Sandbox tests), then the base set again
cd "$(dirname "$0")"; . ./lib.sh; f=$1; shift; BASE="SharesByLoad=1 DrumLeadOff=0 StandoffRideOff=0 SensorsRideOff=0 GuideNutsOff=0"
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; w(){ echo "$1" > ../../Temp/w61.txt; u cs/t_winch61.cs | cut -c1-420; echo; }; l(){ echo "$1" > ../../Temp/lift61cmd.txt; u cs/t_winch61lift.cs | cut -c1-200; echo; }
bash open219.sh "$f" >/dev/null; st 15; w clear >/dev/null; w sim >/dev/null; st 5; l find; w stop >/dev/null; st 3; l make
for t in "$@"; do echo "$BASE $t" > ../../Temp/flags219.txt; echo "## $t"; u cs/_flags219.cs >/dev/null; w sim > /dev/null; st 8; w "drive 1 0"; st 12; w read; l read; w "drive -1 0" >/dev/null; st 12; l read; w stop >/dev/null; st 3; done
echo "$BASE" > ../../Temp/flags219.txt; u cs/_flags219.cs
