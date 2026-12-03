using System.Collections.Generic;
using UnityEngine;

namespace Protobot.Motion {
    /// <summary>V2 (the user's ask: the claw spawns as one part with its pad hardware on it as parts of their own that can be
    /// taken off, and its rubber bands as the app's own bands): a V5 Claw placed from the parts list gets, on each finger's
    /// two pad posts, top and bottom, what VEX's kit puts there (measured off its CAD: an 8-32 x 1" screw down through a
    /// 3/4" x 1/4" OD spacer (here a 1/2" and a 1/4" black spacer), a thin washer, the finger and a hex nut in its pocket),
    /// and a #32 rubber band round each finger's top spacers and one round its bottom ones (the grip). They're ordinary
    /// parts screwed into the finger's holes, so they ride on it as it opens (ClawMotion.MoveRiders) and the simulation
    /// counts them as the finger's. One undo step with the claw. A pasted claw brings what was copied with it instead.</summary>
    public static class ClawHardware {
        private static Vector2[] Posts => ClawMotion.PadPosts;   // (mm in the model: |x| across, z along)
        private const float Mm = 1f / 25.4f;
        // Along the post from the claw's middle plane (mm): the screw's head, the spacers' middles, the washer, the nut's face.
        private const float Head = 30.8f, Spacer4 = 27.625f, Spacer2 = 18.1f, Washer = 11.4f, NutFace = 9.5f, BandAt = 21f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook() {
            Placement.Placed -= OnPlaced;
            Placement.Placed += OnPlaced;
        }

        private static void OnPlaced(GameObject part) {
            if (part == null || Tools.PartClipboard.Pasting || !part.TryGetComponent(out SavedObject saved) || !ClawMotion.Is(saved.id)) return;
            var claw = part.GetComponent<ClawMotion>();
            if (claw == null || !claw.enabled) return;
            Placement.PlacedWith.AddRange(Add(claw));
        }

        /// <summary>Makes the pad hardware and bands on a claw (at its rest opening); returns the parts made.</summary>
        public static List<GameObject> Add(ClawMotion claw) {
            var made = new List<GameObject>();
            var t = claw.transform;
            var opening = claw.Opening;
            claw.SetInstant(0f, false);   // (the posts are measured in the model's pose)
            foreach (var side in claw.Sides) {
                var screws = new List<GameObject>[] { new(), new() };
                foreach (var post in Posts) {
                    for (var k = 0; k < 2; k++) {
                        var up = k == 0 ? 1f : -1f;
                        Vector3 At(float y) => t.TransformPoint(new Vector3(side.sign * post.x * Mm, up * y * Mm, claw.ZSign * post.y * Mm));
                        var outward = t.TransformDirection(Vector3.up * up);
                        var turn = Quaternion.LookRotation(outward, t.forward);
                        var screw = PartsManager.GeneratePart("SCRW-1.00in", At(Head), turn);
                        if (screw == null) continue;
                        made.Add(screw);
                        screws[k].Add(screw);
                        Add(made, "RSSP-B4", At(Spacer4), turn);
                        Add(made, "RSSP-B2", At(Spacer2), turn);
                        Add(made, "RSSP-W32", At(Washer), turn);
                        Add(made, "NUT-Hex", At(NutFace), turn);
                    }
                }
                for (var k = 0; k < 2; k++) {
                    if (screws[k].Count != 2) continue;
                    var band = Band(screws[k], Head - BandAt, t.up);
                    if (band != null) made.Add(band);
                }
            }
            if (Mathf.Abs(opening) > 0.01f) claw.SetInstant(opening, false);
            return made;
        }

        private static void Add(List<GameObject> made, string id, Vector3 position, Quaternion turn) {
            var part = PartsManager.GeneratePart(id, position, turn);
            if (part != null) made.Add(part);
        }

        // A band round two screws' spacers, `fromHead` mm down each screw from its head.
        private static GameObject Band(List<GameObject> screws, float fromHead, Vector3 normal) {
            var type = PartsManager.GetPartType("BAND");
            if (type == null) return null;
            var posts = new List<BandPost>();
            foreach (var screw in screws) {
                var center = screw.transform.position - screw.transform.forward * (fromHead * Mm);
                posts.Add(new BandPost {
                    part = screw, local = screw.transform.InverseTransformPoint(center), axisLocal = Vector3.forward,
                    radius = 0.125f, what = "spacer",
                });
            }
            var generator = type.GetComponent<PartGenerator>();
            var old = generator.param1.value;
            generator.param1.value = "V32";
            var obj = generator.Generate(posts[0].Center, Quaternion.identity);
            generator.param1.value = old;
            if (obj == null) return null;
            var band = obj.GetComponent<ElasticBand>();
            if (band != null) band.Set(posts, 1, 1, 0f, normal);
            return obj;
        }
    }
}
