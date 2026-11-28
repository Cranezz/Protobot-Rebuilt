// (Play) The layout rework (build 89): the top bar's workspaces, menus, chips and the view toggles under the view cube.
// Temp/layout.txt: "home off", "state", "go KIND" (Workspace.Switch), "click KIND" (the top bar's button), "menu NAME"
// (opens a menu, lists its rows), "close", "open FILE" (a sample build), "flip N" (view toggle N), "shot NAME".
var cmd = System.IO.File.ReadAllText("Temp/layout.txt").Trim();
var bar = Protobot.Interface.TopBar.Instance;
System.Func<string> State = () => {
    var s = "workspace " + Protobot.Interface.Workspace.Current + " sandbox " + Protobot.Motion.Sandbox.Running + " code " + Protobot.RobotCode.CodePanel.IsOpen;
    var right = bar.transform.Find("Bar/Right");
    if (right != null) foreach (Transform c in right) {
        var t = c.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        s += "\n  " + c.name + (c.gameObject.activeSelf ? "" : " (hidden)") + (t != null ? " '" + t.text + "'" : "") + (c.TryGetComponent(out UnityEngine.UI.Image im) ? " enabled " + im.enabled : "");
    }
    var ws = bar.transform.Find("Bar/Workspaces") as RectTransform;
    s += "\n  workspaces at x " + ws.anchoredPosition.x + " w " + ws.rect.width;
    var left = bar.transform.Find("Bar/Left") as RectTransform;
    s += " left w " + left.rect.width + " right w " + ((RectTransform)right).rect.width + " bar w " + ((RectTransform)bar.transform.Find("Bar")).rect.width;
    var vt = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.ViewToggles>();
    s += "\n  view toggles " + (vt != null);
    var options = GameObject.Find("Build Canvas").transform.Find("Camera Options");
    foreach (Transform c in options) { var rc = c as RectTransform; s += "\n    " + c.name + " " + (rc != null ? rc.anchoredPosition + " " + rc.sizeDelta : "") + (c.gameObject.activeSelf ? "" : " off"); }
    return s;
};
if (cmd == "home off") {
    var launch = GameObject.Find("Launch Canvas");
    if (launch != null) foreach (var b in launch.GetComponentsInChildren<UnityEngine.UI.Button>(true)) if (b.name == "Close Button" && b.transform.parent.name == "Splash Screen" && b.gameObject.activeInHierarchy) { b.onClick.Invoke(); return "closed home"; }
    return "no home";
}
if (cmd.StartsWith("go ")) { Protobot.Interface.Workspace.Switch((Protobot.Interface.Workspace.Kind)System.Enum.Parse(typeof(Protobot.Interface.Workspace.Kind), cmd.Substring(3))); return State(); }
if (cmd.StartsWith("click ")) {
    var b = bar.transform.Find("Bar/Workspaces/" + cmd.Substring(6)).GetComponent<UnityEngine.UI.Button>();
    b.onClick.Invoke();
    return State();
}
if (cmd.StartsWith("menu ")) {
    var name = cmd.Substring(5);
    var b = bar.transform.Find("Bar/Left/" + name).GetComponent<UnityEngine.UI.Button>();
    b.onClick.Invoke();
    var menu = GameObject.Find(name + " Menu");
    if (menu == null) return "no menu";
    var s = name + ":";
    foreach (Transform row in menu.transform) {
        var label = row.Find("Label");
        var check = row.Find("Check");
        s += "\n  " + (label != null ? label.GetComponent<TMPro.TextMeshProUGUI>().text : "----") + (check != null ? (check.Find("Dot") != null ? "  [on]" : "  [off]") : "");
    }
    return s;
}
if (cmd == "close") { var m = typeof(Protobot.Interface.TopBar).GetMethod("CloseMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); m.Invoke(bar, null); return "closed"; }
if (cmd.StartsWith("open ")) {
    var builds = UnityEngine.Object.FindFirstObjectByType<Protobot.Builds.BuildsManager>(FindObjectsInactive.Include);
    var path = @"C:/Dev/ProtobotRebuiltV2/ProtobotRebuiltV2/Sample Builds/" + cmd.Substring(5) + ".pbb";
    Protobot.PartsManager.DestroyLoadedObjects();
    builds.LoadRecovered(Protobot.Builds.BuildFile.Read(path), path);
    return "opened " + path;
}
if (cmd.StartsWith("flip ")) {
    var vt = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.ViewToggles>();
    var buttons = GameObject.Find("Build Canvas").transform.Find("Camera Options").GetComponentsInChildren<UnityEngine.UI.Button>().Where(x => x.name == "Grid" || x.name == "Holes only" || x.name == "Shadows").ToList();
    var i = int.Parse(cmd.Substring(5));
    buttons[i].onClick.Invoke();
    return "flipped " + buttons[i].name;
}
if (cmd.StartsWith("card ")) {
    var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Game.PlayPage>();
    if (page == null) return "no page";
    var b = page.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(x => x.name == cmd.Substring(5));
    if (b == null) return "no card " + cmd.Substring(5);
    b.onClick.Invoke();
    return "game " + Protobot.Game.SkillsGame.Active + " page " + Protobot.Game.PlayPage.IsOpen;
}
if (cmd.StartsWith("bar ")) {
    var holder = Protobot.Interface.Interface.Root.Find("Simulate Bar");
    var b = holder.GetComponentsInChildren<UnityEngine.UI.Button>(true).FirstOrDefault(x => x.name == cmd.Substring(4));
    if (b == null) return "no button";
    b.onClick.Invoke();
    var sb = Protobot.Motion.Sandbox.Instance;
    var dp = GameObject.Find("Devices Panel/Window") as GameObject;
    var w = dp != null ? (RectTransform)dp.transform : null;
    return "bar shown " + holder.Find("Bar").gameObject.activeSelf + " paused " + (sb != null && sb.Paused) + " view " + (sb != null ? sb.View.ToString() : "-") + " devices " + (w != null ? w.rect.ToString() : "none");
}
if (cmd.StartsWith("nb ")) {
    var page = UnityEngine.Object.FindFirstObjectByType<Protobot.Interface.NotebookPage>();
    if (page == null) return "no page";
    var b = page.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(x => x.name == cmd.Substring(3));
    if (b == null) return "no button " + cmd.Substring(3);
    b.onClick.Invoke();
    return "pressed " + cmd.Substring(3) + " page " + Protobot.Interface.NotebookPage.IsOpen;
}
if (cmd.StartsWith("shot ")) {
    var t = System.Type.GetType("Protobot.Editor.Playtest, Protobot.Editor");
    return (string)t.GetMethod("Screenshot").Invoke(null, new object[] { cmd.Substring(5) });
}
return State();
