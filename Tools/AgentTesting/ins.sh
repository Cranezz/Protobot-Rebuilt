# #49, #51: "ins.sh 'rig' 'add gear 0 0 0' 'saw 0 0.5 0' list ...": each command to cs/t_ins49.cs, some frames stepped after.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
for c in "$@"; do echo "-- $c"; echo "$c" > ../../Temp/ins49.txt; u cs/t_ins49.cs; [ "$c" = list ] || st 5; done
