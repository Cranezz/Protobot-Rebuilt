// (Play) the battery: its clips, neighbours, place
var b = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).First(s => s.id == "BTRY").gameObject;
var hold = b.GetComponent<Protobot.Motion.BatteryHold>();
var r = b.GetComponent<Renderer>().bounds;
var clips = UnityEngine.Object.FindObjectsByType<Protobot.SavedObject>(FindObjectsSortMode.None).Where(s => s.id == "BTCL").Select(s => s.gameObject).ToList();
return "battery box " + r.min.ToString("F2") + ".." + r.max.ToString("F2") + " held by " + (hold == null ? "no hold" : hold.Clips.Count.ToString()) + " neighbours " + Protobot.GroupManager.Neighbours(b).Count() + " | clips " + string.Join(" ", clips.Select(c => c.transform.position.ToString("F2") + " seat " + Protobot.Motion.BatteryClip.SeatHeight(c).ToString("F3") + " nbrs " + Protobot.GroupManager.Neighbours(c).Count()));
