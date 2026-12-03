// (Play) The guest account pop-up (build 131). Temp/accountask.txt: "ask" (shows it: what it built), "make" (presses
// Make an account: the Profile page should open), "notnow" (presses Not now), "state" (guest? used time).
var cmd = System.IO.File.ReadAllText("Temp/accountask.txt").Trim();
var T = typeof(Protobot.Online.OnlineServices).Assembly.GetType("Protobot.Online.AccountAsk");
var F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
var dialog = (Protobot.Interface.Dialog)T.GetField("dialog", F).GetValue(null);
if (cmd == "state") return "guest " + T.GetProperty("IsGuest", F).GetValue(null) + " busy " + T.GetProperty("Busy", F).GetValue(null) + " dialogs " + Protobot.Interface.Dialog.OpenCount;
if (cmd == "ask") {
  T.GetMethod("Ask", F).Invoke(null, null);
  dialog = (Protobot.Interface.Dialog)T.GetField("dialog", F).GetValue(null);
  var sb = new System.Text.StringBuilder("title '" + dialog.Title.text + "' | ");
  foreach (var t in dialog.GetComponentsInChildren<TMPro.TextMeshProUGUI>()) sb.Append(t.text.Substring(0, Mathf.Min(40, t.text.Length)) + " | ");
  return sb.ToString();
}
if (dialog == null) return "no pop-up open";
foreach (var b in dialog.Footer.GetComponentsInChildren<UnityEngine.UI.Button>())
  if ((cmd == "make" && b.name == "Make an account") || (cmd == "notnow" && b.name == "Not now")) { b.onClick.Invoke(); break; }
return "pressed; pop-up open " + (T.GetField("dialog", F).GetValue(null) != null) + ", Multiplayer screen open " + Protobot.Online.OnlineWindow.IsOpen;
