// (Edit) the claw's prefab child: its pieces, sub-meshes and materials
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ProtobotRebuilt/Resources/Part Prefabs/VEX/Motion Parts.prefab");
var claw = prefab.transform.Find("V5 Claw");
if (claw == null) return "no claw child: " + string.Join(",", prefab.transform.Cast<Transform>().Select(t => t.name));
var pieces = claw.GetComponent<Protobot.Motion.PartPieces>();
var mesh = claw.GetComponent<MeshFilter>().sharedMesh;
var mats = claw.GetComponent<MeshRenderer>().sharedMaterials;
return "pieces " + (pieces == null ? "none" : string.Join(",", pieces.pieces)) + " | submeshes " + mesh.subMeshCount + " tris " + mesh.triangles.Length / 3 + " | mats " + string.Join(",", mats.Select(m => m == null ? "null" : m.name));
