// (Play) aims the camera at the t_stack tower (60, y, 60) from the side: Temp/aim.txt "y pitch yaw distance" (default 12 15 30 45).
var v = new[] { 12f, 15f, 30f, 45f };
try { v = System.IO.File.ReadAllText("Temp/aim.txt").Trim().Split(' ').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); } catch {}
foreach (var i in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Intro>(FindObjectsSortMode.None)) UnityEngine.Object.Destroy(i.gameObject);
Protobot.PivotCamera.Main.SetTransform(new Vector3(60, v[0], 60), new Vector3(v[1], v[2], 0f), -v[3]);
UnityEditor.EditorApplication.isPaused = false;
return "aimed";
