// (Play) the flush demo's scene (plate + channel, Move tool, camera), then what PickFace sees at the demo's channel point.
var cmd = System.IO.File.Exists("Temp/b186c.txt") ? System.IO.File.ReadAllText("Temp/b186c.txt").Trim() : "probe";
GameObject ch = null;
foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name == "C186") ch = o;
if (cmd == "rig") {
    Protobot.Online.OnlineLaunch.CloseLaunchWindow();
    foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o != null && o.name.StartsWith("B186")) o.SetActive(false);
    var plate = Protobot.PartsManager.GeneratePart("PLTE-5-10", new Vector3(5, 0.05f, 0), Quaternion.Euler(0, 0, 90)); plate.name = "P186";
    ch = Protobot.PartsManager.GeneratePart("CCHL-1x2-10", new Vector3(-4, 5, 0), Quaternion.Euler(25, 30, 15)); ch.name = "C186";
    Protobot.PivotCamera.Main.SetTransform(new Vector3(0, 1, 0), new Vector3(45, 0, 0), -17f);
    Protobot.Interface.ToolRail.Select("Move");
    Physics.SyncTransforms();
    return "rig";
}
var sp = Camera.main.WorldToScreenPoint(ch.transform.TransformPoint(new Vector3(-0.185f, 0.126f, -0.008f)));
var ray = Camera.main.ScreenPointToRay(sp);
var sb = new System.Text.StringBuilder("tool " + Protobot.Interface.ToolRail.Current + " blocked " + Protobot.Motion.ToolBlock.Blocked + " sp " + sp + "\n");
foreach (var h in Physics.RaycastAll(ray, 1e5f, LayerMask.GetMask("Default", "HoleCollisions")).OrderBy(h => h.distance))
    sb.AppendLine(h.distance.ToString("F2") + " " + h.collider.name + " " + h.collider.GetType().Name + " layer " + h.collider.gameObject.layer + " part " + (Protobot.Interface.FeaturePicker.PartOf(h.collider.gameObject)?.name) + " tri " + h.triangleIndex + " patch " + (Protobot.Interface.FacePatch.At(h)?.Triangles));
return sb.ToString();
