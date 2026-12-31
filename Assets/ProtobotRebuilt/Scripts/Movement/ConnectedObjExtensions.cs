using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace Protobot {
    public static class ConnectedObjExtensions {
        public static List<GameObject> GetConnectedObjects(this GameObject obj, bool includeObj = false, bool onlyParts = false) {
            if (obj == null) return null;

            var connectedObjs = new List<GameObject>();
            
            if (obj.TryGetComponent(out Pivot pivot)) {
                connectedObjs.AddRange(pivot.objects);
            }

            if (includeObj && !obj.CompareTag("Group"))
                connectedObjs.Add(obj);

            if (obj.TryGetComponent(out HoleFace holeFace)) {
                if (onlyParts && includeObj)
                    connectedObjs.Remove(obj);

                connectedObjs.Add(holeFace.hole.part.gameObject);

                var holeObjs = holeFace.hole.part.GetConnectedObjects(true, onlyParts);
                connectedObjs.AddRange(holeObjs);
            }

            // V2: a wheel, gear or sprocket spinning on a screw (Linkage.SpinsOn) goes on its own (with what's bolted
            // to it, like a gear on a wheel): picked up, it slides along its screw or comes off it, instead of taking
            // the whole robot with it. Moving the frame still carries it (from the frame, the group is the same).
            if (obj.GetComponent<SavedObject>() != null && SpinsOnAScrew(obj)) {
                var own = Motion.Dynamics.Fastened(new[] { obj }, new HashSet<GameObject>(), null, out _);
                connectedObjs.AddRange(own);
                if (!includeObj) connectedObjs.Remove(obj);
                return Owners(connectedObjs, obj, includeObj);
            }

            // V2: a pneumatic fitting screwed into a port goes on its own (with a plug or fitting pushed into it): it
            // turns in its thread about the port's axis (the gizmo sits on the thread) instead of turning the valve
            // or cylinder with it.
            if (obj.GetComponent<SavedObject>() != null && ChildPartGenerator.IsFittingPart(obj) && GroupManager.Neighbours(obj).Any()) {
                var own = new List<GameObject> { obj };
                foreach (var next in GroupManager.Neighbours(obj))
                    if (next != null && ChildPartGenerator.IsFittingPart(next) && InsertedInto(next, obj)) own.Add(next);
                connectedObjs.AddRange(own);
                if (!includeObj) connectedObjs.Remove(obj);
                return Owners(connectedObjs, obj, includeObj);
            }

            if (obj.TryGetGroup(out List<GameObject> groupObjs)) {
                connectedObjs.AddRange(groupObjs);
                if (!includeObj) {
                    connectedObjs.Remove(obj);
                }
            }

            return Owners(connectedObjs, obj, includeObj);
        }

        // V2: a connecting piece that lives inside a part (a pneumatic cylinder's rod thread, a child of its rod) is
        // that part: moving it on its own pulled it out of the part (moved to the moving pivot, then let go at the top
        // level), so the rod's screw stayed behind and survived deleting the cylinder.
        private static List<GameObject> Owners(List<GameObject> objects, GameObject obj, bool includeObj) {
            var result = new List<GameObject>();
            foreach (var o in objects) {
                if (o == null) continue;
                var owner = o;
                var parent = o.transform.parent;
                if (o.GetComponent<SavedObject>() == null && parent != null) {
                    var saved = parent.GetComponentInParent<SavedObject>(true);
                    if (saved != null) owner = saved.gameObject;
                }
                if (!includeObj && owner == obj) continue;
                if (!result.Contains(owner)) result.Add(owner);
            }
            return result;
        }

        // A fitting or plug whose thread is in one of the part's holes.
        private static bool InsertedInto(GameObject fitting, GameObject part) =>
            fitting.TryGetComponent(out Screw screw) && screw.holeDetector != null && screw.holeDetector.GetOrderedHoles().Any(h => h != null && h.holeData.part == part);

        /// <summary>V2 (build 189): what moves with the part: its group (GetConnectedObjects) plus every shaft that turns
        /// in it and what's on that shaft (with their own groups: a gear bolted to a wheel). A shaft only joins the
        /// screwed group between two collars, so dragging, copying or saving a drivetrain left its shafts, wheels and
        /// gears behind. Only the structure a shaft turns in brings it along: a wheel, gear, spacer or collar picked up on
        /// its own still slides along (or off) its shaft.</summary>
        public static List<GameObject> GetMovingGroup(this GameObject obj, bool includeObj = true, bool onlyParts = false) {
            var group = obj.GetConnectedObjects(includeObj, onlyParts);
            if (group == null) return null;
            return Tools.PartTogether.Grow(WithShafts(group, obj), obj);   // V2 (build 219): and the parts it's grouped with
        }

        public static List<GameObject> WithShafts(List<GameObject> group, GameObject obj = null) {
            var set = new HashSet<GameObject>(group.Where(o => o != null));
            if (obj != null) set.Add(obj);
            var shafts = Object.FindObjectsByType<Shaft>(FindObjectsSortMode.None);
            // what's locked on each shaft (it turns with it: an arm on a shaft only turns about it, so it doesn't bring
            // the frame along through the shaft; the frame the shaft turns in does bring the arm)
            var locked = new Dictionary<GameObject, HashSet<GameObject>>();
            try {
                foreach (var rotor in Motion.GearTrain.Current())
                    if (rotor.shaft != null) locked[rotor.shaft] = new HashSet<GameObject>(rotor.parts);
            }
            catch (System.Exception) { }
            var added = new List<GameObject>();
            var grew = true;
            while (grew) {
                grew = false;
                foreach (var shaft in shafts) {
                    if (shaft == null || set.Contains(shaft.gameObject) || !Live(shaft.gameObject) || shaft.holeDetector == null) continue;
                    var on = shaft.holeDetector.holes.Where(h => h != null && h.holeData != null && h.holeData.part != null)
                        .Select(h => h.holeData.part.gameObject).Where(o => o != shaft.gameObject && Live(o)).Distinct().ToList();
                    locked.TryGetValue(shaft.gameObject, out var turning);
                    if (!on.Any(o => set.Contains(o) && Carries(o) && (turning == null || !turning.Contains(o)))) continue;
                    var bring = new List<GameObject> { shaft.gameObject };
                    foreach (var part in on) {
                        if (set.Contains(part)) continue;
                        bring.AddRange(part.GetConnectedObjects(true) ?? new List<GameObject> { part });
                    }
                    foreach (var o in bring)
                        if (o != null && Live(o) && set.Add(o)) {
                            added.Add(o);
                            grew = true;
                        }
                }
            }
            if (added.Count == 0) return group;
            var result = new List<GameObject>(group);
            foreach (var o in added) if (!result.Contains(o)) result.Add(o);
            return result;
        }

        // Structure (and anything that isn't a wheel, gear, sprocket, spacer, collar, bearing or shaft) carries the shafts
        // that turn in it.
        private static bool Carries(GameObject part) {
            var saved = part.GetComponent<SavedObject>();
            if (saved == null) return false;
            var role = Builds.PartStandards.RoleOf(saved.id, part);
            return role != Builds.PartStandards.Role.Rotor && role != Builds.PartStandards.Role.Spacer
                && role != Builds.PartStandards.Role.Shaft && role != Builds.PartStandards.Role.AxleHolder;
        }

        private static bool Live(GameObject p) => p != null && p.activeInHierarchy && !p.IsDeleted();

        private static bool SpinsOnAScrew(GameObject part) {
            foreach (var next in GroupManager.Neighbours(part))
                if (next != null && Motion.Linkage.SpinsOn(next, part)) return true;
            return false;
        }
    }
}