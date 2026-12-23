// (Play, editor paused) Temp/stkpl.txt "HELD_ID part-name" a line: holds the part as the parts list does, puts a virtual mouse on the named part's side, places it, and says where it went
var PT = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor"); System.Action<int> Step = n => PT.GetMethod("Frames").Invoke(null, new object[] { n }); var pos = new Vector2(5, 5); var o = "";
var tm = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("TestMouse");
System.Action<UnityEngine.Rendering.ScriptableRenderContext, Camera> hook = (rc, cam) => { tm.MakeCurrent(); UnityEngine.InputSystem.LowLevel.InputState.Change(tm, new UnityEngine.InputSystem.LowLevel.MouseState { position = pos }); };
UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering += hook; var pl = Protobot.Placement.Instance;
try { foreach (var line in System.IO.File.ReadAllLines("Temp/stkpl.txt")) { var q = line.Trim().Split(' '); if (q.Length < 2) continue; var id = q[0].Replace("_", " ");
  var type = Protobot.PartsManager.GetPartType(id.Split('-')[0]); var gen = type.GetComponent<Protobot.PartGenerator>(); Protobot.PartsManager.SetParams(gen, id); if (Protobot.Placement.IsPlacing) pl.StopPlacing(); pl.StartPlacing(new Protobot.PartPlacementData(gen, type, pl.transform));
  var target = GameObject.Find(q[1]); var b = target.GetComponent<Renderer>().bounds; Protobot.PivotCamera.Main.SetTransform(b.center, new Vector3(12, 25, 0), -30f); Step(3); pos = Camera.main.WorldToScreenPoint(b.center); Step(8);
  var before = Protobot.PartsManager.FindLoadedObjects().ToList(); typeof(Protobot.Placement).GetMethod("Place", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(pl, null); Step(2); if (Protobot.Placement.IsPlacing) pl.StopPlacing(); Step(1);
  var made = Protobot.PartsManager.FindLoadedObjects().FirstOrDefault(x => !before.Contains(x)); if (made == null) { o += id + " not placed\n"; continue; } made.name = q.Length > 2 ? q[2] : "N"; var m = made.GetComponent<Renderer>().bounds;
  o += id + " on " + q[1] + ": bottom " + m.min.y.ToString("F2") + " top " + m.max.y.ToString("F2") + " x " + m.center.x.ToString("F2") + " (target top " + b.max.y.ToString("F2") + ", depth " + (b.max.y - m.min.y).ToString("F2") + ")\n"; } }
finally { UnityEngine.Rendering.RenderPipelineManager.beginCameraRendering -= hook; UnityEngine.InputSystem.InputSystem.RemoveDevice(tm); }
return o;
