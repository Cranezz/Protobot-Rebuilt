# Drive accuracy (24" then 90 degrees) on the 6-motor drive, then the demo robot's arm up, held and down. Stepped.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
op(){ cp "../../Sample Builds/$1" ../../Temp/pt/reg.pbb; echo "$(cd ../..; pwd -W)/Temp/pt/reg.pbb" > ../../Temp/openfile.txt; u cs/t_openfile.cs; for i in $(seq 1 13); do st 30; done; }
echo stop > ../../Temp/b35.txt; u cs/_b35.cs
op "Override Demo Robot.pbb"; echo sim > ../../Temp/b35.txt; u cs/_b35.cs; echo read > ../../Temp/b35.txt; st 30; u cs/_b35.cs | head -4
for p in 1 0 -1 0; do echo $p > ../../Temp/b195arm.txt; for i in 1 2 3 4; do st 30; done; u cs/_b195arm.cs; u cs/_b35.cs | head -2; for i in 1 2 3 4; do st 30; done; u cs/_b35.cs | head -2; done
echo stop > ../../Temp/b35.txt; u cs/_b35.cs
