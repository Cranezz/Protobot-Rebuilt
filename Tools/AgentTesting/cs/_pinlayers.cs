var p = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(o => o.id.StartsWith("OVPN")).ToList();
var s = "pins " + p.Count;
var colliders = UnityEngine.Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Where(c => c.attachedRigidbody != null && c.attachedRigidbody.transform.parent != null && c.attachedRigidbody.transform.parent.name == "Simulation").ToList();
var byLayer = colliders.GroupBy(c => c.gameObject.layer).Select(g => g.Key + ":" + g.Count());
s += " sim colliders by layer " + string.Join(",", byLayer) + " | 16-18 collide " + !Physics.GetIgnoreLayerCollision(16, 18);
return s;
