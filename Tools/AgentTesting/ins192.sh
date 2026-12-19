#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
[ "$1" = "compile" ] && { compile; shift; }
state; [ "$P" = "True" ] || play
c() { echo "$*" > ../../Temp/ins192.txt; u cs/_ins192.cs; }
if [ "$1" = "load" ]; then
  echo "${2:-6 Motor Drive (3.25 omni, 360 rpm).pbb}" > ../../Temp/sample.txt; u cs/t_loadsample.cs
  echo 30 > ../../Temp/steps.txt
  for i in 1 2 3 4 5 6 7 8; do u cs/t_step.cs >/dev/null; done
  shift 2
fi
for a in "$@"; do c $a; done
