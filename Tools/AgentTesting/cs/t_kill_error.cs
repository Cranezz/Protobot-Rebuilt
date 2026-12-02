foreach (var t in Resources.FindObjectsOfTypeAll<TMPro.TextMeshPro>()) if (t.gameObject.scene.IsValid() && t.name == "Error") UnityEngine.Object.Destroy(t.transform.root.gameObject == t.gameObject ? t.gameObject : t.transform.parent.gameObject);
return "ok";
