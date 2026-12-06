# A fresh Override skills run with the loaded robot, optional fixes (pinfix lines), then the drive.
cd "$(dirname "$0")"; source lib.sh
S(){ echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
echo exit > ../../Temp/gameflow.txt; u cs/t_gameflow.cs >/dev/null; S 10
u cs/_openov.cs >/dev/null; S 30
echo start > ../../Temp/gameflow.txt; u cs/t_gameflow.cs >/dev/null; S 10
for f in "$@"; do echo "$f" > ../../Temp/pinfix.txt; u cs/_pinfix.cs; done
for i in $(seq 1 13); do S 60; done   # the 3 s countdown
bash pinrun.sh ${ROUTE:-W:2.5 RightArrow:0.6 W:2 LeftArrow:0.6 W:2 S:1}
