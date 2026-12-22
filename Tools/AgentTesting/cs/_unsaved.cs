// (Play) The original's "This build has unsaved changes" question. Temp/unsaved.txt: "Save" / "Discard" / "Cancel" presses that; anything else lists its buttons.
var c = System.IO.File.ReadAllText("Temp/unsaved.txt").Trim();
var ui = UnityEngine.Object.FindAnyObjectByType<Protobot.UI.UnsavedChangesUI>();
if (ui == null) return "not open";
var s = "";
foreach (var b in ui.GetComponentsInChildren<UnityEngine.UI.Button>()) {
    s += b.name + ", ";
    if (b.name.StartsWith(c)) { b.onClick.Invoke(); return "pressed " + b.name; }
}
return s;
