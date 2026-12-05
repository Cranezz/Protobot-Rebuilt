var hinge = UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None).First();
var s = "";
foreach (var root in new[] { hinge.transform, hinge.Leaf }) {
  var mf = root.GetComponent<MeshFilter>();
  var probe = new GameObject("probe"); probe.layer = 2;
  probe.transform.SetPositionAndRotation(root.position, root.rotation); probe.transform.localScale = root.lossyScale;
  var mc = probe.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
  foreach (var h in root.GetComponentsInChildren<Protobot.HoleCollider>(true)) {
    if (root == hinge.transform && h.transform.IsChildOf(hinge.Leaf)) continue;
    var fwd = h.transform.forward; var c = h.transform.position;
    var r = Vector3.Cross(fwd, Mathf.Abs(Vector3.Dot(fwd, Vector3.up)) < 0.9f ? Vector3.up : Vector3.right).normalized; var u = Vector3.Cross(fwd, r);
    var off = Vector3.zero; string ds="";
    RaycastHit hh; var f0 = fwd; System.Func<Vector3,bool> Blocked = p => mc.Raycast(new Ray(p - f0*1f, f0), out hh, 2f) || mc.Raycast(new Ray(p + f0*1f, -f0), out hh, 2f);
    var centerBlocked = Blocked(c);
    for (int k=0;k<8;k++) { var a=k*Mathf.PI/4f; var d=r*Mathf.Cos(a)+u*Mathf.Sin(a); float t=0; while (t<0.4f && !Blocked(c+d*t)) t+=0.004f; off += d*t; ds += t.ToString("F2")+" "; }
    off /= 4f;
    s += root.name + " fwd " + root.InverseTransformDirection(fwd).ToString("F2") + " local " + root.InverseTransformPoint(c).ToString("F3") + " blocked " + centerBlocked + " radii " + ds + " off " + root.InverseTransformVector(off).ToString("F3") + System.Environment.NewLine;
  }
  UnityEngine.Object.DestroyImmediate(probe);
}
return s;
