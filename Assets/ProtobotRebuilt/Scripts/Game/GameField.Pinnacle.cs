using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.Game {
    // V2 (build 188): RECF's Pinnacle (2026-27, games.recf.org): VEX ended its partnership with the REC Foundation in
    // 2026 and RECF made its own game for V5 robots on VEX's Override field elements: the same perimeter, Loaders, Pins
    // and Cups, the Toggles (RECF calls them Rollers), and Override's Goals in other places. Read from the manual's
    // figures (field frame as Override: +X toward blue, +Y away from the audience):
    // - Goals: red Alliance Goals at (-47.1, ±23.5), blue at (+47.1, ±23.5), neutral Goals at (0, ±47.1), the tall
    //   center Goal at (0, 0) with a yellow/yellow Pin in it.
    // - White tape: a full line just inside each of the tile seams at X = ±23.55 and short lines at Y = ±23.55 between them.
    // - On the tiles: an upright Cup (clear half up) at (0, ±23.5) and (±47.1, 0); against the red and blue walls at
    //   Y = ±35.3, three Cups 3.2" apart, the middle one with a red/blue Pin nested in it (the red wall's with its blue
    //   half up, the blue wall's red up); lying Pins in pairs, yellow ends together, at (±47.1, ±46.8); and on each
    //   diagonal of the center box a colored Pin (blue/yellow above the middle, red/yellow below, its color outward)
    //   end to end with a yellow/yellow Pin.
    // The Override model is laid out that way here (its Goals moved, its pieces copied), before anything reads it.
    public partial class GameField {
        public bool Pinnacle => definition != null && definition.Pinnacle;

        private const float PinnacleLine = 23.55f;   // the tile seams the tape lines run along
        private const float LyingHeight = 1.40f;     // a lying Pin's middle (as the model's)
        private const float CupHeight = 3.24f;       // an upright Cup's middle on the tiles
        private const float NestedHeight = 6.59f;    // a Pin's middle nested in an upright Cup

        /// <summary>The red/blue Loaders' outlines (field frame), for "touching a Loader".</summary>
        public readonly List<(Rect box, bool red)> loaderBoxes = new();

        // Override's Goals that move (where they are -> where Pinnacle has them), and the two neutral Goals it doesn't use.
        private static readonly (Vector2 from, Vector2 to)[] GoalMoves = {
            (new Vector2(-23.5f, -47.1f), new Vector2(-47.1f, 23.5f)),   // a red Alliance Goal
            (new Vector2(23.5f, 47.1f), new Vector2(47.1f, -23.5f)),     // a blue one
            (new Vector2(-23.5f, 47.1f), new Vector2(0f, 47.1f)),        // neutral
            (new Vector2(23.5f, -47.1f), new Vector2(0f, -47.1f)),       // neutral
        };
        private static readonly Vector2[] GoalsRemoved = { new(-47.1f, 23.5f), new(47.1f, -23.5f) };

        private void ArrangePinnacle() {
            foreach (var root in new[] { display, collision }.Distinct()) MoveGoals(root);
            LayOutPinnaclePieces();
            PinnacleTape();
        }

        private void MoveGoals(Transform root) {
            var goals = root.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("276-9250-840") && (t.parent == null || !t.parent.name.StartsWith("276-9250-840"))).ToList();
            Vector2 At(Transform t) => ToField(MeshBounds(t).center);
            foreach (var g in goals)
                if (GoalsRemoved.Any(p => (At(g) - p).magnitude < 3f)) DestroyImmediate(g.gameObject);
            goals.RemoveAll(g => g == null);
            foreach (var (from, to) in GoalMoves) {
                var g = goals.FirstOrDefault(t => (At(t) - from).magnitude < 3f);
                if (g != null) g.position += ToWorld(to) - ToWorld(from);
            }
        }

        // A piece's halves: the way from the piece's middle to each drawn half's middle (in the piece's own space), and its
        // color. (By the meshes: a Cup half's transform points the other way from its mesh.)
        private static List<(Vector3 direction, PieceColor color)> HalvesOf(Transform piece) {
            var renderers = piece.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0) return new List<(Vector3, PieceColor)>();
            var middle = renderers.Select(r => r.bounds.center).Aggregate(Vector3.zero, (a, b) => a + b) / renderers.Length;
            return renderers.Select(r => (piece.InverseTransformDirection(r.bounds.center - middle).normalized, ElementShapes.ColorOf(r))).ToList();
        }

        private void LayOutPinnaclePieces() {
            var pieces = display.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name.StartsWith("276-9250-80x") || t.name.StartsWith("276-9250-81x")).ToList();
            bool OnField(Transform t) {
                var p = ToField(MeshBounds(t).center);
                return Mathf.Abs(p.x) <= Half + 0.3f && Mathf.Abs(p.y) <= Half + 0.3f;
            }
            var onField = pieces.Where(OnField).ToList();
            Transform Pin(string colors) => pieces.FirstOrDefault(t => t.name.StartsWith("276-9250-80x_" + colors));
            // templates: a lying red/yellow Pin (for how a Pin lies), a Cup, and one Pin of each kind (for its look)
            var lying = onField.FirstOrDefault(t => t.name.StartsWith("276-9250-80x_Red-Neutral") && Mathf.Abs(HeightOf(t.position) - LyingHeight) < 0.3f);
            var cupUp = onField.FirstOrDefault(t => t.name.StartsWith("276-9250-81x"));
            var center = onField.FirstOrDefault(t => t.name.StartsWith("276-9250-80x_Neutral-Neutral") && ToField(t.position).magnitude < 1f);
            if (lying == null || cupUp == null) {
                Debug.LogWarning("V2: Pinnacle: the Override model has no lying Pin or upright Cup to copy");
                return;
            }
            // a Cup standing on its opaque half, the clear half up
            var clear = HalvesOf(cupUp).FirstOrDefault(h => h.color == PieceColor.Clear).direction;
            var cupTurn = clear == Vector3.zero ? cupUp.rotation : Quaternion.FromToRotation(cupUp.rotation * clear, transform.up) * cupUp.rotation;
            var made = new List<Transform>();
            Transform Copy(Transform template, Vector2 at, float height, Quaternion rotation) {
                var copy = Instantiate(template.gameObject, template.parent).transform;
                copy.name = template.name;   // (the kind is read from the name)
                copy.SetPositionAndRotation(ToWorld(at, height), rotation);
                made.Add(copy);
                return copy;
            }
            // A Pin standing in a Cup, its `up` color on top.
            void Nested(string colors, PieceColor up, Vector2 at) {
                var template = Pin(colors);
                if (template == null) return;
                var half = HalvesOf(template).First(h => h.color == up);
                var rotation = Quaternion.FromToRotation(template.rotation * half.direction, transform.up) * template.rotation;
                Copy(template, at, NestedHeight, rotation);
            }
            // A Pin lying on the tiles, the end of color `end` toward `toward` (field frame), as the model's lying Pins lie.
            void Lying(string colors, PieceColor end, Vector2 at, Vector2 toward) {
                var template = Pin(colors);
                if (template == null) return;
                var lyingEnd = HalvesOf(lying).First(h => h.color != PieceColor.Yellow).direction;   // (its colored end)
                var wantEnd = HalvesOf(template).FirstOrDefault(h => h.color == end).direction;
                if (wantEnd == Vector3.zero) wantEnd = HalvesOf(template)[0].direction;
                // the template's `end` half takes the place of the lying Pin's colored half, then the whole turns about up
                var rotation = lying.rotation * Quaternion.FromToRotation(wantEnd, lyingEnd);
                var flat = Vector3.ProjectOnPlane(rotation * wantEnd, transform.up);
                var want = transform.TransformDirection(new Vector3(toward.x, 0f, toward.y));
                rotation = Quaternion.FromToRotation(flat.normalized, want.normalized) * rotation;
                Copy(template, at, LyingHeight, rotation);
            }
            // upright Cups
            foreach (var p in new[] { new Vector2(0f, 23.5f), new Vector2(0f, -23.5f), new Vector2(47.1f, 0f), new Vector2(-47.1f, 0f) })
                Copy(cupUp, p, CupHeight, cupTurn);
            // the wall clusters: three Cups, a red/blue Pin in the middle one (its far Alliance's color up)
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sy in new[] { -1f, 1f }) {
                    var middle = new Vector2(68.63f * sx, 35.3f * sy);
                    foreach (var dy in new[] { -3.15f, 0f, 3.15f }) Copy(cupUp, middle + new Vector2(0f, dy), CupHeight, cupTurn);
                    Nested("Red-Blue", sx < 0 ? PieceColor.Blue : PieceColor.Red, middle);
                }
            // lying pairs, yellow ends together at (±47.1, ±46.8)
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sy in new[] { -1f, 1f }) {
                    var meet = new Vector2(47.1f * sx, 46.8f * sy);
                    // the outer Pin of each pair is red/yellow on the red side, blue/yellow on the blue side; both colored
                    // ends point away from where the yellow ends meet
                    var outerRed = sx < 0f;
                    var outward = new Vector2(0f, sy);
                    Lying(outerRed ? "Red-Neutral" : "Blue-Neutral", outerRed ? PieceColor.Red : PieceColor.Blue, meet + outward * 3.35f, outward);
                    Lying(outerRed ? "Blue-Neutral" : "Red-Neutral", outerRed ? PieceColor.Blue : PieceColor.Red, meet - outward * 3.35f, -outward);
                }
            // the center box's corners: a colored Pin outward, end to end with a yellow/yellow Pin
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sy in new[] { -1f, 1f }) {
                    var diagonal = new Vector2(sx, sy).normalized;
                    var colors = sy > 0 ? "Blue-Neutral" : "Red-Neutral";
                    Lying(colors, sy > 0 ? PieceColor.Blue : PieceColor.Red, new Vector2(25.8f * sx, 25.8f * sy), diagonal);
                    Lying("Neutral-Neutral", PieceColor.Yellow, new Vector2(21.2f * sx, 21.2f * sy), diagonal);
                }
            // Override's own pieces on the field go (the center Goal's Pin stays)
            foreach (var t in onField)
                if (t != center && !made.Contains(t)) DestroyImmediate(t.gameObject);
        }

        // Override's tape (its X, Midfield diamond and Loader zones) off; Pinnacle's white lines on.
        private void PinnacleTape() {
            foreach (var t in display.GetComponentsInChildren<Transform>(true))
                if (t.name.ToLower().Contains("tape")) t.gameObject.SetActive(false);
            var white = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Pinnacle Tape" };
            white.color = new Color(0.42f, 0.42f, 0.42f);   // (the app's lighting shows a color about twice its value)
            if (white.HasProperty("_Smoothness")) white.SetFloat("_Smoothness", 0.15f);
            var lines = new GameObject("Pinnacle Tape").transform;
            lines.SetParent(display, true);
            void Strip(Vector2 a, Vector2 b) {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(strip.GetComponent<Collider>());
                strip.name = "Tape line";
                strip.transform.SetParent(lines, false);
                strip.transform.position = ToWorld((a + b) / 2f, 0.01f);
                var along = b - a;
                strip.transform.rotation = transform.rotation * Quaternion.LookRotation(new Vector3(along.x, 0f, along.y));
                strip.transform.localScale = new Vector3(TapeWidth, 0.02f, along.magnitude);
                strip.GetComponent<MeshRenderer>().sharedMaterial = white;
            }
            // (VEX's 2" tape on the tile nearer the middle: its outer edge on the seam)
            var inner = PinnacleLine - TapeWidth / 2f;
            Strip(new Vector2(-inner, -Half), new Vector2(-inner, Half));
            Strip(new Vector2(inner, -Half), new Vector2(inner, Half));
            Strip(new Vector2(-inner + TapeWidth / 2f, inner), new Vector2(inner - TapeWidth / 2f, inner));
            Strip(new Vector2(-inner + TapeWidth / 2f, -inner), new Vector2(inner - TapeWidth / 2f, -inner));
        }

        private const float TapeWidth = 2f;

        private void ReadLoaderBoxes() {
            loaderBoxes.Clear();
            foreach (var t in collision.GetComponentsInChildren<Transform>(true)) {
                if (!t.name.StartsWith("276-9250-830")) continue;
                if (t.parent != null && t.parent.name.StartsWith("276-9250-830")) continue;
                var b = MeshBounds(t);
                var a = ToField(b.min);
                var c = ToField(b.max);
                var box = Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
                loaderBoxes.Add((box, box.center.x < 0f));
            }
            // a hidden box round each, 1/2" bigger every way and 20" up, for "touching a Loader" in a run: the setup checks
            // the robot's box against the drawn Loader, but a robot's parts sit up to ~0.3" inside its box (a back that
            // isn't flat), and the drawn Loader reaches 0.6" past its collision shapes
            loaderZones.Clear();
            var across = (ToWorld(new Vector2(0f, 1f)) - ToWorld(Vector2.zero)).normalized;
            foreach (var (box, red) in loaderBoxes) {
                var zone = new GameObject("Loader zone") { layer = 2, hideFlags = HideFlags.HideInHierarchy };
                zone.transform.SetParent(transform, true);
                zone.transform.SetPositionAndRotation(ToWorld(box.center, 10f), Quaternion.LookRotation(across, transform.up));
                var c = zone.AddComponent<BoxCollider>();
                c.isTrigger = true;
                c.size = new Vector3(box.width + 1f, 20f, box.height + 1f);
                loaderZones.Add((c, red));
            }
        }

        private readonly List<(BoxCollider zone, bool red)> loaderZones = new();

        /// <summary>The red or blue Loaders' zones (hidden trigger boxes the size of the drawn Loaders, 1/2" bigger).</summary>
        public List<BoxCollider> LoaderZones(bool red) => loaderZones.Where(z => z.zone != null && z.red == red).Select(z => z.zone).ToList();

    }
}
