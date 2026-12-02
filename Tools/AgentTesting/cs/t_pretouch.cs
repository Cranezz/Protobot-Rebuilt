var g = Protobot.Game.SkillsGame.Current;
var pose = g.PreloadPoseNow;
var ghost = g.field.transform.Find("Preload");
var o = "pose " + pose.position.ToString("F2") + " ghost " + (ghost ? ghost.position.ToString("F2") : "none") + "\n";
var near = Physics.OverlapSphere(pose.position, 6f, ~0, QueryTriggerInteraction.Collide);
foreach (var c in near.Take(30)) o += "  " + c.name + " layer " + c.gameObject.layer + " enabled " + c.enabled + " trigger " + c.isTrigger + " owner " + (c.GetComponentInParent<Protobot.SavedObject>()?.id ?? "-") + "\n";
var parts = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(p => p.gameObject.activeInHierarchy).Take(3);
foreach (var p in parts) o += "part " + p.id + " colliders " + p.GetComponentsInChildren<Collider>(true).Length + " enabled " + p.GetComponentsInChildren<Collider>().Count(c => c.enabled) + " layer " + p.gameObject.layer + "\n";
return o;
