# winch61.sh FILE: #61, a string on a spacer drum over the tower's pulley to the middle stage, driven both ways
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 >/dev/null || echo "$R"; }; w(){ echo "$1" > ../../Temp/w61.txt; u cs/t_winch61.cs | cut -c1-500; echo; }; l(){ echo "$1" > ../../Temp/lift61cmd.txt; u cs/t_winch61lift.cs | cut -c1-400; echo; }; d(){ w "drive $1 0" >/dev/null; }
bash open219.sh "$1"; echo; st 15; w probe; w clear; w sim; st 10; l find; w stop; st 3; l make; w sim; st 15; l read
for d in 1 -1; do d $d; for i in 1 2 3; do st 15; l read; done; done; w stop
