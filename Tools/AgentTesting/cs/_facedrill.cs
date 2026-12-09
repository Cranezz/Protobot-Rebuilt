// (Play) Drill: a new hole on a C-channel's face. Temp/facedrill.txt: "rig" (a channel at 300,0,300, camera on it),
// "drill DX DZ" (PartDrilling.FaceDrill at the web hole nearest the middle + (DX, DZ) inches), "info", "reload"
// (a new copy with the same saved state), "undo", "tool" (Drill tool on), "mouse DX DZ" + "click" (the real tool).
var cmd = System.IO.File.ReadAllText("Temp/facedrill.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var ch = GameObject.Find("DrillCh");
System.Func<GameObject, Protobot.HoleCollider> Mid = o => { Protobot.HoleCollider best = null; foreach (var h in Protobot.Tools.PartDrilling.Holes(o)) if (Mathf.Abs(Vector3.Dot(h.transform.forward, Vector3.up)) > 0.99f && (best == null || (h.transform.position - o.GetComponent<Renderer>().bounds.center).sqrMagnitude < (best.transform.position - o.GetComponent<Renderer>().bounds.center).sqrMagnitude)) best = h; return best; };
System.Func<float, float, Vector3> Spot = (dx, dz) => { var m = Mid(ch).transform.position; var top = ch.GetComponent<Renderer>().bounds.max.y; return new Vector3(m.x + dx, m.y, m.z + dz); };
if (cmd[0] == "rig") {
  if (ch != null) UnityEngine.Object.DestroyImmediate(ch);
  ch = Protobot.EditorTools.MotionTestRig.Make("CCHL-1x2-10", new Vector3(300, 0, 300), Quaternion.Euler(-90, 0, 0)); ch.name = "DrillCh";
  Physics.SyncTransforms();
  var cam = Camera.main.transform; var c = ch.GetComponent<Renderer>().bounds.center;
  cam.position = c + new Vector3(0, 4f, -2.5f); cam.LookAt(c);
  return "rig, mid hole " + Mid(ch).transform.position.ToString("F3") + " holes " + Protobot.Tools.PartDrilling.Holes(ch).Count;
}
if (cmd[0] == "drill") {
  var p = Spot(float.Parse(cmd[1], inv), float.Parse(cmd[2], inv));
  var t = ch.transform; var n = t.InverseTransformDirection(Vector3.up);
  // from above: the point on the web's top face
  RaycastHit hit; if (!Physics.Raycast(p + Vector3.up * 3f, Vector3.down, out hit, 10f, LayerMask.GetMask("Default"))) return "no face under";
  Vector3 middle; float thick;
  if (!Protobot.Tools.PartDrilling.FaceWall(ch, t.InverseTransformPoint(hit.point), t.InverseTransformDirection(hit.normal).normalized, out middle, out thick)) return "no wall";
  var before = new Protobot.Tools.DrillElement(ch);
  var ok = Protobot.Tools.PartDrilling.FaceDrill(ch, middle, t.InverseTransformDirection(hit.normal).normalized, float.Parse(cmd.Length > 3 ? cmd[3] : "0.171875", inv));
  if (ok) { Protobot.Tools.PartDrilling.RecordFace(ch.GetComponent<Protobot.SavedObject>(), middle, t.InverseTransformDirection(hit.normal).normalized, 0.171875f);
    Protobot.StateSystems.StateSystem.AddElement(before);
    Protobot.StateSystems.StateSystem.AddState(new Protobot.StateSystems.State(new System.Collections.Generic.List<Protobot.StateSystems.IElement> { new Protobot.Tools.DrillElement(ch) })); }
  return "drilled " + ok + " thickness " + thick.ToString("F3") + " holes " + Protobot.Tools.PartDrilling.Holes(ch).Count + " state " + ch.GetComponent<Protobot.SavedObject>().state;
}
if (cmd[0] == "info") {
  var r = "holes " + Protobot.Tools.PartDrilling.Holes(ch).Count + " tris " + (ch.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3);
  foreach (var d in ch.GetComponentsInChildren<Protobot.Tools.DrilledHole>(true)) r += " | drilled at " + d.transform.position.ToString("F3") + " active " + d.gameObject.activeSelf + " size " + d.transform.localScale.ToString("F3");
  return r;
}
if (cmd[0] == "reload") {
  var st = ch.GetComponent<Protobot.SavedObject>().state;
  var copy = Protobot.PartsManager.GeneratePart(ch.GetComponent<Protobot.SavedObject>().id, ch.transform.position + new Vector3(0, 0, 3f), ch.transform.rotation);
  copy.GetComponent<Protobot.SavedObject>().state = st;
  Protobot.Tools.PartDrilling.ApplySaved(copy);
  var r = "copy holes " + Protobot.Tools.PartDrilling.Holes(copy).Count + " tris " + (copy.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3);
  UnityEngine.Object.DestroyImmediate(copy);
  return r;
}
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undone"; }
if (cmd[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redone"; }
if (cmd[0] == "tool") { Protobot.Interface.ToolRail.Select("Drill"); return "tool " + Protobot.Interface.ToolRail.Current; }
if (cmd[0] == "mouse" || cmd[0] == "click" || cmd[0] == "up") {
  var screen = cmd[0] == "mouse" ? (Vector2)Camera.main.WorldToScreenPoint(Spot(float.Parse(cmd[1], inv), float.Parse(cmd[2], inv)) + Vector3.up * 0.03f) : UnityEngine.InputSystem.Mouse.current.position.ReadValue();
  var st = new UnityEngine.InputSystem.LowLevel.MouseState { position = screen };
  if (cmd[0] == "click") st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, st);
  return cmd[0] + " " + screen;
}
return "?";
