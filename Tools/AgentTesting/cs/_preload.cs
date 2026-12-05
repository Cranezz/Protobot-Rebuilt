// Play: each Preload spot on the open game: touching? and the nearest robot collider to the pin's middle.
var g = Protobot.Game.SkillsGame.Current;
if (g == null) return "no game";
var sb = new System.Text.StringBuilder();
foreach (Protobot.Game.SkillsGame.PreloadSpot spot in System.Enum.GetValues(typeof(Protobot.Game.SkillsGame.PreloadSpot))) {
  g.SetPreloadSpot(spot);
  var pose = g.PreloadPoseNow;
  var touching = g.PreloadTouching(pose);
  var hits = UnityEngine.Physics.OverlapSphere(pose.position, 6f, ~0, UnityEngine.QueryTriggerInteraction.Ignore);
  var best = 99f; string who = "";
  foreach (var h in hits) { var owner = h.GetComponentInParent<Protobot.SavedObject>(); if (owner == null) continue; var d = UnityEngine.Vector3.Distance(h.ClosestPoint(pose.position), pose.position); if (d < best) { best = d; who = owner.name + " " + h.GetType().Name + " L" + h.gameObject.layer; } }
  sb.AppendLine(spot + " touching " + touching + " at " + pose.position.ToString("F1") + " nearest " + best.ToString("F2") + " " + who + " (" + hits.Length + " colliders within 6\")");
}
return sb.ToString();
