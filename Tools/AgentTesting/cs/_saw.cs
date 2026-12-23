// (Play, #40) Temp/saw.txt, a command a line: rig ID [x y z rx ry rz], cam PITCH YAW DIST, tool, state, call Method [int|float args], cut, undo, parts
var o = new System.Text.StringBuilder(); var inv = System.Globalization.CultureInfo.InvariantCulture; System.Func<string, float> F = s => float.Parse(s, inv);
var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var T = typeof(Protobot.Tools.PartSaw); System.Func<object> S = () => T.GetField("active", BF).GetValue(null); System.Func<string, object> G = n => T.GetField(n, BF).GetValue(S());
System.Func<string> Parts = () => string.Join(" | ", Protobot.PartsManager.FindLoadedObjects().Where(p => p != null && p.activeInHierarchy).Select(p => p.name + " " + p.GetComponent<Renderer>().bounds.size.ToString("F3")).ToArray());
var PT = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor"); System.Action<int> Step = n => PT.GetMethod("Frames").Invoke(null, new object[] { n });
Vector2 mpos = new Vector2(5, 5); bool mdown = false; var tm = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("TestMouse"); System.Action Put = () => {}; System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera> hook = (rc, cam) => { tm.MakeCurrent(); UnityEngine.InputSystem.LowLevel.InputState.Change(tm, new UnityEngine.InputSystem.LowLevel.MouseState { position = mpos }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, mdown)); };
UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += hook; Step(1); try {
foreach (var raw in System.IO.File.ReadAllLines("Temp/saw.txt")) { var c = raw.Trim().Split(' '); if (c[0] == "") continue; o.Append("> " + raw + "  ");
  if (c[0] == "rig") { Protobot.Online.OnlineLaunch.CloseLaunchWindow(); Protobot.Interface.ToolRail.Select("Transform"); foreach (var x in Protobot.PartsManager.FindLoadedObjects().ToList()) UnityEngine.Object.DestroyImmediate(x);
    var g = Protobot.PartsManager.GeneratePart(c[1].Replace("_", " "), new Vector3(0, 3, 0), c.Length > 4 ? Quaternion.Euler(F(c[2]), F(c[3]), F(c[4])) : Quaternion.identity); g.name = "S"; Physics.SyncTransforms();
    var mgr = GameObject.Find("Primary Selection Manager").GetComponent<Protobot.SelectionSystem.SelectionManager>(); mgr.SetCurrent(new Protobot.SelectionSystem.ObjectSelection { gameObject = g }); }
  if (c[0] == "cam") { var g = Protobot.PartsManager.FindLoadedObjects().First(p => p.activeInHierarchy); Protobot.PivotCamera.Main.SetTransform(g.GetComponent<Renderer>().bounds.center, new Vector3(F(c[1]), F(c[2]), 0), -F(c[3])); }
  if (c[0] == "tool") Protobot.Interface.ToolRail.Select(c.Length > 1 ? c[1] : "Saw");
  if (c[0] == "call") { var m = T.GetMethod(c[1], BF); var ps = m.GetParameters(); var a = new object[ps.Length]; for (var i = 0; i < a.Length; i++) a[i] = ps[i].ParameterType == typeof(int) ? (object)int.Parse(c[2 + i]) : ps[i].ParameterType == typeof(bool) ? c[2 + i] == "1" : (object)F(c[2 + i]); m.Invoke(S(), a); }
  if (c[0] == "at" || c[0] == "to" || c[0] == "px" || c[0] == "let" || c[0] == "grab") {
    var ms = UnityEngine.InputSystem.Mouse.current; var p = (GameObject)G("part"); var L = (float)T.GetProperty("HandleLength", BF).GetValue(S()); var held = c[0] == "to" || c[0] == "px" || c[0] == "grab";
    System.Func<int, Vector3> A = i => i == 0 ? p.transform.right : i == 1 ? p.transform.up : p.transform.forward; var ce = (Vector3)G("center"); Vector2 pos = mpos;
    if (c[0] == "at") { Vector3 w = ce; if (c[1] == "arrow") w = ce + A(int.Parse(c[2])) * L * F(c[3]); if (c[1] == "ring") { var a = A(int.Parse(c[2])); var side = A((int.Parse(c[2]) + 1) % 3); w = ce + a * L * 0.74f + Quaternion.AngleAxis(F(c[3]), a) * side * L * 0.2f; } if (c[1] == "off") w = ce + Vector3.up * 30f; pos = (Vector2)Camera.main.WorldToScreenPoint(w); }
    if (c[0] == "to") { var s0 = (Vector3)G("dragStartCenter"); var d = (Vector3)G("dragDirection"); if (c[1] == "in") { var sp = (Vector3)G("dragStartPixel"); pos = (Vector2)sp + (Vector2)(Camera.main.WorldToScreenPoint(s0 + d * F(c[2])) - Camera.main.WorldToScreenPoint(s0)); }
      if (c[1] == "deg") pos = (Vector2)Camera.main.WorldToScreenPoint(s0 + Quaternion.AngleAxis(F(c[2]), d) * (Vector3)G("dragZero")); }
    if (c[0] == "px") pos += new Vector2(F(c[1]), F(c[2]));
mpos = pos; Put(); if (c[0] != "grab") mdown = held;
    if (c[0] == "grab") { mdown = true; Put(); Step(1); if (G("dragging").ToString() == "None") { o.Append("(by hand, on top " + T.GetMethod("OnTop", BF).Invoke(null, null) + ", pressed " + tm.leftButton.wasPressedThisFrame + ") "); if (G("hover").ToString() != "None") T.GetMethod("StartDrag", BF).Invoke(S(), new object[] { G("hover"), G("hoverAxis") }); } } }
  if (c[0] == "shot") { for (var k = 0; k < 3; k++) { Put(); Step(1); } PT.GetMethod("Screenshot").Invoke(null, new object[] { c[1] }); }
  for (var k = 0; k < 3; k++) { Put(); Step(1); }
  if (c[0] == "ref" || c[0] == "point") { var FP = typeof(Protobot.Tools.PartSaw).Assembly.GetTypes().First(t => t.Name == "FeaturePicker"); var ft = FP.GetNestedType("Feature", BF); var f = System.Activator.CreateInstance(ft); var p = (GameObject)G("part");
    ft.GetField("point").SetValue(f, p.GetComponent<Renderer>().bounds.center + p.transform.rotation * new Vector3(F(c[1]), F(c[2]), F(c[3]))); ft.GetField("part").SetValue(f, p); ft.GetField("normal").SetValue(f, Vector3.up); T.GetMethod(c[0] == "ref" ? "SetReference" : "MovePlaneTo", BF).Invoke(S(), new object[] { f }); }
  if (c[0] == "all") T.GetField("cutAll", BF).SetValue(null, c[1] == "1");
  if (c[0] == "second") { var g2 = Protobot.PartsManager.GeneratePart("CCHL-1x2-5", new Vector3(0, 5, 0), Quaternion.identity); g2.name = "B"; }
  if (c[0] == "straight") o.Append("straight " + T.GetMethod("StraightIndex", BF).Invoke(S(), null) + " ");
  if (c[0] == "cut") T.GetMethod("ApplyCut", BF).Invoke(S(), null);
  if (c[0] == "undo") { UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo(); DG.Tweening.DOTween.CompleteAll(); }
  if (c[0] == "parts" || c[0] == "undo" || c[0] == "cut") o.Append(Parts());
  if (c[0] == "state" && S() != null && G("part") != null && (GameObject)G("part") != null) { var p = (GameObject)G("part"); var q = Quaternion.Inverse(p.transform.rotation); o.Append("mouse " + (UnityEngine.InputSystem.Mouse.current.position.ReadValue() - mpos).magnitude.ToString("F0") + " off, mode " + G("mode") + " hover " + G("hover") + G("hoverAxis") + " drag " + G("dragging") + " normal(part) " + (q * (Vector3)G("normal")).ToString("F3") + " measure " + (q * (Vector3)G("measureAxis")).ToString("F3") + " center from box " + (q * ((Vector3)G("center") - p.GetComponent<Renderer>().bounds.center)).ToString("F4") + " distance " + ((float)T.GetProperty("Distance", BF).GetValue(S())).ToString("F4") + " tilt " + ((float)T.GetProperty("Tilt", BF).GetValue(S())).ToString("F2")); }
  o.AppendLine(); }
} finally { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= hook; UnityEngine.InputSystem.InputSystem.RemoveDevice(tm); }
return o.ToString();
