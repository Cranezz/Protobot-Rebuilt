// (Edit mode) Removes stray "Simulation" roots left in the open scene (a sandbox made outside Play), without saving.
if (Application.isPlaying) return "in Play: leave Play first";
var n = 0; var names = "";
foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
  if (go.name == "Simulation" || go.name == "Sandbox" || go.name == "Interference probes") { names += go.name + " "; UnityEngine.Object.DestroyImmediate(go); n++; }
return "removed " + n + " " + names + " dirty " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty;
