// (Play) Layer-16 bodies: root, hide flags, scene, position, up; Temp/strays.txt "kill" destroys the ones not under the live Sandbox.
var kill = System.IO.File.Exists("Temp/strays.txt") && System.IO.File.ReadAllText("Temp/strays.txt").Trim() == "kill";
var sb = new System.Text.StringBuilder();
var live = Protobot.Motion.Sandbox.Instance;
var killed = 0;
foreach (var rb in Resources.FindObjectsOfTypeAll<Rigidbody>()) {
  if (rb.gameObject.layer != 16) continue;
  var root = rb.transform.root;
  var mine = live != null && root == live.transform.root;
  sb.AppendLine(rb.GetInstanceID() + " root " + root.name + "#" + root.GetInstanceID() + " flags " + root.gameObject.hideFlags + " scene " + rb.gameObject.scene.name + " live " + mine + " at " + rb.position.ToString("F2") + " m " + rb.mass.ToString("F3") + " up " + rb.transform.up.ToString("F2"));
  if (kill && !mine && root.gameObject != null) { UnityEngine.Object.DestroyImmediate(root.gameObject); killed++; }
}
return sb.ToString() + " killed " + killed + " live " + (live != null ? live.name + "#" + live.GetInstanceID() : "none");
