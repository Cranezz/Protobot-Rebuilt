#!/bin/bash
# Opens every redesigned screen and lists every cut-off text (cs/_clips.cs) into ../../Temp/clips.txt.
# Items "owned" in memory only. Progress in ../../Temp/cliptour.txt. Args: THEME (default "default").
cd "$(dirname "$0")"; source lib.sh
log() { echo "$(date +%T) $1" >> ../../Temp/cliptour.txt; }
: > ../../Temp/cliptour.txt; : > ../../Temp/clips.txt
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 0.5; }
fr() { echo $1 > ../../Temp/steps.txt; u cs/t_step.cs >/dev/null; }
ck() { fr ${2:-4}; echo "$1" > ../../Temp/clipname.txt; u cs/_clips.cs >/dev/null; log "checked $1"; }
lk() { echo "$1" > ../../Temp/locker2.txt; u cs/_locker2.cs >/dev/null; }
pl() { echo "$1" > ../../Temp/play.txt; u cs/_play.cs >/dev/null; }
state; [ "$P" = "True" ] || play
sleep 2; log "playing"
th "use ${1:-default}"
th "own all"
th closemp; fr 3
# home menu (put back by reopening the launch window)
u cs/_homeopen.cs >/dev/null; ck home 10
for p in Servers Leaderboard Events Account; do th "page $p"; ck "mp_$p" 10; done
for s in Featured Themes Profile Robot Skins Crates; do lk "shop $s"; ck "shop_$s" 10; done
for c in bronze silver gold diamond hat neon finish color charm theme profile plate workbench pit champion; do lk "case $c"; ck "case_$c" 6; lk close; done
for s in Themes Profile Skins Charms Effects; do lk "inv $s"; ck "inv_$s" 10; done
th closemp; fr 3
th nointro; fr 5
for s in Preferences Appearance Graphics Keys Controller; do th "appearance $s"; ck "settings_$s" 6; done
u cs/_prefsections.cs >/dev/null
th close; fr 3
for n in 0 1 2 3; do pl "open $n"; ck "play_$n" 8; done
pl close; fr 3
echo open > ../../Temp/sheet.txt; u cs/_sheet.cs; ck plastic 8
echo close > ../../Temp/sheet.txt; u cs/_sheet.cs; fr 3
echo "Override Demo Robot.pbb" > ../../Temp/sample.txt; u cs/t_loadsample.cs
for i in 1 2 3 4 5 6 7 8; do fr 30; done
echo 1 > ../../Temp/closedialogs.txt; u cs/_dialogs.cs
log "robot loaded"
ck build 4
for m in File Edit View Robot Help; do th "menu $m"; ck "menu_$m" 3; th "menu $m"; fr 2; done
for part in MOTR CCHL SCRW BRAN; do echo $part > ../../Temp/ctx.txt; u cs/_ctx.cs; ck "ctx_$part" 3; echo close > ../../Temp/ctx.txt; u cs/_ctx.cs; done
echo CCHL > ../../Temp/selpart.txt; u cs/_selpart.cs; ck props_style 20
echo 1 > ../../Temp/proptab.txt; u cs/_proptab.cs; ck props_actions 6
echo 0 > ../../Temp/proptab.txt; u cs/_proptab.cs
echo MOTR > ../../Temp/selpart.txt; u cs/_selpart.cs; ck props_motor 20
echo none > ../../Temp/selpart.txt; u cs/_selpart.cs; fr 5
for tab in 1 2; do echo $tab > ../../Temp/partstab.txt; u cs/_partstab.cs >/dev/null; ck "parts_tab$tab" 8; done
echo 0 > ../../Temp/partstab.txt; u cs/_partstab.cs >/dev/null
echo open > ../../Temp/code.txt; u cs/_code.cs; ck code 8
echo close > ../../Temp/code.txt; u cs/_code.cs; fr 3
echo start > ../../Temp/simgo.txt; u cs/_simgo.cs
fr 20; u cs/_devfocus.cs; ck simulate 8
echo stop > ../../Temp/simgo.txt; u cs/_simgo.cs; fr 10
for n in 0 1 2 3 4 5; do echo "open $n" > ../../Temp/nb.txt; u cs/_nb.cs; fr 20; ck "notebook_$n" 20; done
echo close > ../../Temp/nb.txt; u cs/_nb.cs; fr 5
echo save > ../../Temp/dlg.txt; u cs/_dlg.cs >/dev/null; ck dialog_save 4
echo close > ../../Temp/dlg.txt; u cs/_dlg.cs >/dev/null; fr 2
echo "open match" > ../../Temp/game.txt; u cs/_game.cs; fr 20; fr 20; ck game_setup 20
echo run > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4 5 6 7 8 9 10; do fr 30; done; ck match_hud 4
echo finish > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4 5 6; do fr 30; done
echo reveal > ../../Temp/game.txt; u cs/_game.cs
for i in 1 2 3 4; do fr 30; done; ck score_reveal 4
echo exit > ../../Temp/game.txt; u cs/_game.cs; fr 10
echo "open skills" > ../../Temp/game.txt; u cs/_game.cs; fr 20; fr 20; ck skills_setup 20
echo exit > ../../Temp/game.txt; u cs/_game.cs; fr 10
th "use default"
log "DONE"
