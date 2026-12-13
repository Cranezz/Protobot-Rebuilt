using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Protobot.Interface;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Protobot.Polycarb {
    // V2 (build 185): typing a size while drawing, as Fusion and Onshape do. With a shape started (a line's first
    // point, a rectangle's first corner, a circle's centre...), typing a number opens a box by the mouse: the shape
    // takes that size (the mouse still gives its direction), Tab goes to the next size (a rectangle's height, a line's
    // angle), Enter or a click places it, Esc goes back to the mouse. Each typed size becomes a Smart Dimension on
    // what was made, so it holds.
    public partial class SheetEditor {
        private readonly Queue<char> typedChars = new();
        private string[] typedFields;      // null: no box
        private string[] typedText;
        private int typedField;
        private bool typedCommit;
        private bool typedClick;           // HandleMouse: a click made by the typed box
        // Sizes typed in earlier steps of the shape (a slot's length before its width): dimensions to add once it's made.
        private readonly List<(DimensionKind kind, float value, int hint)> typedDims = new();

        private bool TypedOpen => typedFields != null;

        /// <summary>Where a sketch point (inches) is on the screen (demo scripts' "sketch:x,y" targets).</summary>
        public static Vector2 SketchToScreen(Vector2 inches) {
            var ed = Instance;
            if (ed == null || ed.canvasRect == null) throw new System.Exception("the plastic editor isn't open");
            return RectTransformUtility.WorldToScreenPoint(null, ed.canvasRect.TransformPoint(ed.ToCanvas(inches)));
        }

        /// <summary>What the typed box shows (tests): "Field=text|Field=text", or "" when it's closed.</summary>
        public static string TypedState() {
            var ed = Instance;
            if (ed == null || !ed.TypedOpen) return "";
            return string.Join("|", ed.typedFields.Select((f, i) => f + "=" + ed.typedText[i]));
        }

        /// <summary>What can be typed for the shape being drawn now (null: nothing).</summary>
        private string[] TypedFieldsNow() {
            if (stage != Stage.Sketch) return null;
            return tool switch {
                Tool.Line or Tool.Centerline when chainLast >= 0 => new[] { "Length", "Angle" },
                Tool.MidpointLine when clicks.Count == 1 => new[] { "Length" },
                Tool.Rectangle or Tool.CenterRectangle when clicks.Count == 1 => new[] { "Width", "Height" },
                Tool.ThreePointRectangle when clicks.Count == 1 => new[] { "Length" },
                Tool.ThreePointRectangle when clicks.Count == 2 => new[] { "Width" },
                Tool.Circle when clicks.Count == 1 => new[] { "Diameter" },
                Tool.Arc when clicks.Count == 1 => new[] { "Radius" },
                Tool.Slot when clicks.Count == 1 => new[] { "Length" },
                Tool.Slot when clicks.Count == 2 => new[] { "Width" },
                Tool.Polygon when clicks.Count == 1 => new[] { "Across corners" },
                _ => null,
            };
        }

        private void OnTypedChar(char c) => typedChars.Enqueue(c);

        // Every keyboard's typed characters (a second keyboard, or a demo's virtual one, isn't always Keyboard.current).
        private readonly List<Keyboard> typedKeyboards = new();

        private void WatchTyping() {
            foreach (var device in InputSystem.devices) {
                if (device is not Keyboard keyboard || typedKeyboards.Contains(keyboard)) continue;
                keyboard.onTextInput += OnTypedChar;
                typedKeyboards.Add(keyboard);
            }
        }

        private void StopWatchingTyping() {
            foreach (var keyboard in typedKeyboards)
                if (keyboard != null) keyboard.onTextInput -= OnTypedChar;
            typedKeyboards.Clear();
        }

        private void CloseTyped() {
            typedFields = null;
            typedText = null;
            typedCommit = false;
        }

        private void ClearTyped() {
            CloseTyped();
            typedDims.Clear();
        }

        /// <summary>The typed box's keys. True when it took the keyboard this frame (the editor's own keys wait).</summary>
        private bool TypedKeys(Keyboard keyboard) {
            WatchTyping();
            var chars = new List<char>(typedChars);
            typedChars.Clear();
            var now = TypedFieldsNow();
            if (TypedOpen && (now == null || !now.SequenceEqual(typedFields))) CloseTyped();
            if (!TypedOpen) {
                if (now == null) return false;
                var first = chars.FindIndex(c => char.IsDigit(c) || c == '.');
                if (first < 0) return false;
                typedFields = now;
                typedText = new string[now.Length];
                for (var i = 0; i < now.Length; i++) typedText[i] = "";
                typedField = 0;
                chars = chars.Skip(first).ToList();
            }
            if (keyboard.escapeKey.wasPressedThisFrame) {
                CloseTyped();
                return true;
            }
            if (keyboard.tabKey.wasPressedThisFrame) {
                var back = keyboard.shiftKey.isPressed ? -1 : 1;
                typedField = (typedField + back + typedFields.Length) % typedFields.Length;
                return true;
            }
            if (keyboard.backspaceKey.wasPressedThisFrame) {
                var text = typedText[typedField];
                if (text.Length > 0) typedText[typedField] = text.Substring(0, text.Length - 1);
                else if (typedText.All(t => t.Length == 0)) CloseTyped();
                else typedField = (typedField + typedFields.Length - 1) % typedFields.Length;
                return true;
            }
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) {
                typedCommit = true;
                return true;
            }
            foreach (var c in chars) {
                if (char.IsControl(c)) continue;
                if (char.IsDigit(c) || c is '.' or '/' or ' ' or '-' or '"' || char.IsLetter(c)) {
                    if (typedText[typedField].Length < 16) typedText[typedField] += c;
                }
            }
            return true;
        }

        // A typed field's number: inches (3/8, 1 1/2, 2.5"), or degrees for an angle. Null when empty or not a number.
        private float? TypedValue(int i) {
            if (!TypedOpen || i >= typedText.Length) return null;
            var text = typedText[i].Trim();
            if (text.Length == 0) return null;
            if (typedFields[i] == "Angle") {
                return float.TryParse(text.Replace("°", "").Replace("deg", "").Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var degrees)
                    ? degrees : null;
            }
            return Inch.TryParse(text, out var inches) && inches > 0.0005f ? inches : null;
        }

        private bool TypedValid(out string problem) {
            problem = null;
            for (var i = 0; i < typedText.Length; i++) {
                if (typedText[i].Trim().Length == 0 || TypedValue(i).HasValue) continue;
                problem = typedFields[i] == "Angle" ? "Type an angle in degrees, like 30" : "Type a size like 1 1/2, 3/8 or 1.5";
                return false;
            }
            return true;
        }

        private static Vector2 Way(Vector2 v) => v.sqrMagnitude > 1e-10f ? v.normalized : Vector2.right;

        private static float Side(Vector2 v, Vector2 n) => Vector2.Dot(v, n) < 0f ? -1f : 1f;

        /// <summary>Where the click goes for the sizes typed (the mouse gives the way and any size not typed).</summary>
        private SnapInfo TypedSnap(SnapInfo snap) {
            if (!TypedOpen || !TypedValid(out _) || typedText.All(t => t.Trim().Length == 0)) return snap;
            var p = snap.p;
            var v0 = TypedValue(0);
            var v1 = typedText.Length > 1 ? TypedValue(1) : null;
            Vector2 target;
            switch (tool) {
                case Tool.Line:
                case Tool.Centerline: {
                    var start = sketch.P(chainLast);
                    var (end, _) = Straighten(start, snap);
                    var way = v1.HasValue ? new Vector2(Mathf.Cos(v1.Value * Mathf.Deg2Rad), Mathf.Sin(v1.Value * Mathf.Deg2Rad)) : Way(end - start);
                    target = start + way * (v0 ?? Vector2.Distance(start, end));
                    break;
                }
                case Tool.MidpointLine:
                    target = clicks[0] + Way(p - clicks[0]) * ((v0 ?? Vector2.Distance(p, clicks[0]) * 2f) / 2f);
                    break;
                case Tool.Rectangle:
                case Tool.CenterRectangle: {
                    var d = p - clicks[0];
                    var size = new Vector2(v0 ?? Mathf.Abs(d.x) * (tool == Tool.CenterRectangle ? 2f : 1f),
                        v1 ?? Mathf.Abs(d.y) * (tool == Tool.CenterRectangle ? 2f : 1f));
                    if (tool == Tool.CenterRectangle) size /= 2f;
                    target = clicks[0] + new Vector2(d.x < 0f ? -size.x : size.x, d.y < 0f ? -size.y : size.y);
                    break;
                }
                case Tool.ThreePointRectangle when clicks.Count == 1:
                case Tool.Circle:
                case Tool.Arc:
                case Tool.Slot when clicks.Count == 1:
                case Tool.Polygon: {
                    var size = v0 ?? 0f;
                    if (tool is Tool.Circle or Tool.Polygon) size /= 2f;
                    target = clicks[0] + Way(p - clicks[0]) * size;
                    break;
                }
                case Tool.ThreePointRectangle:
                case Tool.Slot: {
                    var along = Way(clicks[1] - clicks[0]);
                    var n = new Vector2(-along.y, along.x);
                    var across = (v0 ?? 0f) * (tool == Tool.Slot ? 0.5f : 1f);
                    target = clicks[1] + n * Side(p - clicks[0], n) * across;
                    break;
                }
                default:
                    return snap;
            }
            return new SnapInfo { p = target, point = -1, kind = SnapKind.None };
        }

        /// <summary>Places the step with the typed sizes and puts their dimensions on what it made.</summary>
        private void CommitTyped(Mouse mouse, SnapInfo mouseSnap, Vector2 canvasMouse) {
            typedCommit = false;
            if (!TypedOpen) return;
            if (!TypedValid(out var problem)) {
                Interface.Interface.Say(problem, false);
                return;
            }
            if (typedText.All(t => t.Trim().Length == 0)) {
                CloseTyped();
                return;
            }
            var snap = TypedSnap(mouseSnap);
            var v0 = TypedValue(0);
            var v1 = typedText.Length > 1 ? TypedValue(1) : null;
            switch (tool) {
                case Tool.Line or Tool.Centerline when v0.HasValue: typedDims.Add((DimensionKind.Length, v0.Value, 0)); break;
                case Tool.MidpointLine when v0.HasValue: typedDims.Add((DimensionKind.Length, v0.Value, 0)); break;
                case Tool.Rectangle or Tool.CenterRectangle:
                    if (v0.HasValue) typedDims.Add((DimensionKind.Length, v0.Value, 1));
                    if (v1.HasValue) typedDims.Add((DimensionKind.Length, v1.Value, 2));
                    break;
                case Tool.ThreePointRectangle when v0.HasValue: typedDims.Add((DimensionKind.Length, v0.Value, 0)); break;
                case Tool.Circle when v0.HasValue: typedDims.Add((DimensionKind.Diameter, v0.Value, 0)); break;
                case Tool.Arc when v0.HasValue: typedDims.Add((DimensionKind.Radius, v0.Value, 0)); break;
                case Tool.Slot when v0.HasValue && clicks.Count == 1: typedDims.Add((DimensionKind.Length, v0.Value, 0)); break;
                case Tool.Slot when v0.HasValue: typedDims.Add((DimensionKind.Radius, v0.Value / 2f, 0)); break;
                case Tool.Polygon when v0.HasValue: typedDims.Add((DimensionKind.Diameter, v0.Value, 0)); break;
            }
            var before = sketch.entities.Count;
            CloseTyped();
            if (tool is Tool.Line or Tool.Centerline) TypedLine(mouseSnap, snap.p, v1);
            else {
                typedClick = true;
                try { HandleMouse(mouse, snap, canvasMouse); }
                finally { typedClick = false; }
            }
            if (sketch.entities.Count > before) {
                // The shape is made: its typed sizes become dimensions.
                AddTypedDimensions(sketch.entities.Skip(before).ToList());
                typedDims.Clear();
            }
        }

        // A line of the typed length from the chain's last point (the line tool's own click logic would straighten it).
        private void TypedLine(SnapInfo mouseSnap, Vector2 end, float? angle) {
            var start = sketch.P(chainLast);
            if (Vector2.Distance(start, end) < 1e-4f) return;
            int level;
            if (angle.HasValue) {
                var a = Mathf.Repeat(angle.Value, 180f);
                level = Mathf.Abs(a) < 0.01f || Mathf.Abs(a - 180f) < 0.01f ? 1 : Mathf.Abs(a - 90f) < 0.01f ? 2 : 0;
            }
            else level = Straighten(start, mouseSnap).level;
            Remember();
            var endPoint = sketch.AddPoint(end).id;
            var line = sketch.Add(EntityKind.Line, chainLast, endPoint);
            line.construction = tool == Tool.Centerline;
            if (level == 1) sketch.Relate(RelationKind.Horizontal, line.id);
            else if (level == 2) sketch.Relate(RelationKind.Vertical, line.id);
            if (tool == Tool.Centerline) chainStart = chainLast = -1;
            else chainLast = endPoint;
            Changed();
        }

        private void AddTypedDimensions(List<SketchEntity> made) {
            var used = new HashSet<SketchEntity>();
            var added = 0;
            foreach (var (kind, value, hint) in typedDims) {
                SketchEntity best = null;
                var bestError = 0.003f;
                foreach (var e in made) {
                    if (used.Contains(e)) continue;
                    float measured;
                    if (kind == DimensionKind.Length && e.kind == EntityKind.Line) {
                        var a = sketch.P(e.a);
                        var b = sketch.P(e.b);
                        if (hint == 1 && Mathf.Abs(a.y - b.y) > 1e-3f) continue;
                        if (hint == 2 && Mathf.Abs(a.x - b.x) > 1e-3f) continue;
                        measured = Vector2.Distance(a, b);
                    }
                    else if (kind == DimensionKind.Diameter && e.kind == EntityKind.Circle) measured = e.radius * 2f;
                    else if (kind == DimensionKind.Radius && e.kind == EntityKind.Arc) measured = e.radius;
                    else continue;
                    var error = Mathf.Abs(measured - value);
                    if (error >= bestError) continue;
                    best = e;
                    bestError = error;
                }
                if (best == null) continue;
                used.Add(best);
                sketch.dimensions.Add(new SketchDimension { id = sketch.nextId++, kind = kind, entity = best.id, value = value });
                added++;
            }
            if (added == 0) return;
            SolveQuietly();
            Changed();
        }

        // The box by the mouse: each size (the one being typed lit, with a caret) and the keys.
        private void DrawTyped(Vector2 canvasMouse) {
            if (!TypedOpen) return;
            var parts = new List<string>();
            for (var i = 0; i < typedFields.Length; i++) {
                var text = typedText[i];
                var shown = text.Length > 0 ? text + (typedFields[i] == "Angle" ? "°" : "") : "mouse";
                parts.Add(i == typedField
                    ? "<color=#9CC8FF>" + typedFields[i] + "</color>  <b>" + (text.Length > 0 ? text : "") + "|</b>"
                    : "<color=#8A93A0>" + typedFields[i] + "  " + shown + "</color>");
            }
            var at = canvasMouse + new Vector2(70f, -40f);
            Label(at, string.Join("     ", parts), Color.white, true);
            var keys = (typedFields.Length > 1 ? "Tab: next size · " : "") + "Enter or click: place · Esc: use the mouse";
            Label(at + new Vector2(0f, -26f), keys, new Color(0.75f, 0.78f, 0.82f), true);
        }
    }
}
