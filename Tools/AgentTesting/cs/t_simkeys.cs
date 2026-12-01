// (Play, simulating) why keys might not drive: Temp/simkeys.txt "flags" / "press KEY FRAMES" (holds a key through the
// Input System for some updates, then reports the motors' commands)
var a = System.IO.File.ReadAllText("Temp/simkeys.txt").Trim().Split(' ');
System.Func<string> Flags = () => "typing " + Protobot.InputEvents.TextInput.IsTyping + " paused " + Protobot.InputEvents.TextInput.ShortcutsPaused
    + " (dialogs " + Protobot.Interface.Dialog.OpenCount + " play " + Protobot.Game.PlayPage.IsOpen + " notebook " + Protobot.Interface.NotebookPage.IsOpen + " online " + Protobot.Online.OnlineWindow.IsOpen + ")"
    + " drive " + Protobot.Motion.Sandbox.DriveEnabled + " sandbox " + Protobot.Motion.Sandbox.Running + " selected " + (UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject?.name ?? "-");
if (a[0] == "flags") {
    var o = Flags() + "\n";
    foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) o += m.Label + " keys " + Protobot.Motion.Controls.ForwardKey(m.gameObject) + "/" + Protobot.Motion.Controls.ReverseKey(m.gameObject) + " side " + Protobot.Motion.Controls.Side(m.gameObject) + " cmd " + m.Command.ToString("F2") + "\n";
    o += "drive layout " + Protobot.Motion.Controls.BuildDrive;
    return o;
}
if (a[0] == "press") {
    var key = (UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), a[1]);
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
    UnityEngine.InputSystem.InputSystem.Update();
    return "pressed " + key + "; held " + UnityEngine.InputSystem.Keyboard.current[key].isPressed;
}
if (a[0] == "read") {
    var o = "";
    foreach (var m in Protobot.Motion.MotorDrive.All) if (m != null) o += m.Label + " cmd " + m.Command.ToString("F2") + " level " + m.Level.ToString("F2") + "; ";
    return o;
}
if (a[0] == "hold") { Protobot.Motion.Controls.TestHeld.Add((UnityEngine.InputSystem.Key)System.Enum.Parse(typeof(UnityEngine.InputSystem.Key), a[1])); return "holding " + a[1]; }
if (a[0] == "let") { Protobot.Motion.Controls.TestHeld.Clear(); return "let go"; }
if (a[0] == "release") { UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState()); UnityEngine.InputSystem.InputSystem.Update(); return "released"; }
return "?";
