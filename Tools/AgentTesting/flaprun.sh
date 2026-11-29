# flaprun.sh MOTOR DRIVE [DZ]: a pin lying across in front of the roller, the roller motor and the drive on, the pin's place every 1.5 s
source lib.sh
F=../../Temp/flap.txt
echo stop > $F; u cs/t_flap.cs >/dev/null; echo drive 0 > $F; u cs/t_flap.cs >/dev/null; u cs/t_flapclear.cs >/dev/null; sleep 1
echo "pin ${3:--3.25 -4.5}" > $F; u cs/t_flap.cs
echo sim > $F; u cs/t_flap.cs >/dev/null; sleep 4
echo read > $F; u cs/t_flap.cs | grep "pin now" | head -1
echo "motor $1" > $F; u cs/t_flap.cs | head -1
echo "drive $2" > $F; u cs/t_flap.cs >/dev/null
for i in 1 2 3 4 5; do sleep 1.5; echo read > $F; u cs/t_flap.cs | grep -E "pin now" | head -1; done
echo "drive 0" > $F; u cs/t_flap.cs >/dev/null
