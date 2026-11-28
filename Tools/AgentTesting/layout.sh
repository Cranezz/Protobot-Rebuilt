# Play-tests the layout rework (build 89): compile, Play, the top bar's workspaces, menus, chips, view toggles.
cd "$(dirname "${BASH_SOURCE[0]}")" || exit 1
. ./lib.sh
L() { echo "$1" > ../../Temp/layout.txt; u cs/t_layout.cs; }
[ "$1" = "nocompile" ] || compile
play
step "layout"
L "home off"; sleep 2
L "state"
L "shot layout_empty"
L "open Override Demo Robot"; sleep 8
L "state"
L "shot layout_demo"
for m in File Edit View Robot Help; do L "menu $m"; L "close"; done
L "menu View"; L "shot layout_view_menu"; L "close"
L "click Notebook"; sleep 1; L "shot layout_notebook"; L "close"
L "flip 0"; sleep 1; L "menu View"; L "close"; L "flip 0"
L "click Simulate"; sleep 6; L "state"; L "shot layout_sim"
L "click Code"; sleep 3; L "state"; L "shot layout_code"
L "click Build"; sleep 4; L "state"
L "click Play"; sleep 2; L "state" | head -1; L "shot layout_play"
L "click Code"; sleep 2; L "state" | head -1
L "click Play"; sleep 1; L "click Build"; sleep 1; L "state" | head -1
grep -a "NullReference\|MissingReference\|Exception" "$LOG" | tail -8
