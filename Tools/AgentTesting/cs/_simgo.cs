// (Play) Temp/simgo.txt: "start" (Sandbox.Begin), "stop".
var c = System.IO.File.ReadAllText("Temp/simgo.txt").Trim();
if (c == "start") { Protobot.Motion.Sandbox.Begin(); return "running " + Protobot.Motion.Sandbox.Running; }
if (c == "stop") { if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle(); return "running " + Protobot.Motion.Sandbox.Running; }
return "?";
