var m = GameObject.Find("Orbit UI").transform.Find("Sphere").GetComponent<MeshRenderer>().sharedMaterial;
return m.name + " " + m.color + " " + UnityEditor.AssetDatabase.GetAssetPath(m);
