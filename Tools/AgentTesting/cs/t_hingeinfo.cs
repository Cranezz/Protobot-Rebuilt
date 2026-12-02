var hinge = UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None).FirstOrDefault();
if (hinge == null) return "no hinge";
var sb = new System.Text.StringBuilder();
var t = hinge.transform;
sb.Append("pin " + t.InverseTransformPoint(hinge.PinPoint).ToString("F3") + " pivot rot " + t.Find("Hinge Pivot").localEulerAngles + " leaf local " + hinge.Leaf.localPosition.ToString("F3") + "\n");
sb.Append("bottom bounds " + t.GetComponent<MeshFilter>().sharedMesh.bounds + "\n");
foreach (var h in t.GetComponentsInChildren<Protobot.HoleCollider>(true)) {
    var inLeaf = h.transform.IsChildOf(hinge.Leaf);
    sb.Append((inLeaf ? "LEAF " : "BOT ") + h.name + " at " + t.InverseTransformPoint(h.transform.position).ToString("F3") + " dir " + t.InverseTransformDirection(h.transform.forward).ToString("F2") + "\n");
}
var top = hinge.Leaf.GetComponent<MeshFilter>().sharedMesh.bounds;
sb.Append("top mesh bounds " + top);
return sb.ToString();
