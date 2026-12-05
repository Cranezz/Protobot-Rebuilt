// (Play) bounds, components and hole colliders of a few fasteners: Temp/fastdims.txt = ids, one per line.
var s = "";
foreach (var id in System.IO.File.ReadAllLines("Temp/fastdims.txt")) {
    if (id.Trim() == "") continue;
    var go = Protobot.PartsManager.GeneratePart(id.Trim(), new UnityEngine.Vector3(0, -500, 0), UnityEngine.Quaternion.identity);
    if (go == null) { s += id + ": none\n"; continue; }
    var mf = go.GetComponent<UnityEngine.MeshFilter>();
    s += id + " tag " + go.tag + " layer " + go.layer + " bounds c" + mf.sharedMesh.bounds.center.ToString("F3") + " s" + mf.sharedMesh.bounds.size.ToString("F3") + " scale " + go.transform.localScale.ToString("F3") + " mats " + go.GetComponent<UnityEngine.MeshRenderer>().sharedMaterials.Length + "\n  comps:";
    foreach (var c in go.GetComponents<UnityEngine.Component>()) s += " " + c.GetType().Name;
    var pn = go.GetComponent<Parts_List.PartName>(); if (pn != null) s += "\n  name " + pn.name + " g " + pn.weightInGrams;
    foreach (UnityEngine.Transform ch in go.transform) {
        var hc = ch.GetComponent<Protobot.HoleCollider>();
        s += "\n  child " + ch.name + " pos " + ch.localPosition.ToString("F3") + " rot " + ch.localEulerAngles.ToString("F0") + " scale " + ch.localScale.ToString("F3") + (hc != null ? " hole " + hc.holeType : "") + " layer " + ch.gameObject.layer;
    }
    s += "\n";
    UnityEngine.Object.Destroy(go);
}
return s;
