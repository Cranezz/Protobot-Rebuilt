var hinge = UnityEngine.Object.FindObjectsByType<Protobot.Motion.HingePart>(FindObjectsSortMode.None).First();
var s = "pin " + hinge.transform.InverseTransformPoint(hinge.PinPoint).ToString("F3") + " angle " + hinge.Angle + System.Environment.NewLine;
foreach (var h in hinge.GetComponentsInChildren<Protobot.HoleCollider>(true))
  s += h.transform.parent.name + " at " + hinge.transform.InverseTransformPoint(h.transform.position).ToString("F3") + System.Environment.NewLine;
var b = hinge.GetComponent<MeshFilter>().sharedMesh.bounds; s += "bottom mesh " + b.min.ToString("F3") + " " + b.max.ToString("F3") + System.Environment.NewLine;
var lf = hinge.Leaf.GetComponent<MeshFilter>().sharedMesh.bounds; s += "leaf mesh " + lf.min.ToString("F3") + " " + lf.max.ToString("F3") + System.Environment.NewLine;
var pin = hinge.transform.Find("Hinge Pin"); var pb = pin.GetComponent<MeshRenderer>().bounds; s += "pin world box in hinge " + hinge.transform.InverseTransformPoint(pb.min).ToString("F3") + " " + hinge.transform.InverseTransformPoint(pb.max).ToString("F3");
return s;
