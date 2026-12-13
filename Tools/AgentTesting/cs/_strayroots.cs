var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var gone = new System.Collections.Generic.List<string>();
foreach (var g in s.GetRootGameObjects()) if (g.name == "Play Page" || g.name == "Simulation") { gone.Add(g.name); UnityEngine.Object.DestroyImmediate(g); }
return "removed " + string.Join(", ", gone) + " | dirty " + s.isDirty;
