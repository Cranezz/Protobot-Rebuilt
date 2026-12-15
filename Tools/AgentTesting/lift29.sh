# Player cascade (#29) in Simulate: open the copy, step until screws connect, lift up / down / stop. Arg: "old" = AxlePullOff.
cd "$(dirname "$0")"
st(){ echo $1 > ../../Temp/steps.txt; timeout 200 python -I umcp.py cs cs/t_step.cs >/dev/null; }
r(){ echo "$1" > ../../Temp/gamblift.txt; timeout 120 python -I umcp.py cs cs/_gamblift.cs >/dev/null; }
p(){ timeout 120 python -I umcp.py cs cs/_robotpos.cs | python -I -c "import sys,json;print(json.load(sys.stdin)['data']['result'])"; }
pr(){ echo "$1" > ../../Temp/gamblift.txt; timeout 120 python -I umcp.py cs cs/_gamblift.cs | python -I -c "import sys,json;d=json.load(sys.stdin)['data']['result'];print('\n'.join(l for l in d.split('\n') if 'rope' in l))"; }
r stop
echo "${1:-new}" > ../../Temp/axleold.txt

timeout 120 python -I umcp.py cs cs/t_openfile.cs >/dev/null
for i in $(seq 1 11); do st 30; done
[ -n "$ROPES" ] && { echo $ROPES > ../../Temp/ropesoff.txt; timeout 60 python -I umcp.py cs cs/_ropesoff.cs; }
r sim; st 30; echo "settled: $(p)"
timeout 60 python -I umcp.py cs cs/_ctcap.cs | python -I -c "import sys,json;print(json.load(sys.stdin)['data']['result'])"
r "drive 1"; for i in 1 2 3 4 5 6 7 8; do st 15; echo "up:   $(p)"; done
pr read; timeout 60 python -I umcp.py cs cs/_casrope.cs | python -I -c "import sys,json;print(json.load(sys.stdin)['data']['result'])"
r "drive -1"; for i in 1 2 3 4 5 6 7 8; do st 15; echo "down: $(p)"; done
r "drive 0"; for i in 1 2 3; do st 15; echo "held: $(p)"; done
pr read; timeout 60 python -I umcp.py cs cs/_casrope.cs | python -I -c "import sys,json;print(json.load(sys.stdin)['data']['result'])"
r stop
