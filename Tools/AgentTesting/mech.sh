# The mechanism check on a sample build: bash mech.sh "SAMPLE.pbb" [open]  (prints every card; open: screenshot mech_<n>)
cd "$(dirname "$0")"; source lib.sh
play
(cd ../..; echo "$1" > Temp/sample.txt); u cs/t_loadsample.cs
sleep 12   # (its screws connect)
(cd ../..; echo "${2:-}" > Temp/mech.txt)
call cs/t_mech.cs; echo "$R" | python -I -c "import json,sys; d=sys.stdin.read(); print(json.loads(d)['data']['result'] if d.strip().startswith('{') else d)"
if [ "$2" = "open" ]; then sleep 1; (cd ../..; echo "shot mech_$3" > Temp/layout.txt); u cs/t_layout.cs; fi
