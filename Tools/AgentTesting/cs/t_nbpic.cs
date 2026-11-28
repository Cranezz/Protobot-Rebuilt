// (Play, the Notebook page open on Pictures) Drives the picture preview as the mouse would. Temp/nbpic.txt: "orbit DX DY",
// "pan DX DY", "zoom N", "choose" (start choosing parts), "pick U V" (a click, 0-1 across/up), "box U1 V1 U2 V2" (Shift+drag),
// "done", "state". Prints the page's state after each.
var cmd = System.IO.File.ReadAllText("Temp/nbpic.txt").Trim().Split(' ');
var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
if (page == null) return "no page";
var t = typeof(Protobot.Interface.NotebookPage);
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
var view = (Protobot.Interface.RobotPicture)t.GetField("view", bf).GetValue(page);
System.Func<int, float> F = i => float.Parse(cmd[i], System.Globalization.CultureInfo.InvariantCulture);
System.Action<string, object[]> Call = (name, args) => t.GetMethod(name, bf).Invoke(page, args);
if (cmd[0] == "orbit") { view.Orbit(new Vector2(F(1), F(2))); Call("Moved", new object[0]); Call("MoveEnded", new object[0]); }
if (cmd[0] == "pan") { view.Pan(new Vector2(F(1), F(2)), 700f); Call("Moved", new object[0]); Call("MoveEnded", new object[0]); }
if (cmd[0] == "zoom") { view.Zoom(F(1)); Call("Moved", new object[0]); Call("MoveEnded", new object[0]); }
if (cmd[0] == "choose") Call("StartPicking", new object[0]);
if (cmd[0] == "done") Call("StopPicking", new object[] { true });
if (cmd[0] == "pick") Call("Pick", new object[] { new Vector2(F(1), F(2)) });
if (cmd[0] == "box") Call("PickBox", new object[] { new Vector2(F(1), F(2)), new Vector2(F(3), F(4)) });
var chosen = (System.Collections.Generic.HashSet<GameObject>)t.GetField("chosen", bf).GetValue(page);
var names = string.Join(", ", chosen.Where(o => o != null).Select(o => o.GetComponent<Protobot.SavedObject>().id.Split('-')[0]).GroupBy(x => x).Select(g => g.Key + " x" + g.Count()));
return "angle " + t.GetField("angle", bf).GetValue(page) + " picking " + t.GetField("picking", bf).GetValue(page)
    + " chosenOnly " + t.GetField("chosenOnly", bf).GetValue(page) + " chosen " + chosen.Count + " shown " + view.only.Count
    + " yaw " + view.yaw.ToString("F0") + " pitch " + view.pitch.ToString("F0") + " dist " + view.distance.ToString("F1") + " | " + names;
