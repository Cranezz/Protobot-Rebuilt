// What a click at the screen point of the part's middle would hang the charm on (PartCharms.Under).
var p = Protobot.Tools.SelectTool.SelectedPart;
var cam = Protobot.PivotCamera.Main.camera;
var sp = (UnityEngine.Vector2)cam.WorldToScreenPoint(p.GetComponent<UnityEngine.Renderer>().bounds.center);
var m = typeof(Protobot.Online.PartCharms).GetMethod("Under", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
var args = new object[] { sp, null, null };
var ok = (bool)m.Invoke(null, args);
return "under " + ok + " part " + ((UnityEngine.GameObject)args[1])?.name + " at " + args[2];
