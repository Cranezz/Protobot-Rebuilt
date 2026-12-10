// (Play) SwingTool on C-channels. Temp/swing.txt: "rig R" (frame channel A, channel B on it turned 30° about A's hole 2,
// channel C across with a hole R inches from the pivot), "plan" (the plan for C's hole), "apply", "undo", "pivot"
// (FindPivot after a screw is put through the pivot), "screw".
var cmd = System.IO.File.ReadAllText("Temp/swing.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var origin = new Vector3(200f, 0f, 200f);
System.Func<GameObject, System.Collections.Generic.List<Protobot.HoleCollider>> Up = o => {
  var l = new System.Collections.Generic.List<Protobot.HoleCollider>();
  foreach (var h in Protobot.Tools.PartDrilling.Holes(o)) if (Mathf.Abs(Vector3.Dot(h.transform.forward, Vector3.up)) > 0.99f) l.Add(h);
  l.Sort((x, y) => (x.transform.position - o.transform.position).sqrMagnitude.CompareTo((y.transform.position - o.transform.position).sqrMagnitude));
  return l; };
GameObject A = GameObject.Find("SwingA"), B = GameObject.Find("SwingB"), C = GameObject.Find("SwingC");
if (cmd[0] == "rig") {
  foreach (var n in new[]{"SwingA","SwingB","SwingC"}) { var g = GameObject.Find(n); if (g != null) UnityEngine.Object.DestroyImmediate(g); }
  var R = float.Parse(cmd[1], inv);
  A = Protobot.EditorTools.MotionTestRig.Make("CCHL-1x2-10", origin, Quaternion.Euler(-90, 0, 0)); A.name = "SwingA";
  Physics.SyncTransforms();
  var ah = Up(A);
  // A's web holes in a row: the pivot = the one nearest A's origin, its row direction d.
  var web = new System.Collections.Generic.List<Protobot.HoleCollider>(); foreach (var h in ah) if (Mathf.Abs(h.transform.position.y - ah[0].transform.position.y) < 0.01f) web.Add(h);
  var p0 = web[0].transform.position; Vector3 d = Vector3.zero;
  foreach (var h in web) { var v = h.transform.position - p0; if (v.magnitude > 0.4f && v.magnitude < 0.6f && Mathf.Abs(v.normalized.x) > 0.9f) d = v.normalized; }
  if (d == Vector3.zero) foreach (var h in web) { var v = h.transform.position - p0; if (v.magnitude > 0.4f && v.magnitude < 0.6f) { d = v.normalized; break; } }
  var p = Vector3.Cross(Vector3.up, d);
  B = Protobot.EditorTools.MotionTestRig.Make("CCHL-1x2-10", origin, Quaternion.Euler(-90, 0, 0)); B.name = "SwingB";
  Physics.SyncTransforms();
  // B's matching hole over A's pivot, 0.2" up
  var bh = Up(B); var bp = bh[0].transform.position;
  B.transform.position += (p0 + Vector3.up * float.Parse(cmd.Length > 2 ? cmd[2] : "0.2", inv)) - bp;
  B.transform.RotateAround(p0, Vector3.up, 30f);
  // C turned 90° along p; one of its holes at p0 + d*a + p*b with a^2+b^2 = R^2 (b = 2 when possible), 0.2" below A? same level as A
  C = Protobot.EditorTools.MotionTestRig.Make("CCHL-1x2-10", origin, Quaternion.Euler(-90, 90, 0)); C.name = "SwingC";
  Physics.SyncTransforms();
  var bb2 = 2.0f; var a = Mathf.Sqrt(Mathf.Max(0f, R * R - bb2 * bb2));
  var target = p0 + d * a + p * bb2 - Vector3.up * 0.4f;
  var ch = Up(C)[0].transform.position;
  C.transform.position += target - ch;
  Physics.SyncTransforms();
  return "rig: pivot " + p0.ToString("F2") + " d " + d.ToString("F2") + " target " + target.ToString("F2") + " (" + a.ToString("F2", inv) + ", " + bb2 + ")";
}
System.Func<Protobot.HoleCollider> Pivot = () => { Protobot.HoleCollider best = null; var p0 = Up(A)[0].transform.position; foreach (var h in Up(B)) if (best == null || Vector3.Distance(h.transform.position, p0) < Vector3.Distance(best.transform.position, p0)) best = h; return best; };
System.Func<Protobot.HoleCollider> Target = () => Up(C)[0];
if (cmd[0] == "plan" || cmd[0] == "apply") {
  var plan = Protobot.Tools.SwingTool.PlanFor(B, Pivot(), Target());
  var r = "ok " + plan.ok + " " + plan.problem + " angle " + plan.angle.ToString("F2") + " miss " + plan.miss.ToString("F3") + " hole at " + (plan.hole != null ? Vector3.Distance(plan.hole.transform.position, Pivot().transform.position).ToString("F3") : "-");
  if (cmd[0] == "apply") {
    Protobot.Tools.SwingTool.Begin(B);
    Protobot.Tools.SwingTool.Instance.Apply(plan);
    Protobot.Tools.SwingTool.Instance.End();
    Physics.SyncTransforms();
    var t = Target().transform.position; var h = plan.hole.transform.position; var dd = h - t; dd.y = 0;
    r += " | after: sideways gap " + dd.magnitude.ToString("F4") + ", pivot still " + Vector3.Distance(new Vector3(Pivot().transform.position.x, 0, Pivot().transform.position.z), new Vector3(Up(A)[0].transform.position.x, 0, Up(A)[0].transform.position.z)).ToString("F4");
  }
  return r;
}
if (cmd[0] == "undo") { Protobot.StateSystems.StateSystem.instance.Undo(); return "B at " + B.transform.eulerAngles.ToString("F1"); }
if (cmd[0] == "where") return "B " + B.transform.position.ToString("F2") + " " + B.transform.eulerAngles.ToString("F1");
if (cmd[0] == "screwloud") {
  var ok = Protobot.Tools.QuickPlace.FastenAt(Pivot().transform.position + Vector3.up * 0.3f, Vector3.down, false, Pivot(), null);
  var hits = Physics.RaycastAll(Pivot().transform.position + Vector3.up * 0.3f, Vector3.down, 2f, ~0, QueryTriggerInteraction.Collide);
  var r = "fasten " + ok + " pivot " + Pivot().transform.position.ToString("F3") + " active " + Pivot().gameObject.activeInHierarchy + " col " + Pivot().GetComponent<Collider>().enabled + " hits:";
  foreach (var h in hits) r += " " + h.collider.name + "@" + h.distance.ToString("F2") + "/" + LayerMask.LayerToName(h.collider.gameObject.layer);
  return r;
}
if (cmd[0] == "screw") {
  var made = new System.Collections.Generic.List<GameObject>();
  var ok = Protobot.Tools.QuickPlace.FastenAt(Pivot().transform.position + Vector3.up * 0.3f, Vector3.down, cmd.Length > 1, Pivot(), made);
  return "fasten " + ok + " made " + made.Count;
}
if (cmd[0] == "pivot") { var pv = Protobot.Tools.SwingTool.FindPivot(B, new System.Collections.Generic.List<GameObject>{B}); return pv == null ? "no pivot" : "pivot " + (pv == Pivot()); }
if (cmd[0] == "holes") { var pv = Pivot(); var r = "pivot local " + B.transform.InverseTransformPoint(pv.transform.position).ToString("F3") + " fwd " + pv.transform.forward.ToString("F2") + "\n";
  foreach (var h in Protobot.Tools.PartDrilling.Holes(B)) { var v = h.transform.position - pv.transform.position; var ax = Vector3.Dot(v, pv.transform.forward); var rad = (v - pv.transform.forward * ax).magnitude; r += B.transform.InverseTransformPoint(h.transform.position).ToString("F3") + " par " + Vector3.Dot(h.transform.forward, pv.transform.forward).ToString("F2") + " rad " + rad.ToString("F3") + " ax " + ax.ToString("F3") + "\n"; }
  return r; }
if (cmd[0] == "cam") { var c = (A.transform.position + C.transform.position) / 2f; var cam = Camera.main.transform; cam.position = c + new Vector3(0, 9f, -4f); cam.LookAt(c); return "cam"; }
if (cmd[0] == "begin") { Protobot.Tools.SwingTool.Begin(B); return "begin, pivot " + (Protobot.Tools.SwingTool.Instance != null); }
if (cmd[0] == "mouse" || cmd[0] == "click" || cmd[0] == "up") {
  var screen = (Vector2)Camera.main.WorldToScreenPoint(Target().transform.position);
  var st = new UnityEngine.InputSystem.LowLevel.MouseState { position = screen };
  if (cmd[0] == "click") st = st.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, st);
  return cmd[0] + " " + screen; }
if (cmd[0] == "gap") { var h = Protobot.Tools.SwingTool.PlanFor(B, Pivot(), Target()); return "miss now " + h.miss.ToString("F3") + " angle " + h.angle.ToString("F2") + " tool " + (Protobot.Tools.SwingTool.Instance != null); }
return "?";
