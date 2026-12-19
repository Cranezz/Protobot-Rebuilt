// Build 192 inserts. Temp/ins192.txt: "list" (each HoleInsert's part, kind, what's shown, what goes through) |
// "set ID_PREFIX KIND" (0-3, Inserts.Set on the first such part) | "undo" | "redo" | "cam ID_PREFIX" (renders the part close: Temp/ins_<n>.png)
var cmd = System.IO.File.ReadAllText("Temp/ins192.txt").Trim().Split(' ');
var sb = new System.Text.StringBuilder();
System.Func<string, GameObject> Find = pre => { foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.gameObject.activeInHierarchy && s.id != null && s.id.StartsWith(pre.Replace("@", " ")) && Protobot.Motion.Inserts.Takes(s.gameObject)) return s.gameObject; return null; };
if (cmd[0] == "list") {
  var counts = new System.Collections.Generic.Dictionary<string,int>();
  foreach (var hi in UnityEngine.Object.FindObjectsByType<Protobot.HoleInsert>(FindObjectsSortMode.None)) {
    var hc = hi.GetComponent<Protobot.HoleCollider>();
    var part = hc.holeData != null ? hc.holeData.part : null;
    var shown = new System.Collections.Generic.List<string>();
    foreach (Transform c in hi.transform) if (c.gameObject.activeSelf && c.GetComponent<Protobot.HoleCollider>() == null) shown.Add(c.name);
    var through = hc.detectors != null && hc.detectors.Count > 0 && hc.detectors[0] != null ? hc.detectors[0].transform.parent.name : "-";
    var key = (part != null ? Protobot.Motion.Inserts.KindOf(part).ToString() : "?") + " | " + string.Join(",", shown) + " | " + through.Split('(')[0].Trim() + " | holecols " + hi.GetComponentsInChildren<Protobot.HoleCollider>(true).Length;
    int n; counts[key] = counts.TryGetValue(key, out n) ? n + 1 : 1;
  }
  foreach (var kv in counts) sb.AppendLine(kv.Value + " x " + kv.Key);
  return sb.ToString();
}
if (cmd[0] == "set") { var p = Find(cmd[1]); if (p == null) return "none"; Protobot.Motion.Inserts.Set(p, (Protobot.Motion.Inserts.Kind)int.Parse(cmd[2])); return p.name + " -> " + Protobot.Motion.Inserts.KindOf(p) + " state " + p.GetComponent<Protobot.SavedObject>().state; }
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "undone"; }
if (cmd[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); return "redone"; }
if (cmd[0] == "cam") {
  var p = Find(cmd[1]); if (p == null) return "none";
  var hi = p.GetComponentInChildren<Protobot.HoleInsert>();
  var aim = hi.transform.position; var axis = hi.GetComponent<Protobot.HoleCollider>().holeData.forward;
  var hc0 = hi.GetComponent<Protobot.HoleCollider>();
  var keep = new System.Collections.Generic.HashSet<GameObject> { p };
  if (hc0.detectors != null && hc0.detectors.Count > 0 && hc0.detectors[0] != null) keep.Add(hc0.detectors[0].transform.parent.gameObject);
  var hidden = new System.Collections.Generic.List<Renderer>();
  foreach (var o in Protobot.PartsManager.FindLoadedObjects()) { if (o == null || keep.Contains(o)) continue; foreach (var r in o.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; hidden.Add(r); } }
  int W = 900, H = 700; var cam = UnityEngine.Camera.main;
  var oldPos = cam.transform.position; var oldRot = cam.transform.rotation; var oldOrtho = cam.orthographic; var oldFov = cam.fieldOfView;
  var dir = -(axis + Vector3.Cross(axis, Vector3.up).normalized * 0.35f).normalized;
  cam.orthographic = false; cam.fieldOfView = 30f;
  cam.transform.position = aim - dir * float.Parse(cmd[3]); cam.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
  var rt = new RenderTexture(W, H, 24); rt.antiAliasing = 4; cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
  RenderTexture.active = rt; var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(); RenderTexture.active = null;
  System.IO.File.WriteAllBytes("Temp/ins_" + cmd[2] + ".png", tex.EncodeToPNG()); rt.Release();
  cam.transform.position = oldPos; cam.transform.rotation = oldRot; cam.orthographic = oldOrtho; cam.fieldOfView = oldFov;
  foreach (var r in hidden) r.forceRenderingOff = false;
  return "rendered " + p.name;
}
return "?";
