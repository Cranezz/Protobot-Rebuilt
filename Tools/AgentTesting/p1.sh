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
