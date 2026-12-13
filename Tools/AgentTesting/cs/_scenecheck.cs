var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
return s.name + " dirty " + s.isDirty + " roots: " + string.Join(", ", s.GetRootGameObjects().Select(g => g.name));
