// (Play) towers of stacked pins and cups: Temp/tow.txt "SEQ x" a line (P red-blue pin, C cup, c cup flipped), each piece where stacking by hand puts it (StackPlaceDisplacement.For); a leading g = on a short Goal
var o = ""; foreach (var line in System.IO.File.ReadAllLines("Temp/tow.txt")) { var q = line.Trim().Split(' '); if (q.Length < 2) continue; var x = float.Parse(q[1], System.Globalization.CultureInfo.InvariantCulture); GameObject last = null;
  foreach (var ch in q[0]) { var turn = ch == 'c' ? Quaternion.Euler(180, 0, 0) : Quaternion.identity; var id = ch == 'P' ? "OVPN-Red Blue" : ch == 'g' ? "OVGL-Short" : "OVCP";
    var made = Protobot.PartsManager.GeneratePart(id, new Vector3(x, last == null ? (ch == 'c' ? 6.46f : 0f) : -100f, 0), turn); Protobot.Transformations.Displacement d;
    if (last != null) { if (!Protobot.StackPlaceDisplacement.For(made.GetComponent<MeshFilter>().sharedMesh, turn, last, last.GetComponent<Renderer>().bounds.max, made, out d)) return "no place for " + ch; made.transform.SetPositionAndRotation(d.translation.Position, d.rotation.Orientation); }
    made.name = q[0] + " " + ch; Physics.SyncTransforms(); last = made; }
  o += q[0] + " top " + last.GetComponent<Renderer>().bounds.max.y.ToString("F2") + "\n"; }
return o;
