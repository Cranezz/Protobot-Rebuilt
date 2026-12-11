#!/bin/bash
cd "$(dirname "$0")"; source lib.sh
compile || exit 1
bash sheet.sh "light"
bash code.sh "default light crimson"
bash hud.sh "default light"
