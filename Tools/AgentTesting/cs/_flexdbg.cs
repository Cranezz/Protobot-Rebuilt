GameObject wheel = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.name.StartsWith("flextest")) wheel = s.gameObject;
var mesh = wheel.GetComponent<MeshFilter>().sharedMesh;
var r = "bounds " + mesh.bounds.center.ToString("F3") + " size " + mesh.bounds.size.ToString("F3") + " scale " + wheel.transform.lossyScale + "\n";
foreach (var h in Protobot.Tools.PartDrilling.Holes(wheel)) r += "hole " + h.transform.localPosition.ToString("F3") + " fwd " + (h.transform.localRotation * Vector3.forward).ToString("F2") + " parent " + h.transform.parent.name + "\n";
var f = Protobot.Tools.GearChamfer.Faces(wheel);
r += "face " + f[0].center.ToString("F3") + " in " + f[0].inward + " r " + f[0].radius;
return r;
