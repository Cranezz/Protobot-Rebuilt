// (Play) parts panel on category N (Temp/pcat.txt), scrolled to the top or "N find NAME" (scrolled to that row)
var arg = System.IO.File.ReadAllText("Temp/pcat.txt").Trim().Split(new[]{' '}, 3);
var pb = UnityEngine.Object.FindAnyObjectByType<Protobot.Interface.PartsBrowser>();
var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
pb.GetType().GetMethod("SetCollapsed", flags).Invoke(pb, new object[] { false });
pb.GetType().GetMethod("SetTab", flags).Invoke(pb, new object[] { 0 });
pb.GetType().GetMethod("SetCategory", flags).Invoke(pb, new object[] { int.Parse(arg[0]) });
var scroll = pb.GetComponentsInChildren<UnityEngine.UI.ScrollRect>().First(s => s.name == "Scroll");
Canvas.ForceUpdateCanvases();
if (arg.Length > 2) {
    var row = scroll.content.Cast<Transform>().FirstOrDefault(t => t.name.Contains(arg[2]));
    if (row == null) return "no row " + arg[2] + ": " + string.Join(", ", scroll.content.Cast<Transform>().Select(t => t.name));
    var y = -((RectTransform)row).anchoredPosition.y - 40f;
    scroll.content.anchoredPosition = new Vector2(0f, Mathf.Max(0f, y));
}
return string.Join(", ", scroll.content.Cast<Transform>().Select(t => t.name).Take(40));
