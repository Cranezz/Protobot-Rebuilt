var game = Protobot.Game.SkillsGame.Current;
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var rc = (System.Collections.Generic.List<Collider>)typeof(Protobot.Game.SkillsGame).GetMethod("RobotColliders", flags).Invoke(game, null);
var zone = game.field.LoaderZones(true).OrderBy(z => (z.transform.position - rc[0].transform.position).sqrMagnitude).First();
var o = "zone " + zone.bounds.min.ToString("F2") + " " + zone.bounds.max.ToString("F2") + "\n";
var near = rc.OrderBy(c => (c.ClosestPoint(zone.transform.position) - zone.ClosestPoint(c.bounds.center)).sqrMagnitude).Take(5);
foreach (var c in near) { var p = Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, zone, zone.transform.position, zone.transform.rotation, out var d, out var dist); o += c.name + " " + c.GetType().Name + " convex " + ((c as MeshCollider) != null ? ((MeshCollider)c).convex.ToString() : "-") + " b " + c.bounds.min.ToString("F2") + "-" + c.bounds.max.ToString("F2") + " pen " + p + " " + dist + " intersects " + c.bounds.Intersects(zone.bounds) + "\n"; }
o += "zone field " + game.field.ToField(zone.bounds.min).ToString("F2") + " " + game.field.ToField(zone.bounds.max).ToString("F2") + " zone pos field " + game.field.ToField(zone.transform.position).ToString("F2") + "\n";
foreach (var lb in game.field.loaderBoxes) o += "box " + lb.box + "\n";
return o;
