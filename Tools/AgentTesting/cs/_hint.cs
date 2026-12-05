var v = new System.Collections.Generic.List<UnityEngine.Vector3> { new UnityEngine.Vector3(0,0,0), new UnityEngine.Vector3(2,0,0), new UnityEngine.Vector3(0,1,0), new UnityEngine.Vector3(0,0,1.5f) };
var t = new System.Collections.Generic.List<int> { 0,2,1, 0,1,3, 0,3,2, 1,2,3 };
var s = Protobot.CadImport.ShapeSignature.Of(v, t);
var l = Protobot.CadImport.Recognizer.Shortlist(s, "276-4840-001 Rev38");
return l.Count + " first " + (l.Count > 0 ? l[0].id + " " + l[0].hinted : "-");
