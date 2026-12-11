# keeps the editor's Play mode stepping while Unity is in the background (until ticker.stop exists)
cd "$(dirname "$0")"; rm -f ticker.stop
while [ ! -f ticker.stop ]; do timeout 30 python -I umcp.py cs cs/_step30.cs > ticker.last 2>&1; done
