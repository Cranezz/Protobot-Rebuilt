// (Play) Temp/blockflow.txt: "string" (open the String tool) / "sim" (Workspace Simulate, as the top bar does) /
// "stop" / "state" (whether part selection is blocked, the String tool open, the sandbox running).
var c = System.IO.File.ReadAllText("Temp/blockflow.txt").Trim();
if (c == "string") Protobot.Motion.StringTool.Begin();
if (c == "sim") Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Simulate);
if (c == "build") Protobot.Interface.Workspace.Switch(Protobot.Interface.Workspace.Kind.Build);
if (c == "stop" && Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle();
var b = Protobot.SelectionSystem.SelectionManager.Blocked;
return c + ": selection blocked " + (b != null && b()) + ", string tool " + Protobot.Motion.StringTool.Active + ", sim " + Protobot.Motion.Sandbox.Running;
