// (Play) Temp/flexring.txt: "list" (flex wheel type ids), "make ID" (one at 60,3,60), "ring" (take its ring off),
// "chamfer SIZE both|one", "info", "undo", "reload" (state replayed on a fresh copy), "clear".
var c = System.IO.File.ReadAllText("Temp/flexring.txt").Trim().Split(new[] { ' ' }, 2);
if (c[0] == "list") { var g = Protobot.PartsManager.GetPartType("VXWHEELS").GetComponent<Protobot.PartGenerator>(); var f = Protobot.PartsManager.GetPartType("FWHL").GetComponent<Protobot.PartGenerator>(); return string.Join(" | ", g.GetParam1Options().Where(o => o.Contains("Flex")).Take(20)) + " || FWHL: " + string.Join(" | ", f.GetParam1Options()) + " / " + string.Join(" | ", f.GetParam2Options()); }
GameObject wheel = null;
foreach (var s in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (s.name.StartsWith("flextest") && s.gameObject.activeInHierarchy) wheel = s.gameObject;
if (c[0] == "make") {
    foreach (var o in UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None)) if (o.name.StartsWith("flextest")) { o.name = "gone"; o.gameObject.SetActive(false); UnityEngine.Object.Destroy(o.gameObject); }
    wheel = Protobot.PartsManager.GeneratePart(c[1], new Vector3(60, 3, 60), Quaternion.identity);
    wheel.name = "flextest";
    Protobot.PivotCamera.Main.MoveFocusPosition(wheel.transform.position);
}
if (wheel == null) return "no wheel";
var saved = wheel.GetComponent<Protobot.SavedObject>();
var res = "";
if (c[0] == "ring") res = Protobot.Tools.FlexWheelCut.RemoveRing(wheel).ToString();
if (c[0] == "chamfer") { var a = c[1].Split(' '); res = Protobot.Tools.GearChamfer.Apply(wheel, a[1] == "both" ? Protobot.Tools.GearChamfer.Side.Both : Protobot.Tools.GearChamfer.Side.Near, float.Parse(a[0]), Camera.main.transform.position).ToString(); }
if (c[0] == "undo") UnityEngine.Object.FindAnyObjectByType<Protobot.StateSystems.StateSystem>().Undo();
if (c[0] == "reload") {
    var st = saved.state; var id = saved.id; var p = wheel.transform.position;
    wheel.name = "gone"; wheel.SetActive(false); UnityEngine.Object.Destroy(wheel);
    wheel = Protobot.PartsManager.GeneratePart(id, p + Vector3.right * 6, Quaternion.identity); wheel.name = "flextest";
    saved = wheel.GetComponent<Protobot.SavedObject>(); saved.state = st; Protobot.Tools.PartDrilling.ApplySaved(wheel);
}
if (c[0] == "clear") { wheel.name = "gone"; wheel.SetActive(false); UnityEngine.Object.Destroy(wheel); return "cleared"; }
var face = Protobot.Tools.GearChamfer.Faces(wheel)[0];
var mesh = wheel.GetComponent<MeshFilter>().sharedMesh;
var pn = wheel.GetComponent<Parts_List.PartName>();
return res + "\n" + saved.id + " state '" + saved.state + "' name " + (pn != null ? pn.name + " " + pn.weightInGrams + "g" : "") + " tris " + mesh.triangles.Length / 3 + " rim " + face.radius.ToString("F3") + " ringInner " + Protobot.Tools.FlexWheelCut.RingInner(wheel, face).ToString("F3");
