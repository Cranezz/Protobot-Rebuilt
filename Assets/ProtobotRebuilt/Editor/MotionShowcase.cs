using System.Collections.Generic;
using System.Linq;
using Protobot.Motion;
using UnityEngine;

namespace Protobot.EditorTools {
    // V2 (build 133, the user's ask: "one big save to test all of the motion parts, every part in at least one mechanism"):
    // builds Sample Builds/Motion Parts Test.pbb in Play mode (Tools/AgentTesting/cs/t_showcase.cs: Build, wait ~45 s for
    // the screws to connect, Finish, then save). Every part of the parts list's Motion section is in a station: a motor
    // (named after the station) turns a shaft with the parts on it, gear pairs and sprocket chains, the advanced gear kit
    // (bevels, worm, rack, lead screws, cam and follower), a differential, a PTO, slip gears, a universal joint aimed 30°,
    // the claw with its hardware, a hinge, rubber bands of every kind, slides with every truck, a winch with a ratchet.
    // Rows (inches): z = 0 chains/gears/couplings, z = 20.. axles (wheels, collars, bearings), z = 52 the gear kit and
    // joints, z = 72 bands, slides, winches. Stations float where a real robot would have a frame: the save is for build
    // mode (run a motor: click it, hold E/Q; drag a shaft with the Transform tool); the plate stations also simulate.
    public static class MotionShowcase {
        private static readonly Vector3 Up = Vector3.up, X = Vector3.right, Z = Vector3.forward;
        private const float Half = 0.023f;   // a plate's half thickness
        public static readonly Dictionary<string, GameObject> Motors = new();
        private static readonly Dictionary<string, GameObject> P = new();
        private static readonly Dictionary<string, GameObject> diffParts = new(), ptoParts = new(), slipParts = new();
        private static readonly List<(List<GameObject> sprockets, string style, int[] inside)> chains = new();
        private static readonly System.Text.StringBuilder log = new();

        private static GameObject Make(string id, Vector3 at, Quaternion turn) {
            var part = MotionTestRig.Make(id, at, turn);
            if (part == null) log.AppendLine("could not make " + id);
            return part;
        }

        /// <summary>A part id with the type's first sizes where none are given.</summary>
        public static string IdOf(string typeId, string p1 = null, string p2 = null) {
            var type = PartsManager.GetPartType(typeId);
            var gen = type != null ? type.GetComponent<PartGenerator>() : null;
            if (gen == null) return typeId;
            if (!gen.UsesParams) return typeId;
            p1 ??= gen.GetParam1Options().FirstOrDefault() ?? gen.param1.value;
            if (!gen.UsesTwoParams) return typeId + "-" + p1;
            var old = gen.param1.value;
            gen.param1.value = p1;
            p2 ??= gen.GetParam2Options().FirstOrDefault() ?? gen.param2.value;
            gen.param1.value = old;
            return typeId + "-" + p1 + "-" + p2;
        }

        private static Bounds BoundsOf(GameObject part) {
            var renderers = part.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(part.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        // A part's middle hole (the one nearest its middle): its centre and axis, world.
        private static (Vector3 center, Vector3 axis) Middle(GameObject part) {
            Physics.SyncTransforms();
            var b = BoundsOf(part);
            HoleCollider best = null;
            var most = float.MaxValue;
            foreach (var hole in part.GetComponentsInChildren<HoleCollider>(true)) {
                var d = (hole.transform.position - b.center).sqrMagnitude;
                if (d < most) {
                    most = d;
                    best = hole;
                }
            }
            if (best != null) return (best.transform.position, best.transform.forward);
            var s = GearKit.Measure(part);
            return (part.transform.TransformPoint(s.center), part.transform.TransformDirection(s.axis).normalized);
        }

        /// <summary>A part on an axle through <paramref name="point"/> along <paramref name="axis"/>, its middle hole there.</summary>
        private static GameObject OnAxis(string id, Vector3 point, Vector3 axis) {
            var part = Make(id, point, Quaternion.identity);
            if (part == null) return null;
            var (_, a) = Middle(part);
            part.transform.rotation = Quaternion.FromToRotation(a, axis) * part.transform.rotation;
            var (c, _) = Middle(part);
            part.transform.position += point - c;
            Physics.SyncTransforms();
            return part;
        }

        /// <summary>A part on an upright axle through (x, z), its bottom at <paramref name="bottom"/>. Returns its top.</summary>
        private static float StandOn(string id, Vector3 axle, float bottom, out GameObject part) {
            part = OnAxis(id, new Vector3(axle.x, bottom + 1f, axle.z), Up);
            if (part == null) return bottom;
            var b = BoundsOf(part);
            part.transform.position += Up * (bottom - b.min.y);
            Physics.SyncTransforms();
            return BoundsOf(part).max.y;
        }

        private static GameObject FlatPlate(string id, Vector3 at) => Make(id, at, Quaternion.LookRotation(Up, Z));

        // A motor under a flat plate's hole, its shaft up through it, two screws into it from above.
        private static GameObject MotorUnder(Vector3 hole, string name, string kind = "11W") {
            var motor = MotionTestRig.Motor(hole - Up * Half, Up, Z, kind);
            foreach (var dz in new[] { 0.5f, 1.0f }) MotionTestRig.Screw(hole + new Vector3(0f, Half, dz), Up);
            Motors[name] = motor;
            return motor;
        }

        private static GameObject Shaft(string kind, Vector3 bottom, Vector3 axis, float length) {
            var len = Mathf.Max(1, Mathf.CeilToInt(length));
            return Make("SHFT-" + kind + "-" + len, bottom + axis * (len / 2f), Quaternion.LookRotation(axis));
        }

        /// <summary>An axle station: a 5 x 5 plate, a motor under its middle hole, a shaft up through it (from 0.8" down
        /// in the motor to past the last part) and the parts stacked on it from the plate up, 0.05" apart.</summary>
        private static void Axle(Vector3 at, string name, string shaftKind, params string[] parts) {
            FlatPlate("PLTE-5-5", at);
            MotorUnder(at, name);
            var y = at.y + Half + 0.01f;
            foreach (var id in parts) {
                y = StandOn(id, at, y, out var part) + 0.05f;
                if (part != null) P[name + "/" + id] = part;
            }
            Shaft(shaftKind, at - Up * 0.8f, Up, y - (at.y - 0.8f) + 0.2f);
        }

        private static string Wheel(string type, string size) => type + "-" + size;

        public static string Build(Vector3 origin) {
            log.Clear();
            Motors.Clear();
            P.Clear();
            chains.Clear();
            void Station(string what, System.Action make) {
                try { make(); }
                catch (System.Exception e) { log.AppendLine(what + " failed: " + e.Message + " " + e.StackTrace.Split('\n').FirstOrDefault()); }
            }

            // ---- row 0: chains, gear pairs, couplings
            Station("sprocket plate", () => {
                var plate = MotionTestRig.SprocketPlate(origin);
                foreach (var kv in plate.OrderBy(k => k.Key)) chains.Add((kv.Value.sprockets, "chain", kv.Value.inside));
                Motors["Chains (sprocket plate)"] = Object.FindObjectsByType<MotorDrive>(FindObjectsSortMode.None)
                    .Select(m => m.gameObject).OrderBy(m => (m.transform.position - (origin + new Vector3(-5f, 0f, -5f))).sqrMagnitude).First();
            });
            Station("tread", () => {
                var at = origin + new Vector3(16f, 0f, -3f);
                var parts = MotionTestRig.Sprockets(at, new[] { "VXSPROCKETS-9P 15T Drive Wheel", "SPKT-High Strength-18T" }, new[] { new Vector2(-2f, 0f), new Vector2(2f, 0f) });
                chains.Add((MotionTestRig.SprocketsOf(parts), "tread", new int[0]));
                Motors["Tank tread"] = parts.First(p => p.GetComponent<MotorDrive>() != null);
            });
            Station("6P", () => {
                var at = origin + new Vector3(16f, 0f, 4f);
                var parts = MotionTestRig.Sprockets(at, new[] { "VXSPROCKETS-6P 32T Sprocket", "VXSPROCKETS-6P 8T Sprocket" }, new[] { new Vector2(-1.5f, 0f), new Vector2(2f, 0f) });
                chains.Add((MotionTestRig.SprocketsOf(parts), "chain", new int[0]));
                Motors["6P chain"] = parts.First(p => p.GetComponent<MotorDrive>() != null);
            });
            // Gear pairs, each meshing only with its partner (centres (Ta + Tb)/48" apart: 12+84 and 36+60 are 2" apart),
            // on their own rows 4" apart; the first of each pair on a motor.
            void Pair(Vector3 plate, string name, string kind, string a, string b, Vector2 at, Vector2 bAt) {
                var ha = plate + new Vector3(at.x, 0f, at.y);
                var hb = plate + new Vector3(bAt.x, 0f, bAt.y);
                MotorUnder(ha, name);
                foreach (var (hole, id) in new[] { (ha, a), (hb, b) }) {
                    Shaft(kind, hole - Up * 0.8f, Up, 3f);
                    var gear = OnAxis(id, hole + Up * 0.7f, Up);
                    if (gear != null) P[name + "/" + id] = gear;
                    // a collar on top keeps the free shaft in its plate
                    if (hole == hb) StandOn(kind == "High Strength" ? "CLMP-Clamping-High Strength" : "CLMP-Normal-Normal", hole, hole.y + Half + 0.02f, out _);
                }
            }
            Station("gears 1", () => {
                var g = origin + new Vector3(32f, 0f, 0f);
                FlatPlate("PLTE-25-25", g);
                Pair(g, "Gears 12T-84T", "Normal", "GEAR-Normal-12T", "GEAR-Normal-84T", new Vector2(-5f, -4f), new Vector2(-3f, -4f));
                Pair(g, "Gears 36T-60T", "Normal", "GEAR-Normal-36T", "GEAR-Normal-60T", new Vector2(1f, -4f), new Vector2(3f, -4f));
                Pair(g, "HS gears 12T-84T", "High Strength", "GEAR-High Strength-12T", "GEAR-High Strength-84T", new Vector2(-5f, 0f), new Vector2(-3f, 0f));
                Pair(g, "HS gears 36T-60T", "High Strength", "GEAR-High Strength-36T", "GEAR-High Strength-60T", new Vector2(1f, 0f), new Vector2(3f, 0f));
                Pair(g, "Steel 12T-84T", "Normal", "VXGEARS-Normal 12T Steel Gear", "GEAR-Normal-84T", new Vector2(-5f, 4f), new Vector2(-3f, 4f));
                // 48T + 84T: 2.75" apart: 2.5" along and 1" over (2.69")
                Pair(g, "HS v2 48T-84T", "High Strength", "GEAR-High Strength v2-48T", "GEAR-High Strength v2-84T", new Vector2(1f, 4f), new Vector2(3.5f, 5f));
            });
            Station("gears 2", () => {
                var g = origin + new Vector3(48f, 0f, 0f);
                FlatPlate("PLTE-25-25", g);
                Pair(g, "HS v2 24T-72T", "High Strength", "GEAR-High Strength v2-24T", "GEAR-High Strength v2-72T", new Vector2(-5f, -4f), new Vector2(-3f, -4f));
                Pair(g, "HS v2 36T-60T", "High Strength", "GEAR-High Strength v2-36T", "GEAR-High Strength v2-60T", new Vector2(1f, -4f), new Vector2(3f, -4f));
            });
            Station("differential", () => {
                MotionTestRig.DiffRig(origin + new Vector3(64f, 0f, 0f));
                foreach (var kv in MotionTestRig.CoupleParts) diffParts[kv.Key] = kv.Value;
            });
            Station("pto", () => {
                MotionTestRig.PtoRig(origin + new Vector3(74f, 2f, -2f));
                foreach (var kv in MotionTestRig.CoupleParts) ptoParts[kv.Key] = kv.Value;
            });
            Station("slip gears", () => {
                MotionTestRig.SlipRig(origin + new Vector3(90f, 0f, 0f));
                foreach (var kv in MotionTestRig.CoupleParts) slipParts[kv.Key] = kv.Value;
            });

            // ---- rows 20..: axles, 7" apart, 10 to a row
            var axles = new List<(string name, string shaft, string[] parts)> {
                ("Omni wheels 2-3.25in", "Normal", new[] { "BRNG-Normal", Wheel("OMNI-V2", "2.00in"), Wheel("OMNI-V2", "2.75in"), Wheel("OMNI-V2", "3.25in"), "CLMP-Normal-Normal" }),
                ("Omni wheels 4in, V1", "Normal", new[] { "BRNG-Low Profile", Wheel("OMNI-V2", "4.00in"), Wheel("OMNI-V1", "2.75in"), Wheel("OMNI-V1", "3.25in"), "CLMP-Clamping-Normal" }),
                ("Omni V1 4in, traction", "Normal", new[] { "BRNG-Collar Retainer", Wheel("OMNI-V1", "4.00in"), Wheel("TWHL-V2", "2.75in"), Wheel("TWHL-V2", "3.25in"), "VXSHAFTPARTS-Rubber Shaft Collar" }),
                ("Traction wheels", "Normal", new[] { "BLCK-Normal", Wheel("TWHL-V2", "4.00in"), Wheel("TWHL-V1", "2.75in"), Wheel("TWHL-V1", "3.25in"), "CLMP-Normal-Normal" }),
                ("Traction V1 4-5in", "Normal", new[] { "VXMOTIONPARTS-1 Post Bearing Flat Hex Retainer", Wheel("TWHL-V1", "4.00in"), Wheel("TWHL-V1", "5.00in"), "VXWHEELS-4\" Traction Tire", "CLMP-Normal-Normal" }),
                ("Mecanum wheels", "Normal", new[] { "VXMOTIONPARTS-1 Post Bearing Flat Standoff Retainer", "MECN", "VXWHEELS-2\" Mecanum Wheel (left)", "VXWHEELS-2\" Mecanum Wheel (right)", "CLMP-Normal-Normal" }),
                ("Flex wheels (adapters)", "Normal", new[] { "BRNG-Normal", Wheel("FWHL-With Adapters", "1.625in"), Wheel("FWHL-With Adapters", "2.00in"), Wheel("FWHL-With Adapters", "3.00in"), Wheel("FWHL-With Adapters", "4.00in"), "CLMP-Normal-Normal" }),
                ("Flex wheels (no adapters)", "Normal", new[] { "BRNG-Normal", "VXWHEELS-1/8\" VersaHex Adapter", Wheel("FWHL-No Adapters", "1.625in"), Wheel("FWHL-No Adapters", "2.00in"), Wheel("FWHL-No Adapters", "3.00in"), Wheel("FWHL-No Adapters", "4.00in"), "CLMP-Normal-Normal" }),
                ("Flex 1.625in by hardness", "Normal", new[] { "BRNG-Normal", "VXWHEELS-1.625\" Flex Wheel, 30A, 1/2\" wide", "VXWHEELS-1.625\" Flex Wheel, 40A, 1/2\" wide", "VXWHEELS-1.625\" Flex Wheel, 60A, 1/2\" wide", "CLMP-Normal-Normal" }),
                ("Flex 2in by hardness", "Normal", new[] { "BRNG-Normal", "VXWHEELS-2\" Flex Wheel, 30A, 1/2\" wide", "VXWHEELS-2\" Flex Wheel, 40A, 1/2\" wide", "VXWHEELS-2\" Flex Wheel, 60A, 1/2\" wide", "CLMP-Normal-Normal" }),
                ("Flex 3in by hardness", "Normal", new[] { "BRNG-Normal", "VXWHEELS-3\" Flex Wheel, 30A, 1.00\" wide", "VXWHEELS-3\" Flex Wheel, 40A, 1.00\" wide", "VXWHEELS-3\" Flex Wheel, 60A, 1.00\" wide", "CLMP-Normal-Normal" }),
                ("Flex 4in by hardness", "Normal", new[] { "BRNG-Normal", "VXWHEELS-4\" Flex Wheel, 30A, 1.00\" wide", "VXWHEELS-4\" Flex Wheel, 40A, 1.00\" wide", "VXWHEELS-4\" Flex Wheel, 60A, 1.00\" wide", "CLMP-Normal-Normal" }),
                ("Intake roller, VersaHub", "Normal", new[] { "BRNG-Normal", "VXWHEELS-Intake Roller", "VXWHEELS-1/4\" VersaHex Adapter", "VXWHEELS-VersaHub", "CLMP-Normal-Normal" }),
                ("Bogie wheels, 6 wheel leg", "Normal", new[] { "BRNG-Normal", "VXWHEELS-Bogie Wheel Single", "VXWHEELS-Bogie Wheel Double", "VXWHEELS-6 Wheel Leg", "CLMP-Normal-Normal" }),
                ("Flywheel", "Normal", new[] { "BRNG-Normal", "VXMOTIONPARTS-V5 Flywheel Weight", "LKBR-Metal", "LKBR-Plastic", "CLMP-Normal-Normal" }),
                ("HS shaft parts", "High Strength", new[] { "BRNG-High Strength", "VXHIGHSTRENGTHSH-1/8\" HS Bushing", "VXHIGHSTRENGTHSH-HS Lock Bar (3 hole)", "VXHIGHSTRENGTHSH-HS Lock Bar (5 hole)", "VXHIGHSTRENGTHSH-HS Lock Bar (7 hole)", "VXHIGHSTRENGTHSH-5/16\" HS Bushing", "CLMP-Clamping-High Strength" }),
                ("HS block bearing", "High Strength", new[] { "BLCK-High Strength", "GEAR-High Strength-36T", "CLMP-Clamping-Low Profile HS" }),
                ("Ball bearings", "Normal", new[] { "VXBALLBEARINGS-Ball Bearing Housing", "VXBALLBEARINGS-Ball Bearing", "VXBALLBEARINGS-Ball Bearing Circle Insert", "VXBALLBEARINGS-Ball Bearing Square Insert", "GEAR-Normal-60T", "CLMP-Normal-Normal" }),
                ("Pulley, ratchet", "Normal", new[] { "BRNG-Normal", "VXMOTIONPARTS-Pulley", "VXADVANCEDGEARS-Ratchet Gear", "CLMP-Normal-Normal" }),
            };
            for (var i = 0; i < axles.Count; i++) {
                var (name, shaft, parts) = axles[i];
                var at = origin + new Vector3((i % 10) * 7f, 0f, 20f + (i / 10) * 9f);
                Station(name, () => Axle(at, name, shaft, parts));
            }
            Station("capped shaft", () => {
                var at = origin + new Vector3(70f, 0f, 29f);
                FlatPlate("PLTE-5-5", at);
                MotorUnder(at, "Capped shaft");
                // upright (its mesh's longest side), its cap on top, its bottom 0.8" down in the motor
                var shaft = Make("VXSHAFTPARTS-6\" Capped Shaft", at, Quaternion.identity);
                if (shaft != null) {
                    var mb = shaft.GetComponent<MeshFilter>().sharedMesh.bounds;
                    var sz = mb.size;
                    var along = sz.x >= sz.y && sz.x >= sz.z ? Vector3.right : sz.y >= sz.z ? Vector3.up : Vector3.forward;
                    // the cap end: the end whose points reach farthest from the axis
                    var verts = shaft.GetComponent<MeshFilter>().sharedMesh.vertices;
                    float Reach(float sign) => verts.Where(v => Vector3.Dot(v - mb.center, along) * sign > Vector3.Dot(mb.extents, along) * 0.9f)
                        .Select(v => Vector3.ProjectOnPlane(v - mb.center, along).magnitude).DefaultIfEmpty(0f).Max();
                    var capWay = Reach(1f) >= Reach(-1f) ? along : -along;
                    shaft.transform.rotation = Quaternion.FromToRotation(capWay, Up);
                    Physics.SyncTransforms();
                    var b = BoundsOf(shaft);
                    var mid = shaft.transform.TransformPoint(mb.center);
                    shaft.transform.position += new Vector3(at.x - mid.x, at.y - 0.8f - b.min.y, at.z - mid.z);
                    Physics.SyncTransforms();
                }
                StandOn("BRNG-Normal", at, at.y + Half + 0.01f, out _);
                StandOn("GEAR-Normal-36T", at, at.y + 1.5f, out _);
            });

            // ---- row 52: the advanced gear kit and joints
            var k = origin + new Vector3(0f, 6f, 52f);
            Station("bevels VX", () => Bevels(k, "VXADVANCEDGEARS-12T Bevel Gear", "VXADVANCEDGEARS-36T Bevel Gear", "Bevel 12T-36T"));
            Station("bevels VX 24", () => Bevels(k + X * 8f, "VXADVANCEDGEARS-24T Bevel Gear", "VXADVANCEDGEARS-24T Bevel Gear", "Bevel 24T-24T"));
            Station("bevels MCMS", () => Bevels(k + X * 16f, "MCMS-Bevel Gear-16T", "MCMS-Bevel Gear-32T", "Bevel 16T-32T"));
            Station("worm", () => Worm(k + X * 24f));
            Station("rack", () => Rack(k + X * 32f));
            Station("lead screws", () => LeadScrews(k + X * 40f));
            Station("cam", () => Cam(k + X * 50f));
            Station("universal joint", () => Joint(k + X * 58f));
            Station("claw", () => Claw(origin + new Vector3(68f, 3f, 52f)));
            Station("hinge", () => Hinge(origin + new Vector3(80f, 1f, 52f)));

            // ---- row 72: bands, slides, winch
            Station("bands", () => BandPosts(origin + new Vector3(0f, 0f, 74f)));
            Station("slides", () => Slides(origin + new Vector3(16f, 1f, 72f)));
            Station("winch", () => {
                MotionTestRig.WinchRig(origin + new Vector3(40f, 2f, 74f), -1, true);
            });
            Station("winch drum", () => {
                var at = origin + new Vector3(56f, 0f, 74f);
                Axle(at, "Winch drum", "Normal", "BRNG-Normal", "VXADVANCEDGEARS-Ratchet Gear", "VXADVANCEDGEARS-Winch Drum", "CLMP-Normal-Normal");
                // the pawl beside the ratchet on a screw up through the plate
                if (P.TryGetValue("Winch drum/VXADVANCEDGEARS-Ratchet Gear", out var ratchet)) {
                    var r = GearKit.Measure(ratchet).radius;
                    var pivot = at + new Vector3(1f, 0f, 1.5f);
                    var pawl = Make("VXADVANCEDGEARS-Winch Pawl", pivot + Up * 0.5f, Quaternion.identity);
                    if (pawl != null) {
                        var (_, a) = Middle(pawl);
                        pawl.transform.rotation = Quaternion.FromToRotation(a, Up) * pawl.transform.rotation;
                        Physics.SyncTransforms();
                        var pb = BoundsOf(pawl);
                        var gy = BoundsOf(ratchet).center.y;
                        pawl.transform.position += new Vector3(0f, gy - pb.center.y, 0f);
                        P["pawl"] = pawl;
                    }
                    P["drum post"] = MotionTestRig.Stand("SNDF-2.00in", at + new Vector3(-2f, Half, 1.5f));
                    MotionTestRig.Screw(at + new Vector3(-2f, -Half, 1.5f), -Up, "3/8in");
                    log.AppendLine("ratchet radius " + r.ToString("0.00"));
                }
            });
            return log.ToString();
        }

        // ------------------------------------------------------------------ the gear kit

        // A gear's teeth side: the way along its axis from its rim (biggest radius) toward the rest of its teeth.
        private static Vector3 ApexSide(GameObject gear, Vector3 center, Vector3 axis) {
            var mesh = gear.GetComponentInChildren<MeshFilter>()?.sharedMesh;
            if (mesh == null) return axis;
            var t = gear.GetComponentInChildren<MeshFilter>().transform;
            var pts = mesh.vertices.Select(v => t.TransformPoint(v) - center).ToList();
            float R(Vector3 p) => (p - axis * Vector3.Dot(p, axis)).magnitude;
            var max = pts.Max(R);
            var rim = pts.Where(p => R(p) > 0.95f * max).Select(p => Vector3.Dot(p, axis)).DefaultIfEmpty(0f).Average();
            var teeth = pts.Where(p => R(p) > 0.5f * max).Select(p => Vector3.Dot(p, axis)).DefaultIfEmpty(0f).Average();
            return teeth >= rim ? axis : -axis;
        }

        // Two bevel gears whose axles meet at `apex` (one upright on a motor, one along X), each its partner's radius from it.
        private static void Bevels(Vector3 apex, string a, string b, string name) {
            var ga = OnAxis(a, apex, Up);
            var gb = OnAxis(b, apex, X);
            if (ga == null || gb == null) return;
            var ra = GearKit.Measure(ga).radius;
            var rb = GearKit.Measure(gb).radius;
            // gear A below the apex (teeth up toward it), gear B on -X (teeth toward +X)
            void Put(GameObject g, Vector3 axis, Vector3 from, float d) {
                var (c, ax) = Middle(g);
                if (Vector3.Dot(ApexSide(g, c, ax), from) < 0f) g.transform.rotation = Quaternion.AngleAxis(180f, Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? X : Up)) * g.transform.rotation;
                (c, _) = Middle(g);
                g.transform.position += apex - from * d - c;
                Physics.SyncTransforms();
            }
            Put(ga, Up, Up, rb);
            Put(gb, X, X, ra);
            var ca = Middle(ga).center;
            var cb = Middle(gb).center;
            Shaft("Normal", ca - Up * 2.3f, Up, 3f);
            Motors[name] = MotionTestRig.Motor(ca - Up * 1.5f, Up, Z);
            Shaft("Normal", cb - X * 2f, X, 3f);
            P[name + " A"] = ga;
            P[name + " B"] = gb;
        }

        private static void Worm(Vector3 at) {
            // the worm on an upright shaft from a motor, the hand crank on its top; the wheel on a shaft along Z beside it
            var worm = OnAxis("MCMS-Worm and Wheel-Worm", at, Up);
            var wheel = OnAxis("MCMS-Worm and Wheel-Gear", at, Z);
            if (worm == null || wheel == null) return;
            var rw = GearKit.Measure(wheel).radius;
            var rv = GearKit.Measure(worm).radius;
            var d = rw + rv * 0.45f;
            wheel.transform.position += X * d;
            Physics.SyncTransforms();
            var top = BoundsOf(worm).max.y;
            Shaft("Normal", at - Up * 2.3f, Up, top - (at.y - 2.3f) + 0.6f);
            Motors["Worm and wheel"] = MotionTestRig.Motor(at - Up * 1.5f, Up, Z);
            OnAxis("MCMS-Hand Crank", new Vector3(at.x, top + 0.3f, at.z), Up);
            Shaft("Normal", wheel.transform.position + X * 0f - Z * 1.5f + (Middle(wheel).center - wheel.transform.position), Z, 3f);
            log.AppendLine("worm d " + d.ToString("0.00") + " (wheel r " + rw.ToString("0.00") + " worm r " + rv.ToString("0.00") + ")");
        }

        private static void Rack(Vector3 at) {
            var rack = Make(IdOf("MCMS", "Rack"), at, Quaternion.identity);
            if (rack == null) return;
            var mf = rack.GetComponent<MeshFilter>();
            var rb = mf.sharedMesh.bounds;
            var rackTop = rack.transform.TransformPoint(rb.center + Vector3.up * rb.extents.y);
            var gearAt = new Vector3(rack.transform.TransformPoint(rb.center).x, rackTop.y + 12f / 48f - 1f / 24f, rack.transform.TransformPoint(rb.center).z);
            OnAxis("GEAR-Normal-12T", gearAt, Z);
            Shaft("Normal", gearAt - Z * 2.2f, Z, 3f);
            Motors["Rack and pinion"] = MotionTestRig.Motor(gearAt - Z * 1.4f, Z, Up);
            P["rack"] = rack;
        }

        private static void LeadScrews(Vector3 at) {
            // VEX's lead screw segment on a motor, the gear kit's worm nut on it
            var screw = OnAxis("VXADVANCEDGEARS-Lead Screw Segment", at, Up);
            if (screw != null) {
                var b = BoundsOf(screw);
                Shaft("Normal", at - Up * 2.3f, Up, b.max.y - (at.y - 2.3f) + 0.3f);
                Motors["Lead screw"] = MotionTestRig.Motor(at - Up * 1.5f, Up, Z);
                var nut = Make("MCMS-Screw Kit-Worm Nut", at, Quaternion.identity);
                if (nut != null) {
                    var ns = GearKit.Measure(nut);
                    var rot = Quaternion.FromToRotation(ns.longAxis, Up);
                    nut.transform.SetPositionAndRotation(new Vector3(at.x, BoundsOf(screw).center.y, at.z) - rot * nut.GetComponent<MeshFilter>().sharedMesh.bounds.center, rot);
                }
            }
            // the gear kit's own lead screw (its "worm gear") with its bracket
            var at2 = at + X * 4f;
            var kitScrew = OnAxis("MCMS-Screw Kit-Worm Gear", at2, Up);
            if (kitScrew != null) {
                var b = BoundsOf(kitScrew);
                Shaft("Normal", at2 - Up * 2.3f, Up, b.max.y - (at2.y - 2.3f) + 0.3f);
                Motors["Kit lead screw"] = MotionTestRig.Motor(at2 - Up * 1.5f, Up, Z);
                var nut = Make("MCMS-Screw Kit-Worm Nut", at2, Quaternion.identity);
                if (nut != null) {
                    var ns = GearKit.Measure(nut);
                    var rot = Quaternion.FromToRotation(ns.longAxis, Up);
                    nut.transform.SetPositionAndRotation(new Vector3(at2.x, BoundsOf(kitScrew).center.y, at2.z) - rot * nut.GetComponent<MeshFilter>().sharedMesh.bounds.center, rot);
                }
                Make("MCMS-Screw Kit-Bracket", at2 + new Vector3(1.5f, -1f, 0f), Quaternion.identity);
            }
        }

        private static void Cam(Vector3 c) {
            Shaft("Normal", c - Z * 1.5f, Z, 3f);
            var cam = OnAxis("MCMS-Drop Off Cam", c, Z);
            if (cam == null) return;
            Motors["Cam and follower"] = MotionTestRig.Motor(c - Z * 0.7f, Z, Up);
            var maxR = 0f;
            var mf = cam.GetComponent<MeshFilter>();
            foreach (var v in mf.sharedMesh.vertices) {
                var w = cam.transform.TransformPoint(v) - c;
                w.z = 0f;
                maxR = Mathf.Max(maxR, w.magnitude);
            }
            var bracket = Make("VXADVANCEDGEARS-Cam Follower Mounting Bracket", c, Quaternion.LookRotation(Up, -Z));
            if (bracket == null) return;
            FollowerPlaceDisplacement.Window(bracket, out var sc, out _);
            bracket.transform.position += c + Up * (maxR + 1.2f) - sc;
            Physics.SyncTransforms();
            var follower = Make("MCMS-Cam Follower", c + Up * 6f, Quaternion.identity);
            if (follower == null) return;
            if (FollowerPlaceDisplacement.Seat(follower.GetComponent<MeshFilter>().sharedMesh, bracket, Quaternion.identity, c, out var p, out var q))
                follower.transform.SetPositionAndRotation(p, q);
            else log.AppendLine("cam follower: no seat");
            P["cam"] = cam;
        }

        private static void Joint(Vector3 at) {
            var uj = Make("VXADVANCEDGEARS-Universal Joint", at, Quaternion.identity);
            if (uj == null) return;
            var joint = uj.GetComponent<UniversalJoint>();
            P["universal joint"] = uj;
            Physics.SyncTransforms();
            var holes = uj.GetComponentsInChildren<HoleCollider>(true);
            if (holes.Length < 2) {
                log.AppendLine("universal joint: " + holes.Length + " holes");
                return;
            }
            // turn it so its first yoke's hole is upright, opening down
            var cross = BoundsOf(uj).center;
            var h0 = holes[0].transform;
            var outward = Vector3.Dot(h0.position - cross, h0.forward) >= 0f ? h0.forward : -h0.forward;
            uj.transform.rotation = Quaternion.FromToRotation(outward, -Up) * uj.transform.rotation;
            Physics.SyncTransforms();
            // each yoke's shaft: its end at the hole's inner end, out of the yoke (as ShaftPlaceDisplacement)
            GameObject ShaftIn(HoleCollider hole, int length) {
                var c = joint != null ? joint.Cross : BoundsOf(uj).center;
                var axis = hole.transform.forward.normalized;
                var depth = hole.transform.lossyScale.z;
                var a = hole.transform.position + axis * (depth / 2f);
                var b = hole.transform.position - axis * (depth / 2f);
                var inner = (a - c).sqrMagnitude < (b - c).sqrMagnitude ? a : b;
                var dir = (hole.transform.position - inner).normalized;
                return Make("SHFT-Normal-" + length, inner + dir * (length / 2f), Quaternion.LookRotation(dir, hole.transform.up));
            }
            var near = ShaftIn(holes[0], 3);
            var bottom = BoundsOf(near).min.y;
            Motors["Universal joint"] = MotionTestRig.Motor(new Vector3(holes[0].transform.position.x, bottom + 0.8f, holes[0].transform.position.z), Up, Z);
            P["uj far hole"] = holes[1].gameObject;
        }

        private static void Claw(Vector3 at) {
            var claw = Make("VXMOTIONPARTS-V5 Claw", at, Quaternion.Euler(0f, 180f, 0f));
            if (claw == null) return;
            P["claw"] = claw;
            var top = claw.transform.TransformPoint(new Vector3(-0.75f, 0.62f, 1.0f));
            Motors["Claw"] = MotionTestRig.Motor(top, Vector3.down, claw.transform.TransformDirection(Vector3.right));
            foreach (var x in new[] { -0.25f, 0.25f }) MotionTestRig.Bolt(claw.transform.TransformPoint(new Vector3(x, -0.62f, 1.0f)), Vector3.up);
        }

        private static void Hinge(Vector3 at) {
            var hinge = Make("VXHINGES-5 Hole Hinge (bottom)", at, Quaternion.identity);
            if (hinge == null) return;
            P["hinge"] = hinge;
            Make("RBMP", at + new Vector3(0f, 0f, 4f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ bands, slides

        private static readonly List<(GameObject a, GameObject b, string kind)> bandPosts = new();

        private static void BandPosts(Vector3 at) {
            bandPosts.Clear();
            FlatPlate("PLTE-25-25", at);
            var kinds = ElasticKind.All.Select(k => k.key).ToList();
            for (var i = 0; i < kinds.Count; i++) {
                var x = -5.5f + (i % 7) * 1.5f;
                var z = i < 7 ? -4.5f : 1f;
                GameObject Post(float dz) {
                    var hole = at + new Vector3(x, 0f, z + dz);
                    var standoff = MotionTestRig.Stand("SNDF-1.00in", hole + Up * Half);
                    MotionTestRig.Screw(hole - Up * Half, -Up, "3/8in");
                    return standoff;
                }
                bandPosts.Add((Post(0f), Post(kinds[i] == "LT" || kinds[i].EndsWith("117") ? 3.5f : 2f), kinds[i]));
            }
        }

        private static void Bands() {
            var type = PartsManager.GetPartType("BAND");
            if (type == null) return;
            var generator = type.GetComponent<PartGenerator>();
            foreach (var (a, b, kind) in bandPosts) {
                if (a == null || b == null) continue;
                BandPost PostOf(GameObject part) {
                    var bounds = BoundsOf(part);
                    return new BandPost { part = part, local = part.transform.InverseTransformPoint(bounds.center), axisLocal = part.transform.InverseTransformDirection(Up), radius = 0.13f, what = "standoff" };
                }
                var old = generator.param1.value;
                generator.param1.value = kind;
                var obj = generator.Generate(a.transform.position, Quaternion.identity);
                generator.param1.value = old;
                if (obj == null) {
                    log.AppendLine("band " + kind + ": not made");
                    continue;
                }
                var band = obj.GetComponent<ElasticBand>();
                if (band != null) band.Set(new List<BandPost> { PostOf(a), PostOf(b) }, 1, 1, 0f, Up);
            }
        }

        private static void Slides(Vector3 at) {
            // VEX's slide: an outer member lying along Z with the acetal truck in it, an inner member beside it with one too
            var turn = Quaternion.LookRotation(Up, X);   // (length along local x -> Z)
            foreach (var (id, dx) in new[] { ("VXSLIDEASSEMBLYP-Outer Slide Member", 0f), ("VXSLIDEASSEMBLYP-Inner Slide Member", 3f) }) {
                var member = Make(id, at + X * dx, turn);
                if (member == null) continue;
                Physics.SyncTransforms();
                var seat = SlideTruck.Seat(member, member.transform.position + member.transform.right * 1.5f);
                Make(SlideTruck.TruckId, seat.translation.Position, seat.rotation.Orientation);
            }
            // the classic linear motion kit: a rail with the inner and outer trunks, the bracket on the inner one
            var rail = Make(IdOf("RAIL"), at + X * 7f, turn);
            if (rail == null) return;
            Physics.SyncTransforms();
            foreach (var (truck, along) in new[] { (SlideTruck.ClassicInner, -1f), (SlideTruck.ClassicOuter, 2f) }) {
                var seat = SlideTruck.Seat(rail, rail.transform.position + rail.transform.right * along, false, truck);
                var t = Make(truck, seat.translation.Position, seat.rotation.Orientation);
                if (truck == SlideTruck.ClassicInner && t != null) Make("LMTK-Linear Slide Bracket", t.transform.position + Up * 0.6f, t.transform.rotation);
            }
        }

        // ------------------------------------------------------------------ after the screws connect

        public static string Finish() {
            log.Clear();
            void Step(string what, System.Action act) {
                try { act(); }
                catch (System.Exception e) { log.AppendLine(what + " failed: " + e.Message + " " + e.StackTrace.Split('\n').FirstOrDefault()); }
            }
            // the winch first: it clears every string and band
            Step("winch", () => log.Append(MotionTestRig.FinishWinchRig(0.5f)));
            Step("couplings", () => {
                foreach (var key in new[] { "back", "fixed" })
                    if (ptoParts.TryGetValue(key, out var g)) Dynamics.SetToken(g, "ground", "1");
                foreach (var (dict, prefix) in new[] { (diffParts, "Differential "), (ptoParts, "PTO "), (slipParts, "Slip gears ") })
                    foreach (var kv in dict)
                        if (kv.Value != null && kv.Value.GetComponent<MotorDrive>() != null) Motors[prefix + kv.Key] = kv.Value;
            });
            Step("chains", () => {
                foreach (var (sprockets, style, inside) in chains) {
                    var chain = MotionTestRig.Chain(sprockets, style, inside);
                    if (chain == null) log.AppendLine("chain round " + string.Join(",", sprockets.Select(s => s.name)) + ": not made");
                }
            });
            Step("claw", () => {
                if (P.TryGetValue("claw", out var claw) && claw.TryGetComponent(out ClawMotion motion)) ClawHardware.Add(motion);
            });
            Step("bands", Bands);
            Step("drum string", () => {
                if (!P.TryGetValue("Winch drum/VXADVANCEDGEARS-Winch Drum", out var drum) || !P.TryGetValue("drum post", out var post)) return;
                BandPost PostOn(GameObject part) {
                    var b = BoundsOf(part);
                    var ray = new Ray(new Vector3(b.center.x, b.center.y, b.center.z + 6f), Vector3.back);
                    return StringUi.PostAt(ray, out var found) ? found : null;
                }
                var a = PostOn(post);
                var d = PostOn(drum);
                if (a == null || d == null) {
                    log.AppendLine("drum string: no post");
                    return;
                }
                var nodes = new List<StringNode> { new() { post = a }, new() { post = d } };
                StringUi.MarkSpools(nodes);
                nodes[^1].spool = true;
                var kind = StringKind.Of("VEX");
                var path = StringLine.PathOf(nodes, kind, 2f);
                if (!path.Valid) {
                    log.AppendLine("drum string: " + path.problem);
                    return;
                }
                var generator = PartsManager.GetPartType("STRG").GetComponent<PartGenerator>();
                generator.param1.value = kind.key;
                var obj = generator.Generate(a.Center, Quaternion.identity);
                obj.GetComponent<StringLine>().Set(nodes, path.tight + 0.3f, 2f);
            });
            Step("universal joint", () => {
                if (!P.TryGetValue("universal joint", out var uj) || !uj.TryGetComponent(out UniversalJoint joint)) return;
                if (joint.BeginAim(true)) {
                    joint.AimTo(Quaternion.AngleAxis(30f, Z) * joint.FarOut);
                    joint.EndAim();
                }
                Physics.SyncTransforms();
                if (P.TryGetValue("uj far hole", out var holeObj)) {
                    var hole = holeObj.GetComponent<HoleCollider>();
                    var c = joint.Cross;
                    var axis = hole.transform.forward.normalized;
                    var depth = hole.transform.lossyScale.z;
                    var a = hole.transform.position + axis * (depth / 2f);
                    var b = hole.transform.position - axis * (depth / 2f);
                    var inner = (a - c).sqrMagnitude < (b - c).sqrMagnitude ? a : b;
                    var dir = (hole.transform.position - inner).normalized;
                    Make("SHFT-Normal-3", inner + dir * 1.5f, Quaternion.LookRotation(dir, hole.transform.up));
                }
                log.AppendLine("universal joint bent " + joint.Bend.ToString("0"));
            });
            Step("motors", () => {
                foreach (var kv in Motors) {
                    if (kv.Value == null || !kv.Value.TryGetComponent(out MotorDrive motor)) continue;
                    motor.SetCartridge(kv.Key.StartsWith("Claw") || kv.Key.StartsWith("Winch") ? 100 : 200, false);
                    Controls.SetName(motor.gameObject, kv.Key);
                }
                log.AppendLine(Motors.Count + " motors named");
            });
            return log.ToString();
        }
    }
}
