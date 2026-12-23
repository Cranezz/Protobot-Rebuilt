# sawt.sh "cmd;cmd;...": all in one call (the mouse is put back every frame); "shot NAME" takes a picture
source lib.sh >/dev/null; echo "$1" | tr ';' '\n' > ../../Temp/saw.txt; u cs/_saw.cs
