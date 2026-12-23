source lib.sh >/dev/null
u cs/_begin.cs; u cs/_unpause.cs >/dev/null
# (Unity is in the background: step the frames, a second of simulated time per pass)
for i in 1 2 3; do echo 60 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; done
u cs/_pause.cs >/dev/null; bash gs.sh "live all"
