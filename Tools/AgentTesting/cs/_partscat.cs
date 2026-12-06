// Sets the parts list's category (Temp/partscat.txt: index) and reports the shown count.
var i = int.Parse(System.IO.File.ReadAllText("Temp/partscat.txt").Trim());
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
if (pb == null) return "no browser";
var t = System.Diagnostics.Stopwatch.StartNew();
pb.GetType().GetMethod("SetCategory", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance).Invoke(pb, new object[] { i });
return "category " + i + " in " + t.ElapsedMilliseconds + " ms";
