# winch_hold.sh SIDE PAWL(pawl|nopawl) BANDS: builds the winch rig, winds the load in, stops, and watches the gear.
cd "$(dirname "$0")"; . ./winch.sh
w "rig $1 $2" >/dev/null && w "step 150" >/dev/null && w "finish 3 $3" | grep band
w "wind 720" | grep turned
w sim >/dev/null; w "step 60" >/dev/null
w "drive 1" >/dev/null; w "step 40" >/dev/null; w read | head -1
w "drive 0" >/dev/null
for i in 1 2 3; do w "step 120" >/dev/null; w read | head -1; done
w "drive -1" >/dev/null; w "step 120" >/dev/null; echo "driven back:"; w read | head -1
w "drive 0" >/dev/null; w stop >/dev/null
