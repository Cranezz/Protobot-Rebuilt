var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.HingePart>();
var T = typeof(Protobot.Motion.HingePart);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var id = h.GetComponent<Protobot.SavedObject>().id;
var tpl = T.GetMethod("Templates", bf).Invoke(null, new object[] { id });
var tt = tpl.GetType();
var bottom = (Protobot.PartData)tt.GetField("Item1").GetValue(tpl);
var top = (Protobot.PartData)tt.GetField("Item2").GetValue(tpl);
var pin = (Protobot.PartData)tt.GetField("Item3").GetValue(tpl);
var bm = h.GetComponent<MeshFilter>().sharedMesh; var tm = top.GetComponent<MeshFilter>().sharedMesh; var pm = pin.GetComponent<MeshFilter>().sharedMesh;
var g = T.GetMethod("Measure", bf).Invoke(null, new object[] { h.transform, bm, top.transform, tm, pm });
var gt = g.GetType();
var pp = (Vector3)gt.GetField("pinPoint").GetValue(g); var lo = (Vector3)gt.GetField("leafOffset").GetValue(g);
var stops = T.GetMethod("Stops", bf).Invoke(null, new object[] { bm, tm, g });
var hull = T.GetMethod("Hull", bf); var ov = T.GetMethod("Overlap", bf);
var pin2 = new Vector2(pp.x, pp.z);
var a = (System.Collections.Generic.List<Vector2>)hull.Invoke(null, new object[] { bm.vertices.Select(v => new Vector2(v.x, v.z) - pin2).Where(q => q.magnitude > 0.132f) });
var flip = Quaternion.AngleAxis(180f, Vector3.forward);
var b = (System.Collections.Generic.List<Vector2>)hull.Invoke(null, new object[] { tm.vertices.Select(v => { var q = flip * (lo + v); return new Vector2(q.x, q.z); }).Where(q => q.magnitude > 0.132f) });
var dbg = "a " + a.Count + " [" + string.Join(" ", a.Select(q => q.ToString("F2"))) + "] b " + b.Count + " [" + string.Join(" ", b.Select(q => q.ToString("F2"))) + "]";
foreach (var deg in new float[] { 0f, 5f, 20f, 90f, 340f, 360f }) {
  var t = (deg - 180f) * Mathf.Deg2Rad; float c = Mathf.Cos(t), sn = Mathf.Sin(t);
  var turned = b.Select(q => new Vector2(q.x * c + q.y * sn, -q.x * sn + q.y * c)).ToList();
  dbg += " | " + deg + ": " + ((float)ov.Invoke(null, new object[] { a, turned })).ToString("F3");
}
return dbg + " pin " + pp.ToString("F3") + " leafOffset " + lo.ToString("F3") + " fold " + gt.GetField("fold").GetValue(g) + " stops " + stops
  + " bottom bounds " + bm.bounds.ToString("F3") + " top bounds " + tm.bounds.ToString("F3") + " readable " + bm.isReadable + "/" + tm.isReadable;
