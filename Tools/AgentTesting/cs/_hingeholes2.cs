var hinge = UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None).First();
var s = "";
foreach (var h in hinge.GetComponentsInChildren<Protobot.HoleCollider>(true)) {
  var d = h.holeData;
  s += h.transform.parent.name + " scale " + h.transform.lossyScale.ToString("F3") + " type " + h.holeType + " size " + d.size.ToString("F3") + " depth " + d.depth.ToString("F3")  + " rot " + h.transform.localEulerAngles.ToString("F0") + System.Environment.NewLine;
}
foreach (var scr in UnityEngine.Object.FindObjectsByType<Protobot.Screw>(FindObjectsSortMode.None)) {
  if (scr.holeDetector == null) continue;
  foreach (var hc in scr.holeDetector.GetOrderedHoles()) if (hc != null && hc.transform.IsChildOf(hinge.transform)) {
    var off = Vector3.ProjectOnPlane(scr.transform.position - hc.transform.position, hc.transform.forward);
    s += "screw " + scr.name + " in " + hc.transform.parent.name + " off " + off.magnitude.ToString("F3") + System.Environment.NewLine;
  }
}
return s;
