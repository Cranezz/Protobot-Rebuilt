// (Play) clears the scene's parts, then lays out every new fastener (and a VEX button head screw and nylock to compare) in a
// row along x at y = 0, z = 0, heads up, and aims the camera at them.
Protobot.PartsManager.DestroyLoadedObjects();
var ids = new[] { "SCRW-1.00in", "FSTN-FH100", "FSTN-FH50", "FSTN-NY100", "FSTN-NY50", "NUT-Lock", "FSTN-TNL", "FSTN-NYN", "FSTN-ALN" };
var x = 0f;
foreach (var id in ids) {
    // heads up: the part's +z to world +y
    Protobot.PartsManager.GeneratePart(id, new UnityEngine.Vector3(x, 1.2f, 0), UnityEngine.Quaternion.Euler(-90, 0, 0));
    x += 0.6f;
}
Protobot.PivotCamera.Main.SetTransform(new UnityEngine.Vector3(2.4f, 0.9f, 0), new UnityEngine.Vector3(20f, 180f, 0f), -4.2f);
UnityEditor.EditorApplication.isPaused = false;
return "laid out " + ids.Length;
