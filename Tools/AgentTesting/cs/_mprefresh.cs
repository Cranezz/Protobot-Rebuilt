var s = UnityEngine.Object.FindAnyObjectByType<Protobot.Online.OnlineScreen>(); if (s == null) return "no screen";
var m = typeof(Protobot.Online.OnlineScreen).GetMethod("Refresh", System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public, null, System.Type.EmptyTypes, null);
m.Invoke(s, null); return "refreshed";
