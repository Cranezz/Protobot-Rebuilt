// Play: drives TurnDrag's own Target/StartDrag/Turn/Stop (by reflection; no mouse). Temp/turndrag.txt:
// "rotor X Y Z DEG" (the rotor whose shaft is nearest the point), "hinge DEG" (the first hinge's leaf), "claw DEG".
// Prints each rotor's turn in the system (degrees about its axis) and slider moves.
var f = System.IO.File.ReadAllText("Temp/turndrag.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
var sb = new System.Text.StringBuilder();
var tdType = typeof(Protobot.Motion.TurnDrag);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
var td = (Protobot.Motion.TurnDrag)tdType.GetField("instance", bf).GetValue(null);
var tType = tdType.GetNestedType("Target", bf); var kType = tdType.GetNestedType("Kind", bf);
var t = System.Activator.CreateInstance(tType, true);
System.Action<string, object> Set = (n, v) => tType.GetField(n).SetValue(t, v);
float deg = float.Parse(f[f.Length - 1], inv);
var rotors = Protobot.Motion.GearTrain.Current();
var before = new System.Collections.Generic.Dictionary<GameObject, Quaternion>();
var posBefore = new System.Collections.Generic.Dictionary<GameObject, Vector3>();
foreach (var r in rotors) if (r.shaft != null) before[r.shaft] = r.shaft.transform.rotation;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) posBefore[s.gameObject] = s.transform.position;
if (f[0] == "rotor") {
  var p = new Vector3(float.Parse(f[1], inv), float.Parse(f[2], inv), float.Parse(f[3], inv));
  Protobot.Motion.Rotor best = null; var bd = 1e9f;
  foreach (var r in rotors) { if (r.shaft == null) continue; var d = (r.shaft.GetComponent<Renderer>().bounds.ClosestPoint(p) - p).magnitude; if (d < bd) { bd = d; best = r; } }
  if (best == null) return "no rotor";
  Set("kind", System.Enum.Parse(kType, "Rotor")); Set("part", best.shaft); Set("rotor", best); Set("axis", best.axis.normalized); Set("center", best.start);
  sb.AppendLine("rotor " + best.shaft.name + " parts " + best.parts.Count);
}
else if (f[0] == "hinge") {
  var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.HingePart>();
  Set("kind", System.Enum.Parse(kType, "Hinge")); Set("part", h.gameObject); Set("hinge", h); Set("axis", h.PinAxis); Set("center", h.PinPoint);
  sb.AppendLine("hinge angle " + h.Angle.ToString("0.0", inv) + " min " + h.Min.ToString("0.0", inv) + " max " + h.Max.ToString("0.0", inv));
}
else if (f[0] == "claw") {
  var c = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.ClawMotion>();
  Set("kind", System.Enum.Parse(kType, "Claw")); Set("part", c.gameObject); Set("claw", c); Set("side", 0); Set("axis", c.transform.up); Set("center", c.transform.TransformPoint(c.Sides[0].p1));
  sb.AppendLine("claw opening " + c.Opening.ToString("0.0", inv));
}
tdType.GetField("pressed", bf).SetValue(td, t);
tdType.GetField("grab", bf).SetValue(td, (Vector3)tType.GetField("center").GetValue(t) + Vector3.Cross((Vector3)tType.GetField("axis").GetValue(t), Vector3.up).normalized + Vector3.up * 0.01f);
tdType.GetMethod("StartDrag", bf).Invoke(td, new object[] { Camera.main });
if (!(bool)tdType.GetField("dragging", bf).GetValue(td)) return sb + "didn't start (refused)";
var got = 0f; var steps = 10;
for (var i = 0; i < steps; i++) got += (float)tdType.GetMethod("Turn", bf).Invoke(td, new object[] { t, deg / steps });
tdType.GetMethod("Stop", bf).Invoke(td, null);
sb.AppendLine("asked " + deg + " got " + got.ToString("0.0", inv));
if (f[0] == "hinge") { var h = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.HingePart>(); sb.AppendLine("hinge angle now " + h.Angle.ToString("0.0", inv)); }
if (f[0] == "claw") { var c = UnityEngine.Object.FindAnyObjectByType<Protobot.Motion.ClawMotion>(); sb.AppendLine("claw opening now " + c.Opening.ToString("0.0", inv)); }
foreach (var r in rotors) if (r.shaft != null && before.ContainsKey(r.shaft)) {
  var dq = r.shaft.transform.rotation * Quaternion.Inverse(before[r.shaft]); float a; Vector3 ax; dq.ToAngleAxis(out a, out ax);
  if (a > 180f) a -= 360f; if (Vector3.Dot(ax, r.axis) < 0) a = -a;
  if (Mathf.Abs(a) > 0.05f) sb.AppendLine("  " + r.shaft.GetComponent<Protobot.SavedObject>().id + " at " + r.shaft.transform.position.ToString("0.0") + " turned " + a.ToString("0.0", inv));
}
foreach (var kv in posBefore) if (kv.Key != null && (kv.Key.transform.position - kv.Value).magnitude > 0.01f) sb.AppendLine("  moved " + kv.Key.GetComponent<Protobot.SavedObject>().id + " " + (kv.Key.transform.position - kv.Value).ToString("0.00"));
return sb.ToString();
