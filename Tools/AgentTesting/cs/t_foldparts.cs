var pb = Protobot.Interface.PartsBrowser.Instance;
pb.GetType().GetMethod("SetCollapsed", System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(pb, new object[]{true});
Protobot.Builds.BuildsManager b = UnityEngine.Object.FindAnyObjectByType<Protobot.Builds.BuildsManager>(); Protobot.Interface.SaveIndicator.Saved();
return "folded";
