// (Play) #49, #51: inserts. Temp/ins49.txt, a command a line; N = the Nth live part that takes an insert (or "all"):
// "rig ID [ID..]" (_ for a space; parts 8" apart), "add ID X Y Z", "list", "saw N OFFSET DEG [TILT]" (the Saw's own cut, OFFSET from
// the hole's middle), "along N AT" (a cut across the axle), "set N KIND", "color N HEX|none", "undo", "redo", "ring N", "copy N",
// "mirror N", "sel N..", "pic FILE N DIST [YAW PITCH]", "obj FILE", "mats"
var o = new System.Text.StringBuilder(); var inv = System.Globalization.CultureInfo.InvariantCulture; System.Func<string, float> F = s => float.Parse(s, inv);
var BF = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
System.Func<System.Collections.Generic.List<GameObject>> All = () => { var l = new System.Collections.Generic.List<GameObject>(); foreach (var p in Protobot.PartsManager.FindLoadedObjects()) if (p != null && p.activeInHierarchy && !Protobot.Extensions.IsDeleted(p) && Protobot.Motion.Inserts.Takes(p)) l.Add(p); return l; };
System.Func<string, System.Collections.Generic.List<GameObject>> Pick = n => { var l = All(); if (n == "all") return l; var one = new System.Collections.Generic.List<GameObject>(); one.Add(l[int.Parse(n)]); return one; };
System.Func<GameObject, Protobot.HoleInsert> Ins = p => p.GetComponentInChildren<Protobot.HoleInsert>();
System.Func<GameObject, Vector3> Mid = p => { var i = Ins(p); return i != null ? i.transform.position : p.GetComponent<Renderer>().bounds.center; };
foreach (var raw in System.IO.File.ReadAllLines("Temp/ins49.txt")) {
  var c = raw.Trim().Split(' '); if (c[0] == "") continue; o.Append("> " + raw + "\n");
  if (c[0] == "rig") {
    Protobot.Online.OnlineLaunch.CloseLaunchWindow(); Protobot.PartsManager.DestroyLoadedObjects();
    for (var i = 1; i < c.Length; i++) { var g = Protobot.PartsManager.GeneratePart(c[i].Replace("_", " "), new Vector3((i - 1) * 8f, 6f, 0f), Quaternion.identity); o.Append(g == null ? "no part " + c[i] + "\n" : g.name + "\n"); }
  }
  if (c[0] == "add") { var g = Protobot.PartsManager.GeneratePart(c[1].Replace("_", " "), new Vector3(F(c[2]), F(c[3]), F(c[4])), Quaternion.identity); o.Append(g == null ? "no part\n" : g.name + "\n"); }
  if (c[0] == "saw" || c[0] == "along") {
    var p = Pick(c[1])[0]; var axis = Ins(p).transform.forward; var side = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
    var n = c[0] == "along" ? axis : Quaternion.AngleAxis(F(c[3]), axis) * side; if (c[0] == "saw" && c.Length > 4) n = Quaternion.AngleAxis(F(c[4]), Vector3.Cross(n, axis)) * n;
    var saw = UnityEngine.Object.FindAnyObjectByType<Protobot.Tools.PartSaw>(FindObjectsInactive.Include); var T = typeof(Protobot.Tools.PartSaw);
    T.GetField("part", BF).SetValue(saw, p); T.GetField("center", BF).SetValue(saw, Mid(p) + n * F(c[2])); T.GetField("normal", BF).SetValue(saw, n); T.GetMethod("ApplyCut", BF).Invoke(saw, null);
  }
  if (c[0] == "set") Protobot.Motion.Inserts.Set(Pick(c[1]), (Protobot.Motion.Inserts.Kind)int.Parse(c[2]));
  if (c[0] == "color") Protobot.Motion.Inserts.SetColor(Pick(c[1]), c[2] == "none" ? null : c[2]);
  if (c[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); DG.Tweening.DOTween.CompleteAll(); }
  if (c[0] == "redo") { Protobot.StateSystems.StateSystem.instance.Redo(); DG.Tweening.DOTween.CompleteAll(); }
  if (c[0] == "ring") o.Append(Protobot.Tools.FlexWheelCut.RemoveRing(Pick(c[1])[0]) + "\n");
  if (c[0] == "mirror") Protobot.Tools.MirrorTool.Mirror(Pick(c[1]), Vector3.up, Vector3.up * 11f, 0f);
  if (c[0] == "copy") { var K = typeof(Protobot.Tools.PartSaw).Assembly.GetType("Protobot.Tools.PartClipboard"); var p = Pick(c[1])[0]; var item = K.GetMethod("Remember", BF).Invoke(null, new object[] { p, p.transform });
    var g = Protobot.PartsManager.GeneratePart(p.GetComponent<Protobot.SavedObject>().id, p.transform.position + new Vector3(0f, 0f, 8f), p.transform.rotation); K.GetMethod("Apply", BF).Invoke(null, new object[] { g, item }); }
  if (c[0] == "obj") { var T = typeof(Protobot.Builds.ModelExport); var shapes = T.GetMethod("Gather", BF).Invoke(null, new object[] { null }); o.Append("triangles " + T.GetMethod("WriteObj", BF).Invoke(null, new object[] { c[1], shapes, 1f }) + "\n"); }
  if (c[0] == "mats") { var n = 0; foreach (var m in Resources.FindObjectsOfTypeAll<Material>()) if (m.name.StartsWith("Insert ")) n++; o.Append("insert color materials " + n + "\n"); }
  Physics.SyncTransforms();
  if (c[0] == "list") {
    var k = 0;
    foreach (var p in All()) {
      o.Append(k++ + " " + p.name + " " + Protobot.Motion.Inserts.KindOf(p) + " state '" + p.GetComponent<Protobot.SavedObject>().state + "'\n");
      foreach (var i in p.GetComponentsInChildren<Protobot.HoleInsert>(true)) {
        var h = i.GetComponent<Protobot.HoleCollider>(); var groups = 0; var shown = "";
        foreach (Transform g in i.transform) { if (!g.name.EndsWith("Inserts")) continue; groups++; if (!g.gameObject.activeInHierarchy) continue; shown += " " + g.name + ":";
          foreach (var r in g.GetComponentsInChildren<MeshRenderer>()) { float lo = 99f, hi = -99f; var b = r.GetComponent<MeshFilter>().sharedMesh.bounds; for (var q = 0; q < 8; q++) { var w = r.transform.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((q & 1) * 2 - 1, (q & 2) - 1, (q & 4) / 2f - 1f))); var s = Vector3.Dot(w - i.transform.position, i.transform.forward); lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s); }
            o.Append(""); shown += " [" + lo.ToString("F2") + ".." + hi.ToString("F2") + " #" + ColorUtility.ToHtmlStringRGB(r.sharedMaterial.color) + "]"; } }
        o.Append("    hole depth " + (h.holeData != null ? h.holeData.depth.ToString("F2") : "?") + " groups " + groups + " shown" + (shown == "" ? " nothing" : shown) + (h.detectors != null && h.detectors.Count > 0 && h.detectors[0] != null ? " through " + h.detectors[0].transform.parent.name : "") + "\n");
      }
    }
  }
  if (c[0] == "pic") {
    var p = Pick(c[2])[0]; var i = Ins(p); var axis = i != null ? i.transform.forward : p.transform.forward; var cam = Camera.main; var q0 = cam.transform.rotation; var p0 = cam.transform.position; var orth = cam.orthographic; cam.orthographic = false;
    var dir = Quaternion.Euler(c.Length > 5 ? F(c[5]) : 20f, c.Length > 4 ? F(c[4]) : 30f, 0f) * axis; cam.transform.position = Mid(p) - dir * F(c[3]); cam.transform.LookAt(Mid(p));
    var rt = new RenderTexture(1100, 800, 24); rt.antiAliasing = 4; var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = old; RenderTexture.active = rt;
    var tex = new Texture2D(1100, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1100, 800), 0, 0); tex.Apply(); RenderTexture.active = null; System.IO.File.WriteAllBytes(c[1], tex.EncodeToPNG());
    UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex); cam.transform.SetPositionAndRotation(p0, q0); cam.orthographic = orth;
  }
}
return o.ToString();
