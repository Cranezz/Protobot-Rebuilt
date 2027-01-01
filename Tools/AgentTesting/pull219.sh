# pull219.sh FILE: pull-down strings on #61's cascade: how far the stage goes up and down with none, tied down with 3" of slack, and wound on the drum either way round
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; w(){ echo "$1" > ../../Temp/w61.txt; u cs/t_winch61.cs | cut -c1-300; echo; }; l(){ echo "$1" > ../../Temp/lift61cmd.txt; u cs/t_winch61lift.cs | cut -c1-600; echo; }
f=$1; shift; [ $# = 0 ] && set -- none "tie 3" "drum 1" "drum -1"
for t in "$@"; do echo "######## $t"; bash open219.sh "$f" >/dev/null; st 15; w clear; w sim >/dev/null; st 10; l find; w stop >/dev/null; st 3; l make
 [ "$t" = none ] || { echo "$t" > ../../Temp/pull219.txt; u cs/_pull219.cs; echo; }
 w sim; st 15; l read; for d in 1 -1; do w "drive $d 0" >/dev/null; for i in 1 2; do st 25; l read; done; done; w "drive 0" >/dev/null; st 20; l read; w stop >/dev/null; done
