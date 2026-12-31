cd "$(dirname "$0")"; . ./lib.sh
t() { echo "$1" > ../../Temp/text219.txt; u cs/_text219.cs; sleep 1; }
p() { bash look.sh 0 5 0 25 35 30 $1 >/dev/null; sleep 2; }
u cs/t_closewin.cs >/dev/null
t "open;fonts;rect 8 4;circle 0.5 0.5;circle 7.5 0.5;at 4 2;text 1234A|Gothic|2|1;state;sel"; p v1
t "stage 1;state"; p v2; t "stage 0;close"; p v9
t "open;rect 7 4;at 3.5 2;text 8094B|Block|2|1;tool Text"; p v3
t "fonts x"; sleep 1; p v4
python -I ../../Temp/sheet.py 1 2 3 4; tail -n 600 "$LOG" | grep -a "Exception" | sort | uniq -c | head
