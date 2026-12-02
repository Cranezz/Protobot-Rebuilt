var o = "";
foreach (var t in Protobot.PartsManager.partTypes.Where(p => p.id.StartsWith("OVGL") || p.id.StartsWith("OVPN")))
{
    var gen = t.GetComponent<Protobot.PartGenerator>();
    foreach (var p1 in gen.GetParam1Options().Take(4)) {
        gen.param1.value = p1;
        var m = gen.GetMesh();
        o += t.id + "-" + p1 + ": " + (m ? m.bounds.ToString("F2") + " readable " + m.isReadable + " verts " + m.vertexCount : "no mesh") + "\n";
    }
}
return o;
