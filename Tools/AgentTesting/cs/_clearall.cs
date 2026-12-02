if (Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Stop();
System.Type.GetType("Protobot.EditorTools.MotionTestRig, Assembly-CSharp-Editor").GetMethod("Clear").Invoke(null, null);
Protobot.PartsManager.DestroyLoadedObjects();
return "cleared, left " + UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(UnityEngine.FindObjectsSortMode.None).Length;
