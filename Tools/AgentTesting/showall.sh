#!/bin/bash
# One picture of every redesigned screen (builds 176-180), for the owner. Items "owned" in memory only.
# Pictures land in Assets/Screenshots as all_NN_name.png; progress in ../../Temp/showall.txt.
cd "$(dirname "$0")"; source lib.sh
log() { echo "$(date +%T) $1" >> ../../Temp/showall.txt; }
: > ../../Temp/showall.txt
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; log "shot $1"; }
fr() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
lk() { echo "$1" > ../../Temp/locker2.txt; u cs/_locker2.cs >/dev/null; sleep 2; }
pl() { echo "$1" > ../../Temp/play.txt; u cs/_play.cs >/dev/null; sleep 3; }
state; [ "$P" = "True" ] || play
sleep 3; log "playing"
th home; fr 20
th "use default"; shot all_01_home_default
th "use dark"; shot all_02_home_superdark
th "use light"; shot all_03_home_light
th "use default"
th "own all"
th "page Servers"; sleep 3; shot all_04_multiplayer
th "page Account"; sleep 3; shot all_05_profile
th closemp; sleep 2
lk "shop Featured"; fr 10; sleep 2; shot all_06_shop
lk "case theme"; sleep 2; shot all_07_case_themes
lk "case profile"; sleep 2; shot all_08_case_profile; lk close
th "own theme.aurora theme.synthwave theme.slate theme.molten theme.nebula avatar.flame avatar.cat avatar.gem banner.stars banner.dots"; lk "inv Themes"; fr 10; shot all_09_inventory_themes
lk "inv Profile"; fr 10; shot all_10_inventory_profile
th closemp; sleep 2
th nointro; fr 10
th "appearance"; sleep 2; shot all_11_settings_appearance
th "appearance Preferences"; sleep 2; shot all_12_settings_preferences
th close
pl "open 2"; shot all_13_play_match
pl close
echo open > ../../Temp/sheet.txt; u cs/_sheet.cs; sleep 3; shot all_14_plastic_editor
echo close > ../../Temp/sheet.txt; u cs/_sheet.cs; fr 3
echo "Override Demo Robot.pbb" > ../../Temp/sample.txt; u cs/t_loadsample.cs
for i in 1 2 3 4 5 6 7 8; do fr 30; done
echo 1 > ../../Temp/closedialogs.txt; u cs/_dialogs.cs
log "robot loaded"
shot all_15_build_default
th "use dark"; sleep 2; shot all_16_build_superdark
th "use light"; sleep 2; shot all_17_build_light
th "use theme.aurora"; sleep 2; shot all_18_build_aurora_case_theme
th "use theme.synthwave"; sleep 2; shot all_19_build_synthwave_case_theme
th "use default"; sleep 2
th "menu Robot"; fr 3; shot all_20_menu_robot; th "menu Robot"; fr 2
echo MOTR > ../../Temp/ctx.txt; u cs/_ctx.cs; fr 4; shot all_21_right_click_menu; echo close > ../../Temp/ctx.txt; u cs/_ctx.cs
echo CCHL > ../../Temp/selpart.txt; u cs/_selpart.cs; fr 20; shot all_22_part_properties
echo none > ../../Temp/selpart.txt; u cs/_selpart.cs; fr 5
echo open > ../../Temp/code.txt; u cs/_code.cs; sleep 3; shot all_23_code
echo close > ../../Temp/code.txt; u cs/_code.cs; fr 3
echo start > ../../Temp/simgo.txt; u cs/_simgo.cs
fr 20; u cs/_devfocus.cs; sleep 4; fr 5; shot all_24_simulate_devices
echo stop > ../../Temp/simgo.txt; u cs/_simgo.cs; fr 10
for n in 3 0; do
  echo "open $n" > ../../Temp/nb.txt; u cs/_nb.cs; for i in 1 2; do fr 20; done; fr 3; shot all_25_notebook_$n
done
echo close > ../../Temp/nb.txt; u cs/_nb.cs; fr 5
echo save > ../../Temp/dlg.txt; u cs/_dlg.cs >/dev/null; fr 4; shot all_27_dialog_save_version
echo close > ../../Temp/dlg.txt; u cs/_dlg.cs >/dev/null; fr 2
echo "open match" > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3; do fr 20; done; shot all_28_game_setup
echo run > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4 5 6 7 8 9 10; do fr 30; done; shot all_29_match_hud
echo finish > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4 5 6; do fr 30; done
echo reveal > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4; do fr 30; done; shot all_30_score_reveal
echo exit > ../../Temp/game.txt; u cs/_game.cs; fr 10
echo page > ../../Temp/locker.txt; u cs/_locker.cs
echo "fake theme theme.aurora" > ../../Temp/locker.txt; u cs/_locker.cs
for i in $(seq 1 24); do fr 20; sleep 0.5; done; shot all_31_case_opening_theme
echo done > ../../Temp/locker.txt; u cs/_locker.cs; fr 10
echo close > ../../Temp/locker.txt; u cs/_locker.cs
th "use default"
log "DONE"
