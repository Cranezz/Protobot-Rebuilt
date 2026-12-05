var p = Protobot.PartsManager.GeneratePart("VXWHEELS-4\" Omni Wheel", new Vector3(300, 200, 300), Quaternion.identity);
var s = string.Join(", ", p.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name));
UnityEngine.Object.Destroy(p);
return s;
