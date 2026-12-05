var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.HingePart>();
var nl = System.Environment.NewLine;
var sb = new System.Text.StringBuilder();
var axis = h.PinAxis.normalized; var p0 = h.PinPoint;
var u = Vector3.Cross(axis, Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right).normalized; var w = Vector3.Cross(axis, u);
System.Func<Transform, Mesh, string> ext = (t, m) => {
  float a0 = 1e9f, a1 = -1e9f, b0 = 1e9f, b1 = -1e9f, r0 = 1e9f;
  foreach (var v in m.vertices) { var q = t.TransformPoint(v) - p0; var x = Vector3.Dot(q, u); var y = Vector3.Dot(q, w); a0 = Mathf.Min(a0, x); a1 = Mathf.Max(a1, x); b0 = Mathf.Min(b0, y); b1 = Mathf.Max(b1, y); }
  return "u " + a0.ToString("F3") + ".." + a1.ToString("F3") + " w " + b0.ToString("F3") + ".." + b1.ToString("F3");
};
var start = h.Angle;
var setI = typeof(Protobot.Motion.HingePart).GetMethod("SetInstant", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
sb.Append("fold " + h.Fold + " angle " + start + nl);
sb.Append("bottom " + ext(h.transform, h.GetComponent<MeshFilter>().sharedMesh) + nl);
foreach (var deg in new float[] { 0f, 10f, 90f, 180f, 270f, 350f, 360f }) {
  setI.Invoke(h, new object[] { deg });
  sb.Append("top@" + deg + " (" + h.Angle + ") " + ext(h.Leaf, h.Leaf.GetComponent<MeshFilter>().sharedMesh) + nl);
}
setI.Invoke(h, new object[] { start });
return sb.ToString();
