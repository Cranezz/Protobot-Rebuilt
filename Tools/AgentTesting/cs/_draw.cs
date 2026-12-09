// (Play) #24 drawing on a plastic piece. Temp/draw.txt, one command:
//   open                 a new piece in the polycarbonate editor: a 4" x 6" rectangle with a 1" circle cut out, Make piece, Draw on it
//   strokes              a marker squiggle, a line, a fill inside a drawn box, an eraser rub (as the editor's mouse makes them)
//   mouse X0 Y0 X1 Y1    a marker stroke through the editor's own mouse code (sketch inches; HandlePaintMouse by reflection)
//   tool N / color HEX   the bar's tool (0 marker 1 line 2 fill 3 eraser) / color
//   undo / redo / state  the editor's undo, redo, strokes and picture size
//   shot NAME            the screen to Temp/NAME.png
//   create               makes the piece, stops placing, puts a copy at (0, 3, 0) on the grid; "info" what it carries
var cmd = System.IO.File.ReadAllText("Temp/draw.txt").Trim().Split(' ');
var inv = System.Globalization.CultureInfo.InvariantCulture;
System.Func<int, float> F = i => float.Parse(cmd[i], inv);
var bf = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
var T = typeof(Protobot.Polycarb.SheetEditor);
var ed = Protobot.Polycarb.SheetEditor.Instance;
System.Func<string, object> Get = n => T.GetField(n, bf).GetValue(ed);
System.Action<string, object[]> Call = (n, a) => { foreach (var m in T.GetMethods(bf)) if (m.Name == n && m.GetParameters().Length == a.Length) { m.Invoke(ed, a); return; } throw new System.Exception("no " + n); };
var stageT = T.GetNestedType("Stage", System.Reflection.BindingFlags.NonPublic);
if (cmd[0] == "open") {
  var close = GameObject.Find("Close Button"); if (close != null) close.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
  if (ed != null) { ed.Close(); return "closed the open one: run open again"; }
  Protobot.Polycarb.SheetEditor.Open();
  ed = Protobot.Polycarb.SheetEditor.Instance;
  Call("AddRectangle", new object[] { new Vector2(0f, 0f), new Vector2(4f, 6f) });
  var sk = (Protobot.Polycarb.SketchData)Get("sketch");
  var c = sk.AddPoint(new Vector2(2f, 4.5f));
  sk.Add(Protobot.Polycarb.EntityKind.Circle, c.id, 0, 0, 0, 0.5f);
  Call("Changed", new object[] { true });
  Call("SetStage", new object[] { System.Enum.Parse(stageT, "Piece") });
  sk.chosen.Clear();
  sk.chosen.Add(new Vector2(0.3f, 0.3f));   // the plate (not the circle's disc)
  Call("SetStage", new object[] { System.Enum.Parse(stageT, "Draw") });
  return "open, stage " + Get("stage") + " strokes " + sk.strokes.Count;
}
if (cmd[0] == "info" || cmd[0] == "reload") {
  Protobot.Custom.CustomPartData newest = null;
  foreach (var p in Protobot.Custom.CustomParts.OfKind("POLY")) if (newest == null || p.created > newest.created) newest = p;
  var objs = new System.Collections.Generic.List<GameObject>();
  foreach (var o in Protobot.PartsManager.FindLoadedObjects()) if (o.GetComponent<Protobot.SavedObject>().id == newest.Id) objs.Add(o);
  if (cmd[0] == "reload") {
    var data = Protobot.Builds.SceneBuild.ToBuildData();
    Protobot.PartsManager.DestroyLoadedObjects();
    Protobot.Builds.SceneBuild.GenerateBuild(data);
    return "reloaded";
  }
  var r = newest.Id + " drawing " + (newest.drawing != null ? newest.drawing.Length : 0) + " chars rect " + newest.drawRect + " strokes in sketch " + (newest.sketch.Contains("strokes") ? "yes" : "no") + "; copies " + objs.Count;
  foreach (var o in objs) { var d = o.transform.Find("Drawing"); r += " | " + (d != null ? "drawing child, layer " + d.gameObject.layer + " on " + d.GetComponent<MeshRenderer>().enabled + " mat " + d.GetComponent<MeshRenderer>().sharedMaterial.shader.name : "no drawing child"); }
  return r;
}
if (cmd[0] == "place") {
  Protobot.Custom.CustomPartData newest = null;
  foreach (var p in Protobot.Custom.CustomParts.OfKind("POLY")) if (newest == null || p.created > newest.created) newest = p;
  var placement = UnityEngine.Object.FindAnyObjectByType<Protobot.Placement>();
  if (placement != null) placement.StopPlacing();
  Protobot.PartsManager.DestroyLoadedObjects();
  var a = Protobot.PartsManager.GeneratePart(newest.Id, new Vector3(0f, 1f, 0f), Quaternion.Euler(0f, 0f, 0f));
  var b = Protobot.PartsManager.GeneratePart(newest.Id, new Vector3(6f, 3f, 0f), Quaternion.Euler(-60f, 0f, 0f));
  return "placed 2 of " + newest.Id;
}
if (ed == null) return "no editor";
if (cmd[0] == "create") { Call("CreatePiece", new object[0]); return "created"; }
var sketch = (Protobot.Polycarb.SketchData)Get("sketch");
if (cmd[0] == "strokes") {
  Call("Remember", new object[0]);
  var squiggle = new Protobot.Polycarb.DrawStroke { kind = 0, color = new Color(0.78f, 0.06f, 0.18f, 1f), width = 0.125f };
  for (var i = 0; i <= 40; i++) squiggle.points.Add(new Vector2(0.5f + 3f * i / 40f, 1.2f + 0.4f * Mathf.Sin(i * 0.5f)));
  sketch.strokes.Add(squiggle);
  // a box of lines, filled yellow
  var k = new Color(0.1f, 0.1f, 0.1f, 1f);
  var box = new[] { new Vector2(0.6f, 2.2f), new Vector2(3.4f, 2.2f), new Vector2(3.4f, 3.4f), new Vector2(0.6f, 3.4f) };
  for (var i = 0; i < 4; i++) sketch.strokes.Add(new Protobot.Polycarb.DrawStroke { kind = 2, color = k, width = 0.0625f, points = new System.Collections.Generic.List<Vector2> { box[i], box[(i + 1) % 4] } });
  sketch.strokes.Add(new Protobot.Polycarb.DrawStroke { kind = 3, color = new Color(0.95f, 0.72f, 0.02f, 1f), points = new System.Collections.Generic.List<Vector2> { new Vector2(2f, 2.8f) } });
  // fill the rest of the piece blue (stops at the box, the circle's hole and the edge)
  sketch.strokes.Add(new Protobot.Polycarb.DrawStroke { kind = 3, color = new Color(0.12f, 0.31f, 0.75f, 1f), points = new System.Collections.Generic.List<Vector2> { new Vector2(0.3f, 5.6f) } });
  sketch.strokes.Add(new Protobot.Polycarb.DrawStroke { kind = 1, width = 0.25f, points = new System.Collections.Generic.List<Vector2> { new Vector2(0.5f, 0.4f), new Vector2(3.5f, 0.6f) } });
  T.GetField("paintDirty", bf).SetValue(ed, true);
  return "strokes " + sketch.strokes.Count;
}
if (cmd[0] == "mouse") {
  // HandlePaintMouse needs real mouse presses; this walks its stroke code the same way (press, moves, let go).
  var pt = T.GetNestedType("PaintTool", System.Reflection.BindingFlags.NonPublic);
  var stroke = new Protobot.Polycarb.DrawStroke { kind = 0, color = (Color)Get("paintColor"), width = 0.0625f };
  stroke.points.Add(new Vector2(F(1), F(2)));
  T.GetField("stroke", bf).SetValue(ed, stroke);
  for (var i = 1; i <= 20; i++) {
    var a = stroke.points[stroke.points.Count - 1];
    var b = Vector2.Lerp(new Vector2(F(1), F(2)), new Vector2(F(3), F(4)), i / 20f);
    stroke.points.Add(b);
    Call("PaintLive", new object[] { a, b });
  }
  T.GetField("stroke", bf).SetValue(ed, null);
  Call("Remember", new object[0]);
  sketch.strokes.Add(stroke);
  T.GetField("paintDirty", bf).SetValue(ed, true);
  return "stroke of " + stroke.points.Count;
}
if (cmd[0] == "press" || cmd[0] == "move" || cmd[0] == "release") {
  // a real mouse through the Input System (needs cs/t_ignorefocus.cs): X Y in sketch inches
  var canvasRect = (RectTransform)Get("canvasRect");
  var toCanvas = T.GetMethod("ToCanvas", bf);
  var local = (Vector2)toCanvas.Invoke(ed, new object[] { new Vector2(F(1), F(2)), 0f });
  var screen = RectTransformUtility.WorldToScreenPoint(null, canvasRect.TransformPoint(local));
  var state = new UnityEngine.InputSystem.LowLevel.MouseState { position = screen };
  if (cmd[0] != "release") state = state.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, true);
  UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Mouse.current, state);
  return cmd[0] + " at " + screen;
}
if (cmd[0] == "piece") { Call("SetStage", new object[] { System.Enum.Parse(stageT, "Piece") }); return "stage " + Get("stage"); }
if (cmd[0] == "tool") { Call("SetPaintTool", new object[] { System.Enum.ToObject(T.GetNestedType("PaintTool", System.Reflection.BindingFlags.NonPublic), int.Parse(cmd[1])) }); return "tool " + Get("paintTool"); }
if (cmd[0] == "color") { Color c; ColorUtility.TryParseHtmlString("#" + cmd[1], out c); Call("SetPaintColor", new object[] { c }); return "color " + Get("paintColor"); }
if (cmd[0] == "undo") { Call("Undo", new object[0]); return "strokes " + ((Protobot.Polycarb.SketchData)Get("sketch")).strokes.Count; }
if (cmd[0] == "redo") { Call("Redo", new object[0]); return "strokes " + ((Protobot.Polycarb.SketchData)Get("sketch")).strokes.Count; }
if (cmd[0] == "state") {
  var g = (Protobot.Polycarb.PieceDrawing.Grid)Get("paintGrid");
  return "stage " + Get("stage") + " strokes " + sketch.strokes.Count + " grid " + g.width + "x" + g.height + " at " + g.perInch + "/in, tool " + Get("paintTool");
}
if (cmd[0] == "shot") { UnityEngine.ScreenCapture.CaptureScreenshot(System.IO.Path.GetFullPath("Temp/" + cmd[1] + ".png")); return "ok"; }
return "?";
