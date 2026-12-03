// Play: times PartBend.Show (preview and final) with 1..5 bends on a 12" HS shaft at (60,10,0).
var sb = new System.Text.StringBuilder();
var part = Protobot.PartsManager.GeneratePart("SHFT-High Strength-12", new Vector3(60f, 10f, 0f), Quaternion.identity);
if (part == null) return "no part";
var bends = new System.Collections.Generic.List<Protobot.Tools.PartBend.Bend>();
var sw = new System.Diagnostics.Stopwatch();
for (var n = 1; n <= 5; n++) {
  bends.Add(new Protobot.Tools.PartBend.Bend { start = 1.5f * n, angle = 20f, toward = 0f, radius = 0.6f });
  // a drag: 30 previews with the last bend changing
  sw.Reset(); sw.Start();
  for (var i = 0; i < 30; i++) { var b = bends[n - 1]; b.angle = 10f + i; bends[n - 1] = b; Protobot.Tools.PartBend.Show(part, bends, true); }
  sw.Stop(); var pv = sw.Elapsed.TotalMilliseconds / 30;
  sw.Reset(); sw.Start(); Protobot.Tools.PartBend.Show(part, bends, false); sw.Stop();
  sb.AppendLine(n + " bends: preview " + pv.ToString("0.0") + " ms, final " + sw.Elapsed.TotalMilliseconds.ToString("0.0") + " ms, verts " + part.GetComponent<MeshFilter>().sharedMesh.vertexCount);
}
UnityEngine.Object.Destroy(part);
return sb.ToString();
