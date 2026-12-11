var f = typeof(Protobot.Online.StatTrackers).GetField("pending", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
((System.Collections.Generic.Dictionary<string, long>)f.GetValue(null)).Clear();
UnityEngine.PlayerPrefs.DeleteKey("V2.Cosmetics.TrackPending");
var t = Protobot.Online.Cosmetics.FindTracker("tfake"); t.n = 1482; t.stat = "points";
return "value " + Protobot.Online.StatTrackers.Value("tfake");
