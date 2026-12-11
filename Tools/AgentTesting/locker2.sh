#!/bin/bash
# Shop + Inventory screenshots (owned items faked in memory). Args: THEMES.
cd "$(dirname "$0")"; source lib.sh
state; [ "$P" = "True" ] || play
sleep 2
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
lk() { echo "$1" > ../../Temp/locker2.txt; u cs/_locker2.cs >/dev/null; sleep 2; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th home
for t in ${1:-default}; do
  th "use $t"; sleep 1
  lk "shop Featured"; sleep 3; shot "lk_shop_$t"
  lk "case theme"; sleep 2; shot "lk_case_$t"; lk close
  lk "inv Charms"; sleep 2; shot "lk_empty_$t"
  th "own theme.aurora theme.synthwave theme.slate theme.molten avatar.flame avatar.cat avatar.gem banner.stars banner.dots charm.duck charm.dice hat.crown aura.gold neon.pulse finish.zebra color.candy.red"
  lk "inv Themes"; sleep 3; shot "lk_themes_$t"
  lk "inv Profile"; sleep 3; shot "lk_profile_$t"
  lk "inv Effects"; sleep 3; shot "lk_effects_$t"
  th "page Account"; sleep 3; shot "lk_account_$t"
  th closemp; sleep 2
done
th "use default"
