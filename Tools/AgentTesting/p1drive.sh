#!/bin/bash
# Home menu > Drive a robot (or another sample: Temp name in $1), then a picture ($2).
source "$(dirname "$0")/p1.sh"
state; [ "$P" = "True" ] || { play; echo home > $T/theme.txt; u cs/_theme.cs >/dev/null; }
u cs/_homeopen.cs >/dev/null; frames 10; click "Drive a robot"
for i in 1 2 3 4 5 6 7 8; do frames 30; sleep 0.3; done
pic "${1:-p1_drive}"; u cs/_where.cs; ./errs.sh
