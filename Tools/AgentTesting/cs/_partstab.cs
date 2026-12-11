// (Play) The parts panel's tab from Temp/partstab.txt (0 Parts, 1 Inspect, 2 History).
var n = int.Parse(System.IO.File.ReadAllText("Temp/partstab.txt").Trim());
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
if (pb == null) return "no browser";
pb.GetType().GetMethod("SetTab", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Invoke(pb, new object[] { n });
return "tab " + n;
