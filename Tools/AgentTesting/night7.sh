#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
sed -i 's#Scripts/Game/GameUi.cs#Scripts/Game/ScoreReveal.cs#' cs/_reimp.cs
u cs/_reimp.cs >/dev/null; sleep 3
compile || exit 1
bash reveal.sh "default light"
th() { echo "$1" > ../../Temp/theme.txt; u cs/_theme.cs >/dev/null; sleep 1; }
shot() { echo "$1" > ../../Temp/shot.txt; u cs/_shotstep.cs >/dev/null; sleep 2; }
th "use default"; th "menu File"; shot "menu_file_default"; th "menu File"
