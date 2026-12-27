// (Play) closes every open window (the "Make a free account" one comes up by itself after a while and Simulate waits for it)
var n = 0; foreach (var d in UnityEngine.Object.FindObjectsByType<Protobot.Interface.Dialog>(FindObjectsSortMode.None)) { d.Close(); n++; }
return "closed " + n;
