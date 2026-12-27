# #47: chains run in Build. "chainrun.sh open A 'motors' 'state' 'run 4 720' 'undo' ...": opens Temp/pt/A.pbb (a copy) and
# gives each command to cs/t_chainrun.cs, a few frames stepped after each.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
if [ "$1" = open ]; then [ -f ../../Temp/pt/orig/$2.pbb ] && cp ../../Temp/pt/orig/$2.pbb ../../Temp/pt/$2.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/$2.pbb" > ../../Temp/openfile.txt; u cs/t_openfile.cs; for i in 1 2 3 4 5; do st 20; done; shift 2; fi
for c in "$@"; do echo "-- $c"; echo "$c" > ../../Temp/chainrun.txt; u cs/t_chainrun.cs; [ "$c" = state ] || st 6; done
