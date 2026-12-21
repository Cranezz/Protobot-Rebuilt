// (Play) each kind of structure in the build: how many boxes its collision shape gets (none = one solid hull).
var T = typeof(Protobot.Motion.Sandbox); var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
var f = T.GetMethod("ProfileBoxes", F); var sb = new System.Text.StringBuilder(); var seen = new System.Collections.Generic.HashSet<string>();
foreach (var p in Protobot.PartsManager.FindLoadedObjects()) {
    var id = p.GetComponent<Protobot.SavedObject>().id; if (!(id.StartsWith("CCHL") || id.StartsWith("ANGL") || id.StartsWith("UCHL") || id.StartsWith("RAIL") || id.StartsWith("CHNL") || id.StartsWith("PLTE"))) continue;
    var m = p.GetComponent<MeshFilter>().sharedMesh; if (!seen.Add(id + m.vertexCount)) continue;
    var r = (System.Collections.Generic.List<Bounds>)f.Invoke(null, new object[] { m });
    sb.Append(id + " size " + m.bounds.size.ToString("F2") + " verts " + m.vertexCount + " boxes " + (r == null ? "NONE" : string.Join(" ", r.Select(b => b.size.ToString("F2") + "@" + b.center.ToString("F2")))) + "\n");
}
return sb.ToString();
