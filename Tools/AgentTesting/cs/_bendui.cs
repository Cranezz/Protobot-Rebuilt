// (Play, live, after cs/t_ignorefocus.cs) the redone Bend tool (build 175). Temp/bendui.txt, one command:
//   rig                    clears the build: a 5x15 plate "BendPlate" at (0,1,0), a 12" HS shaft "BendShaft" at (0,1,6) along x
//   cam X Y Z DIST         camera looking down at (X,Y,Z) from DIST, a little from the front
//   tool                   selects the Bend tool
//   hover NAME S           mouse to the middle line of part NAME at S inches from its end A
//   screen X Y [down]      mouse to screen (X, Y), button down or up
//   button LABEL           clicks the Bend panel's button named LABEL (the first)
//   field LABEL VALUE      types VALUE in the panel's LABEL field (Position, Angle, Direction, Inside) and ends the edit
//   seg LABEL              clicks a segmented choice named LABEL in the panel (End A, End B, Auto, Across, Lengthwise)
//   key enter|esc          presses a key
//   state                  the tool's values, the part's saved bends and where its ends are
//   shot NAME              screen to Temp/NAME.png
var cmd = System.IO.File.ReadAllText("Temp/bendui.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static;
var T = typeof(Protobot.Tools.BendTool);
var tool = UnityEngine.Object.FindFirstObjectByType<Protobot.Tools.BendTool>();
System.Func<string, GameObject> Part = n => { foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name == n) return o; return null; };
System.Action<Vector2, bool> Mouse = (p, down) => {
  var st = new UnityEngine.InputSystem.LowLevel.MouseState { position = p };
  if (down) st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, st);
};
System.Func<string, Transform> Panel = n => { var root = Protobot.Interface.Interface.Root; if (root == null) return null; var p = root.Find("Bend Panel"); return p; };
System.Func<Transform, string, System.Collections.Generic.List<Transform>> Named = (root, n) => { var list = new System.Collections.Generic.List<Transform>(); foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == n) list.Add(t); return list; };
if (cmd[0] == "rig") {
  Protobot.PartsManager.DestroyLoadedObjects();
  var a = Protobot.EditorTools.MotionTestRig.Make("PLTE-5-15", new Vector3(0f, 1f, 0f), Quaternion.Euler(90f, 0f, 0f)); a.name = "BendPlate";
  var b = Protobot.EditorTools.MotionTestRig.Make("SHFT-High Strength-12", new Vector3(-6f, 1.5f, 0f), Quaternion.identity); b.name = "BendShaft";
  var lk = Protobot.EditorTools.MotionTestRig.Make("VXHARDWARE-Rubber Link", new Vector3(6f, 1.5f, 0f), Quaternion.identity); lk.name = "BendLink";
  return "rig: link " + lk.GetComponent<Renderer>().bounds.size.ToString("F2") + " plate " + a.GetComponent<Renderer>().bounds.size.ToString("F2") + ", shaft " + b.GetComponent<Renderer>().bounds.size.ToString("F2");
}
if (cmd[0] == "cam") {
  var c = new Vector3(float.Parse(cmd[1], inv), float.Parse(cmd[2], inv), float.Parse(cmd[3], inv)); var d = float.Parse(cmd[4], inv);
  var cam = Camera.main.transform; var off = cmd.Length > 7 ? new Vector3(float.Parse(cmd[5], inv), float.Parse(cmd[6], inv), float.Parse(cmd[7], inv)) : new Vector3(0f, 0.8f, -0.6f); cam.position = c + off.normalized * d; cam.LookAt(c); return "cam";
}
if (cmd[0] == "tool") { Protobot.Interface.ToolRail.Select("Bend"); return "bend tool"; }
if (cmd[0] == "hover") {
  var p = Part(cmd[1]); var s = float.Parse(cmd[2], inv);
  var (local, _) = Protobot.Tools.PartBend.CenterAt(p, s, Protobot.Tools.PartBend.SavedBends(p));
  var w = Protobot.Tools.PartBend.ToWorld(p, local);
  var sp = (Vector2)Camera.main.WorldToScreenPoint(w);
  Mouse(sp, cmd.Length > 3 && cmd[3] == "down"); return "mouse " + sp;
}
if (cmd[0] == "screen") { var sp = new Vector2(float.Parse(cmd[1], inv), float.Parse(cmd[2], inv)); Mouse(sp, cmd.Length > 3 && cmd[3] == "down"); return "mouse " + sp; }
if (cmd[0] == "probe") {
  var p = Part(cmd[1]); var s = float.Parse(cmd[2], inv); var sb2 = new System.Text.StringBuilder();
  var bends = Protobot.Tools.PartBend.SavedBends(p);
  var (local, _) = Protobot.Tools.PartBend.CenterAt(p, s, bends);
  var w = Protobot.Tools.PartBend.ToWorld(p, local);
  var ray = Camera.main.ScreenPointToRay(Camera.main.WorldToScreenPoint(w));
  if (Physics.Raycast(ray, out var h, Mathf.Infinity, LayerMask.GetMask("Default")))
    sb2.Append("hit " + h.collider.name + " at " + h.point.ToString("F3") + " center " + w.ToString("F3") + " along " + Protobot.Tools.PartBend.Along(p, h.point, bends).ToString("F3"));
  else { sb2.Append("no hit; layer " + LayerMask.LayerToName(p.layer)); foreach (var c in p.GetComponentsInChildren<Collider>(true)) sb2.Append(" | " + c.name + " " + c.GetType().Name + " en " + c.enabled + " L " + LayerMask.LayerToName(c.gameObject.layer) + " b " + c.bounds.size.ToString("F2")); }
  return sb2.ToString();
}
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undo"; }
if (cmd[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redo"; }
if (cmd[0] == "nth") {
  var root = Panel(""); if (root == null) return "no panel";
  var n = int.Parse(cmd[1]); var label = string.Join(" ", cmd, 2, cmd.Length - 2); var k = 0;
  foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == label && ++k == n) { b.onClick.Invoke(); return "clicked " + label + " #" + n; }
  return "no button " + label + " #" + n;
}
if (cmd[0] == "button" || cmd[0] == "seg") {
  var root = Panel(""); if (root == null) return "no panel";
  var label = string.Join(" ", cmd, 1, cmd.Length - 1);
  foreach (var b in root.GetComponentsInChildren<UnityEngine.UI.Button>()) if (b.name == label) { b.onClick.Invoke(); return "clicked " + label; }
  return "no button " + label;
}
if (cmd[0] == "field") {
  var root = Panel(""); if (root == null) return "no panel";
  var f = Named(root, cmd[1] + " Field"); if (f.Count == 0) return "no field " + cmd[1];
  var input = f[0].GetComponent<TMPro.TMP_InputField>(); var v = string.Join(" ", cmd, 2, cmd.Length - 2);
  input.text = v; input.onEndEdit.Invoke(v); return "typed " + v + " in " + cmd[1];
}
if (cmd[0] == "key") {
  var k = cmd[1] == "enter" ? UnityEngine.InputSystem.Key.Enter : UnityEngine.InputSystem.Key.Escape;
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(k));
  return "key " + cmd[1] + " down (send 'key up' after)";
}
if (cmd[0] == "keyup") { UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState()); return "keys up"; }
if (cmd[0] == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + cmd[1] + ".png")); return "shot " + Screen.width + "x" + Screen.height; }
if (cmd[0] == "state") {
  var sb = new System.Text.StringBuilder();
  if (tool == null) return "no bend tool";
  var part = (GameObject)T.GetField("part", bf).GetValue(tool);
  sb.Append("part " + (part != null ? part.name : "none") + " editing " + T.GetField("editing", bf).GetValue(tool) + " center " + ((float)T.GetField("center", bf).GetValue(tool)).ToString("F4")
    + " angle " + T.GetField("angle", bf).GetValue(tool) + " toward " + T.GetField("toward", bf).GetValue(tool) + " rscale " + ((float)T.GetField("radiusScale", bf).GetValue(null)).ToString("F3")
    + " keep " + T.GetField("keep", bf).GetValue(null) + " fromB " + T.GetField("measureFromB", bf).GetValue(null) + " hovered " + T.GetField("hovered", bf).GetValue(tool) + " dragging " + T.GetField("dragging", bf).GetValue(tool) + "\n");
  var plan = (Protobot.Tools.PartBend.Plan)T.GetField("plan", bf).GetValue(tool);
  if (plan != null) sb.Append("plan partMoves " + plan.partMoves + " tied " + plan.tied + "\n");
  foreach (var n in new[] { "BendPlate", "BendShaft" }) {
    var p = Part(n); if (p == null) continue;
    sb.Append(n + " state '" + p.GetComponent<Protobot.SavedObject>().state + "' pos " + p.transform.position.ToString("F3") + " rot " + p.transform.eulerAngles.ToString("F1") + "\n");
  }
  var pr = Panel("");
  sb.Append("panel " + (pr != null && pr.gameObject.activeInHierarchy));
  if (pr != null && pr.gameObject.activeInHierarchy) foreach (var t in pr.GetComponentsInChildren<TMPro.TMP_Text>()) if (t.text.Length > 0 && t.text.Length < 80) sb.Append(" | " + t.text);
  return sb.ToString();
}
return "?";
