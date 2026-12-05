var w = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id.Contains("Traction"));
return w.id + ": " + string.Join(", ", w.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m.name));
