#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] && { u cs/t_playstop.cs >/dev/null; wait_play False 90; }
u cs/_reimp.cs >/dev/null; sleep 3
compile || exit 1
bash dlg.sh "light default synthwave"
