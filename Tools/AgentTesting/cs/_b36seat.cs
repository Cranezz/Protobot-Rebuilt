// (Play) #36: each flat bearing placed with the real Placement over a C-channel hole from both sides: how far its plate
// (the middle hole's span) stands off the channel's face, and how far the bumps sink into it. Plate gap must be ~0.
var sb = new System.Text.StringBuilder();
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None)) UnityEngine.Object.Destroy(s.gameObject);
var pt = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
System.Action<int> F = n => pt.GetMethod("Frames").Invoke(null, new object[] { n });
F(2);
var ch = Protobot.PartsManager.GeneratePart("CCHL-1x2-5", new Vector3(0f, 0.5f, 0f), Quaternion.identity);
F(2);
var placement = Protobot.Placement.Instance;
var cdF = typeof(Protobot.Placement).GetField("currentDisplacement", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
var hole = ch.GetComponentsInChildren<Protobot.HoleCollider>()[0];
var hf = hole.transform.forward;
int bad = 0;
foreach (var id in new[] { "BRNG-Normal", "BRNG-High Strength", "BRNG-Low Profile", "VXSHAFTPARTS-Bearing Flat", "VXSHAFTPARTS-Low Profile Bearing Flat", "VXHIGHSTRENGTHSH-HS Bearing Flat" }) {
  var partType = Protobot.PartsManager.GetPartType(id.Substring(0, id.IndexOf('-')));
  var gen = partType.GetComponent<Protobot.PartGenerator>();
  Protobot.PartsManager.SetParams(gen, id);
  // a template to read the plate span from
  var tmp = Protobot.PartsManager.GeneratePart(id, new Vector3(0, 40, 0), Quaternion.identity);
  var mf = tmp.GetComponent<MeshFilter>() ?? tmp.GetComponentInChildren<MeshFilter>();
  Protobot.HoleCollider mid = null; var best = 1e9f;
  foreach (var h in tmp.GetComponentsInChildren<Protobot.HoleCollider>()) { var d = (h.transform.localPosition - mf.sharedMesh.bounds.center).sqrMagnitude; if (d < best) { best = d; mid = h; } }
  var midAxis = mid.transform.localRotation * Vector3.forward; var midC = mid.transform.localPosition; var half = mid.transform.localScale.z / 2f;
  float lo = 1e9f, hi = -1e9f; foreach (var v in mf.sharedMesh.vertices) { var a = Vector3.Dot(v - midC, midAxis); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); }
  UnityEngine.Object.Destroy(tmp);
  foreach (var sign in new[] { 1f, -1f }) {
    var dir = hf * sign;
    var face = hole.transform.position + dir * hole.transform.lossyScale.z / 2f;
    Protobot.PivotCamera.Main.SetTransform(face, Quaternion.LookRotation(-dir).eulerAngles, -6f);
    F(4);
    placement.StartPlacing(new Protobot.PartPlacementData(gen, partType, placement.transform));
    pt.GetMethod("PointAt", new[] { typeof(Vector3) }).Invoke(null, new object[] { face });
    F(3);
    var cd = (Protobot.Transformations.Displacement)cdF.GetValue(placement);
    if (cd == null) { sb.AppendLine(id + " " + sign + ": no displacement"); bad++; }
    else {
      var p = cd.translation.Position; var r = cd.rotation.Orientation;
      var axisW = r * midAxis; var cW = p + r * midC;
      float s0 = Vector3.Dot(cW + axisW * -half - face, dir), s1 = Vector3.Dot(cW + axisW * half - face, dir);
      float plateNear = Mathf.Min(s0, s1);
      float meshNear = Mathf.Min(Vector3.Dot(cW + axisW * lo - face, dir), Vector3.Dot(cW + axisW * hi - face, dir));
      var ok = Mathf.Abs(plateNear) < 0.005f; if (!ok) bad++;
      sb.AppendLine(id + " side " + sign + ": plate stands off " + plateNear.ToString("F4") + ", bumps/mesh lowest " + meshNear.ToString("F4") + (ok ? "  OK" : "  GAP"));
    }
    placement.SendMessage("StopPlacing", SendMessageOptions.DontRequireReceiver);
    F(1);
  }
}
sb.AppendLine("bad " + bad);
return sb.ToString();
