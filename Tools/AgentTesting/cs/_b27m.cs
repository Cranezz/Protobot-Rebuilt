// frees the tied stage's chain line joints (x Free + y/z Limited 0.1 to the frame), for tests
var screw = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id != null && o.id.StartsWith("SCRW-3/4")).OrderBy(o => (o.transform.position - new Vector3(-9.38f, 6.27f, -30.91f)).magnitude).First();
var rb = Protobot.Motion.Sandbox.BodyOf(screw.gameObject);
var n = 0;
foreach (var j in rb.GetComponents<ConfigurableJoint>()) if (j.xMotion == ConfigurableJointMotion.Free && j.yMotion == ConfigurableJointMotion.Limited) { j.yMotion = j.zMotion = ConfigurableJointMotion.Free; n++; }
return "freed " + n;
