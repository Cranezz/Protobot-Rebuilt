// (Play) The open build in short: parts, lowest point, size, front motors, names, keys, sides, holes found, camera.
var manager = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>();
var sb = new System.Text.StringBuilder("path " + manager.buildPath + "\n");
var box = Protobot.Interface.PageStyle.RobotBounds();
sb.AppendLine("box " + (box.HasValue ? box.Value.min + " .. " + box.Value.max : "none") + " parts " + Protobot.PartsManager.FindLoadedObjects().Count);
foreach (var m in Protobot.Motion.MotorDrive.Live()) sb.AppendLine(m.Label + " side '" + Protobot.Motion.Controls.Side(m.gameObject) + "' keys " + Protobot.Motion.Controls.ForwardKey(m.gameObject) + "/" + Protobot.Motion.Controls.ReverseKey(m.gameObject));
sb.AppendLine("drive " + Protobot.Motion.Controls.Drive + " holes " + UnityEngine.Object.FindObjectsByType<Protobot.HoleDetector>(FindObjectsSortMode.None).Sum(d => d.holes.Count) + " frame " + Time.frameCount + " t " + Time.time + " fixed " + Time.fixedTime);
sb.AppendLine("sandbox " + Protobot.Motion.Sandbox.Running + " dialogs " + Protobot.Interface.Dialog.OpenCount + " home " + Protobot.Interface.HomeWindow.Shown + " workspace " + Protobot.Interface.Workspace.Current);
var i = Protobot.Motion.Sandbox.Instance;
if (i != null) sb.AppendLine("view " + i.View + " bodies");
return sb.ToString();
