#!/bin/bash
# Helpers for looking at the newcomer screens (growth phase 1): source it, then: click NAME, frames N, pic NAME,
# theme ID, clips NAME, newcomer / nonewcomer (before Play: the app thinks nobody has built anything here).
cd "$(dirname "${BASH_SOURCE[0]}")"; source lib.sh
T=../../Temp
click() { echo "click $1" > $T/menu.txt; u cs/t_menu.cs; }
frames() { echo "${1:-10}" > $T/steps.txt; u cs/t_step.cs >/dev/null; }
pic() { echo "$1" > $T/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
theme() { echo "use $1" > $T/theme.txt; u cs/_theme.cs >/dev/null; frames 5; }
clips() { echo "$1" > $T/clipname.txt; rm -f $T/clips.txt; u cs/_clips.cs; [ -f $T/clips.txt ] && cat $T/clips.txt; }
newcomer() { echo yes > $T/newcomer.txt; }
nonewcomer() { rm -f $T/newcomer.txt; }
n() { echo "$1" > $T/p1new.txt; u cs/_p1new.cs; }        # new / mark / say (cs/_p1new.cs)
go() { local k; for k in $(seq 1 $1); do frames 30; sleep 0.3; done; }
playpage() { echo "open $1" > $T/play.txt; u cs/_play.cs; frames 5; sleep 1; }
game() { echo "$1" > $T/game.txt; u cs/_game.cs; }
speed() { echo $1 > $T/capdt.txt; u cs/_capdt.cs; }      # game speed while stepping (8 is fine; 1 = normal)
sample() { echo "$1|$2" > $T/sopen.txt; echo 'Protobot.Interface.SamplesWindow.Open(); return "";' > cs/_samwin.cs; u cs/_samwin.cs; frames 3; u cs/_sopen.cs; }   # sample Open|Drive NAME
unsaved() { echo "$1" > $T/unsaved.txt; u cs/_unsaved.cs; frames 3; }
