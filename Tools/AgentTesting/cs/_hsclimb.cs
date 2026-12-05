// Play, a run on: holds the robot (kinematic) with its lowest point at H, its side against the Ladder post at (-23.5, 0); reads ClimbLevel
var g = Protobot.Game.SkillsGame.Current;
var h = float.Parse(System.IO.File.ReadAllText("Temp/hsclimb.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture);
var bodies = new System.Collections.Generic.List<UnityEngine.Rigidbody>();
foreach (var rb in Protobot.Motion.Sandbox.Instance.Root.GetComponentsInChildren<UnityEngine.Rigidbody>()) if (rb.gameObject.layer == Protobot.Motion.Sandbox.Layer) bodies.Add(rb);
var cols = new System.Collections.Generic.List<UnityEngine.Collider>();
foreach (var c in Protobot.Motion.Sandbox.Instance.Root.GetComponentsInChildren<UnityEngine.Collider>()) if (c.gameObject.layer == Protobot.Motion.Sandbox.Layer && c.enabled && !c.isTrigger) cols.Add(c);
var b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds);
var post = g.field.ToWorld(new UnityEngine.Vector2(-23.5f, 0f), 0f);
var toward = (post - g.field.ToWorld(new UnityEngine.Vector2(-60f, 0f), 0f)).normalized;
var support = b.extents.x * UnityEngine.Mathf.Abs(toward.x) + b.extents.z * UnityEngine.Mathf.Abs(toward.z);
var target = post - toward * (1.0f + support - 4f); target.y = g.field.transform.position.y + h + b.extents.y;
var move = target - b.center;
foreach (var rb in bodies) { rb.isKinematic = true; rb.position += move; rb.transform.position += move; }
UnityEngine.Physics.SyncTransforms();
var hits = UnityEngine.Physics.OverlapBox(post + UnityEngine.Vector3.up * (h + 3f), new UnityEngine.Vector3(1.5f, 2f, 1.5f), UnityEngine.Quaternion.identity, 1 << Protobot.Motion.Sandbox.FieldLayer);
var names = string.Join(",", System.Linq.Enumerable.Select(hits, x => x.name));
return "near post: " + names + " | moved " + move.ToString("F1") + " climb " + g.ClimbLevel();
