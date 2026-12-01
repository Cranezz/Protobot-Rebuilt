var boxes = UnityEngine.Object.FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Count(b => b.gameObject.layer == 16);
var hulls = UnityEngine.Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Count(b => b.gameObject.layer == 16);
return "robot boxes " + boxes + " hulls " + hulls;
