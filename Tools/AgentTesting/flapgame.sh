# flapgame.sh: opens a Skills game on the loaded build, starts the run, puts a lying pin 3.5" in front of the intake,
# intake on, drives in slowly (t_intake1), then where the pin is every 1.5 s (t_intake2).
source lib.sh
F=../../Temp/flap.txt
echo stop > $F; u cs/t_flap.cs >/dev/null
echo Skills > ../../Temp/gamemode.txt
u cs/t_gameopen.cs | head -2
sleep 3
u cs/g_run.cs
sleep 6
u cs/t_intake1.cs
for i in 1 2 3 4 5 6; do sleep 1.5; u cs/t_intake2.cs; done
