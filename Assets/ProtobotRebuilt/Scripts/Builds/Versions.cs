using System;
using System.Collections.Generic;
using System.Linq;
using Protobot.StateSystems;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 99, phase C): named versions of the build ("before the new lift"): each is the whole build as it was
    // (its parts, program, drive, controller and timeline), kept in the build file (BuildData.versions). Compare tells what
    // was added, removed, moved and changed since (by the parts' lasting ids); Go back makes the build that version, and
    // keeps the build as it was as a version first, so going back can be undone the same way.
    public static class Versions {
        [Serializable]
        public class Version {
            public string name;
            public long time;       // unix seconds
            public string build;    // BuildData as JSON (without versions)
            public int parts;
        }

        [Serializable]
        private class Store {
            public Version[] versions = new Version[0];
        }

        private static readonly List<Version> all = new();
        private static bool restoring;

        public static IReadOnlyList<Version> All => all;
        public static int Changes { get; private set; }

        [RuntimeInitializeOnLoadMethod]
        private static void Install() {
            SceneBuild.OnGenerateBuild += data => {
                if (restoring) return;   // (going back to a version keeps the list)
                all.Clear();
                try {
                    if (!string.IsNullOrEmpty(data.versions)) all.AddRange(JsonUtility.FromJson<Store>(data.versions).versions);
                }
                catch (Exception e) {
                    Debug.LogWarning("[Versions] couldn't read the build's versions: " + e.Message);
                }
                Changes++;
            };
        }

        /// <summary>For the file (BuildData.versions).</summary>
        public static string Serialize() => all.Count == 0 ? null : JsonUtility.ToJson(new Store { versions = all.ToArray() });

        /// <summary>Keeps the build as it is now as a version.</summary>
        public static Version Save(string name) {
            var data = SceneBuild.ToBuildData();
            data.versions = null;
            var version = new Version {
                name = string.IsNullOrWhiteSpace(name) ? "Version " + (all.Count + 1) : name.Trim(),
                time = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                build = JsonUtility.ToJson(data),
                parts = data.parts.Length,
            };
            all.Add(version);
            Changes++;
            Timeline.Touch();
            return version;
        }

        public static void Remove(Version version) {
            if (all.Remove(version)) {
                Changes++;
                Timeline.Touch();
            }
        }

        public static void Rename(Version version, string name) {
            if (string.IsNullOrWhiteSpace(name)) return;
            version.name = name.Trim();
            Changes++;
            Timeline.Touch();
        }

        /// <summary>What changed from <paramref name="version"/> to the build now: added, removed, moved, changed parts.</summary>
        public static (int added, int removed, int moved, int changed) Compare(Version version) {
            var then = JsonUtility.FromJson<BuildData>(version.build);
            var now = SceneBuild.ToBuildData();
            var before = then.parts.Where(p => p.uid > 0).GroupBy(p => p.uid).ToDictionary(g => g.Key, g => g.First());
            var after = now.parts.Where(p => p.uid > 0).GroupBy(p => p.uid).ToDictionary(g => g.Key, g => g.First());
            int added = after.Keys.Count(k => !before.ContainsKey(k)), removed = before.Keys.Count(k => !after.ContainsKey(k));
            int moved = 0, changed = 0;
            foreach (var (uid, part) in after) {
                if (!before.TryGetValue(uid, out var was)) continue;
                if ((was.states ?? "") != (part.states ?? "") || (was.colors ?? "") != (part.colors ?? "")) changed++;
                else if (Vector3.Distance(was.GetPos(), part.GetPos()) > 0.003f || Quaternion.Angle(was.GetRot(), part.GetRot()) > 0.05f) moved++;
            }
            return (added, removed, moved, changed);
        }

        /// <summary>Makes the build <paramref name="version"/>; the build as it was is kept as a version first.</summary>
        public static void GoBack(Version version) {
            Save("Before going back to " + version.name);
            var data = JsonUtility.FromJson<BuildData>(version.build);
            var now = SceneBuild.ToBuildData();
            data.camera = now.camera;   // (the view stays where it is)
            restoring = true;
            try {
                // The undo history is about parts that are about to go: it starts again from here.
                if (StateSystem.instance != null) StateSystem.instance.ResetStates();
                SceneBuild.GenerateBuild(data);
            }
            finally {
                restoring = false;
            }
            Changes++;
        }
    }
}
