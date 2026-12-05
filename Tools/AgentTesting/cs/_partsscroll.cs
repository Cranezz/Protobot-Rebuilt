// (Play) Temp/partsscroll.txt: "open CATEGORY FAMILY Y" = that category, scrolled to Y, clicks the family's row; "read" = the
// scroll position, content height and where the family's row is in the viewport.
var cmd = System.IO.File.ReadAllText("Temp/partsscroll.txt").Trim().Split('|');
var t = typeof(Protobot.Interface.PartsBrowser);
var pb = UnityEngine.Object.FindAnyObjectByType(t);
if (pb == null) return "no parts browser";
var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
var content = (RectTransform)t.GetField("content", bf).GetValue(pb);
var scroll = (UnityEngine.UI.ScrollRect)t.GetField("scroll", bf).GetValue(pb);
Func<string, RectTransform> row = n => { foreach (RectTransform c in content) if (c.name == "Family " + n) return c; return null; };
if (cmd[0] == "open") {
    var cats = (string[])t.GetField("Categories", bf | System.Reflection.BindingFlags.Static).GetValue(null);
    t.GetMethod("SetCategory", bf).Invoke(pb, new object[] { Array.IndexOf(cats, cmd[1]) });
    Canvas.ForceUpdateCanvases();
    content.anchoredPosition = new Vector2(0f, float.Parse(cmd[3]));
    Canvas.ForceUpdateCanvases();
    var r = row(cmd[2]);
    if (r == null) return "no family " + cmd[2];
    var before = scroll.viewport.InverseTransformPoint(r.position).y;
    PlayerPrefs.SetString("t_ps_family", cmd[2]);
    r.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
    return "y " + content.anchoredPosition.y.ToString("0") + " row at " + before.ToString("0") + " height " + content.rect.height.ToString("0");
}
if (cmd[0] == "prep") {
    var cats = (string[])t.GetField("Categories", bf | System.Reflection.BindingFlags.Static).GetValue(null);
    t.GetMethod("SetCategory", bf).Invoke(pb, new object[] { Array.IndexOf(cats, cmd[1]) });
    Canvas.ForceUpdateCanvases();
    content.anchoredPosition = new Vector2(0f, float.Parse(cmd[3]));
    Canvas.ForceUpdateCanvases();
    var r = row(cmd[2]);
    if (r == null) return "no family " + cmd[2];
    PlayerPrefs.SetString("t_ps_family", cmd[2]);
    var sp = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center));
    PlayerPrefs.SetFloat("t_ps_x", sp.x); PlayerPrefs.SetFloat("t_ps_y", sp.y);
    return "row at screen " + sp;
}
if (cmd[0] == "mouse") {
    var sp = new Vector2(PlayerPrefs.GetFloat("t_ps_x"), PlayerPrefs.GetFloat("t_ps_y"));
    UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, new UnityEngine.InputSystem.LowLevel.MouseState { position = sp, buttons = (ushort)int.Parse(cmd[1]) });
    return "mouse " + sp + " " + cmd[1];
}
var f = row(PlayerPrefs.GetString("t_ps_family"));
return "y " + content.anchoredPosition.y.ToString("0") + " height " + content.rect.height.ToString("0") + " viewport " + scroll.viewport.rect.height.ToString("0") + " row at " + (f != null ? scroll.viewport.InverseTransformPoint(f.position).y.ToString("0") : "none") + " velocity " + scroll.velocity;
