// (Play, a build loaded) building together. Temp/bt.txt:
//   share            starts sharing (the code goes to Temp/bt_code.txt once there)
//   state            code, people (seat, name, selected), parts, the last timeline entries
//   move UID DY      moves a part up DY inches as one undo step (a host change)
//   delete UID       deletes a part as one undo step
//   select UID       selects a part (as clicking it would, in the primary selection)
//   leave
var cmd = System.IO.File.ReadAllText("Temp/bt.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
if (cmd[0] == "share") {
    // (as t_mp1: the 13+ answer and the terms for this editor, so online use is allowed)
    PlayerPrefs.SetString("V2.Birth", "2000-03"); PlayerPrefs.SetInt("V2.TermsAgreed", Protobot.Online.AgeCheck.TermsVersion);
    var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    var task = Protobot.Online.BuildTogether.Share();
    task.ContinueWith(t => System.IO.File.WriteAllText("Temp/bt_code.txt", (t.Result ?? "ok") + " " + Protobot.Online.BuildTogether.Code));
    return "sharing…";
}
if (cmd[0] == "leave") { _ = Protobot.Online.BuildTogether.Leave(null); return "leaving"; }
if (cmd[0] == "move") {
    var part = Protobot.Builds.Timeline.Find(int.Parse(cmd[1]));
    if (part == null) return "no part " + cmd[1];
    Protobot.StateSystems.StateSystem.AddElement(new Protobot.StateSystems.ObjectElement(part));
    part.transform.position += Vector3.up * float.Parse(cmd[2], inv);
    Protobot.StateSystems.StateSystem.AddState(new Protobot.StateSystems.State(new System.Collections.Generic.List<Protobot.StateSystems.IElement> { new Protobot.StateSystems.ObjectElement(part) }));
    return "moved " + cmd[1] + " to " + part.transform.position;
}
if (cmd[0] == "delete") {
    var part = Protobot.Builds.Timeline.Find(int.Parse(cmd[1]));
    if (part == null) return "no part " + cmd[1];
    Protobot.StateSystems.ObjectElement.SetExistence(part, true, false);
    return "deleted " + cmd[1];
}
if (cmd[0] == "select") {
    var part = Protobot.Builds.Timeline.Find(int.Parse(cmd[1]));
    var manager = GameObject.Find("Primary Selection Manager")?.GetComponent<Protobot.SelectionSystem.SelectionManager>();
    if (part == null || manager == null) return "no part or manager";
    manager.current = new Protobot.SelectionSystem.ObjectSelection { gameObject = part };
    return "selected " + cmd[1];
}
var bt = Protobot.Online.BuildTogether.Current;
var sb = new System.Text.StringBuilder();
sb.Append("active ").Append(bt != null).Append(" code ").Append(Protobot.Online.BuildTogether.Code).Append(" seat ").Append(bt != null ? bt.Seat : -1);
if (bt != null) foreach (var p in bt.people) sb.Append(" | ").Append(p.seat).Append(' ').Append(p.name).Append(" sel ").Append(p.selected);
sb.Append("\nparts ").Append(Protobot.PartsManager.FindLoadedObjects().Count).Append('\n');
var entries = Protobot.Builds.Timeline.Entries;
for (var i = System.Math.Max(0, entries.Count - 6); i < entries.Count; i++) {
    var e = entries[i];
    sb.Append(e.kind).Append(' ').Append(e.uid).Append(' ').Append(e.partId).Append(' ').Append(e.position).Append(" step ").Append(e.step).Append('\n');
}
return sb.ToString();
