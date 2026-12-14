// Pinnacle prep: on a GameField made from the Override light model (match layout), lists pins and cups on the field
// with field-frame centre, transform height, each half's direction (field frame) and color; goals; loaders; tape.
var def = Resources.LoadAll<Protobot.Game.GameDefinition>("Games").First(g => g.title == "Override");
var field = Protobot.Game.GameField.Create(def, true, false);
var sb = new System.Text.StringBuilder();
foreach (var g in field.goals) sb.Append("goal " + g.name + " at " + g.position.ToString("F1") + " top " + g.top.ToString("F2") + " " + g.quadrant + " alliance " + g.alliance + "\n");
sb.Append("loaders red " + string.Join(" ", field.loaders.Select(l => l.ToString("F1"))) + " blue " + string.Join(" ", field.blueLoaders.Select(l => l.ToString("F1"))) + "\n");
foreach (var t in field.GetComponentsInChildren<Transform>(false)) {
  var pin = t.name.StartsWith("276-9250-80x"); var cup = t.name.StartsWith("276-9250-81x");
  if (pin || cup) {
    var halves = string.Join(" ", t.GetComponentsInChildren<MeshRenderer>(true).Select(r => { var d = t.InverseTransformDirection(r.transform.TransformDirection(Vector3.forward)); var w = field.transform.InverseTransformDirection(r.transform.TransformDirection(Vector3.forward)); return "[" + Protobot.Game.ElementShapes.ColorOf(r) + " local " + d.ToString("F2") + " field " + w.ToString("F2") + "]"; }));
    sb.Append(t.name + " at " + field.ToField(t.position).ToString("F2") + " h " + field.HeightOf(t.position).ToString("F2") + " " + halves + "\n");
  }
  if (t.name.ToLower().Contains("tape")) sb.Append("TAPE " + t.name + " parent " + t.parent.name + " at " + field.ToField(t.position).ToString("F1") + "\n");
}
UnityEngine.Object.Destroy(field.gameObject);
return sb.ToString();
