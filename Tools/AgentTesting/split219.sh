cd "$(dirname "$0")"; . ./lib.sh
t() { echo "$1" > ../../Temp/text219.txt; u cs/_text219.cs; sleep 1; }
p() { bash look.sh 10 12 0 25 35 22 $1 >/dev/null; sleep 2; }
p v1; t "split"; p v2; t "pieces;line 4 -0.5 4 4.5"; p v2; t "stage 1;state"; p v3; t "pieces;make"; p v4; t "pieces"
echo 'UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo(); return "undone";' > cs/_undo219.cs; u cs/_undo219.cs; t "pieces"; p v5; python -I ../../Temp/sheet.py 1 2 3 4;  tail -n 600 "$LOG" | grep -a "Exception" | sort | uniq -c | head
