// mesh bounds (inches) of FBX models: Temp/fbxdims.txt = asset paths, one per line
var s = "";
foreach (var p in System.IO.File.ReadAllLines("Temp/fbxdims.txt")) {
    if (p.Trim() == "") continue;
    foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(p.Trim()))
        if (o is UnityEngine.Mesh m) s += System.IO.Path.GetFileNameWithoutExtension(p) + " / " + m.name + ": size " + (m.bounds.size * 39.3701f).ToString("F3") + " in, " + m.subMeshCount + " submeshes, " + m.vertexCount + " verts\n";
}
return s;
