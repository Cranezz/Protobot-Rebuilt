# The Build together window as the owner sees it with one joiner (test build in Build/Test). Usage: bash bt_shot.sh
cd "$(dirname "$0")"; source lib.sh
GUESTLOG="C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Tools/AgentTesting/guest.log"
play
(cd ../..; echo "Override Demo Robot.pbb" > Temp/sample.txt); u cs/t_loadsample.cs; sleep 8
rm -f ../../Temp/bt_code.txt; (cd ../..; echo share > Temp/bt.txt); u cs/t_bt.cs
for i in $(seq 1 30); do [ -f ../../Temp/bt_code.txt ] && break; sleep 2; done
CODE=$(awk '{print $2}' ../../Temp/bt_code.txt)
rm -f "$GUESTLOG"
powershell -NoProfile -Command "\$p = Start-Process -FilePath 'C:\Dev\ProtobotRebuiltV2\Build\Test\ProtobotRebuiltV2.exe' -ArgumentList '-profile p2 -age-test adult -buildjoin $CODE -logFile $GUESTLOG' -WindowStyle Minimized -PassThru; \$p.Id" > guest.pid
for i in $(seq 1 60); do grep -q "loaded:" "$GUESTLOG" 2>/dev/null && break; sleep 3; done
sleep 4
printf 'Protobot.Interface.BuildTogetherUi.Open();\nreturn "open";\n' > cs/_btopen.cs; u cs/_btopen.cs; rm cs/_btopen.cs; sleep 1
(cd ../..; echo "shot bt_owner" > Temp/layout.txt); u cs/t_layout.cs
(cd ../..; echo leave > Temp/bt.txt); u cs/t_bt.cs; sleep 3
powershell -NoProfile -Command "Stop-Process -Id $(cat guest.pid) -Force -ErrorAction SilentlyContinue"
