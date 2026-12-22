using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 197, the growth plan): is this someone new? Looked at once per run, before anything else has written its
    // preferences: `FirstLaunch` = nothing on this computer says Protobot ran before; `HasBuilds` = they've saved or
    // opened a build of their own (a recent build, a backup, a saved group; copies of the samples don't count) or
    // have an account, so they aren't walked through their first build.
    public static class Newcomer {
        private const string LaunchedKey = "V2.Launched";

        public static bool FirstLaunch { get; private set; }
        private static bool hadBuilds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Look() {
            // (the parts list's category has been written at every start since Beta 1, before this flag was)
            FirstLaunch = !PlayerPrefs.HasKey(LaunchedKey) && !PlayerPrefs.HasKey("V2.PartsCategory4") && !PlayerPrefs.HasKey("V2.PartsCategory3")
                          && string.IsNullOrEmpty(PlayerPrefs.GetString("recentBuilds", ""));
            PlayerPrefs.SetInt(LaunchedKey, 1);
            hadBuilds = Evidence();
        }

        /// <summary>They have a build of their own (or had one when the app started).</summary>
        public static bool HasBuilds => hadBuilds || Recent();

        private static bool Recent() =>
            PlayerPrefs.GetString("recentBuilds", "").Split('\n').Any(p => p.Trim().Length > 0 && !SampleRobots.IsCopy(p));

        private static bool Evidence() {
            if (Recent() || !string.IsNullOrEmpty(PlayerPrefs.GetString("V2.Profile.Username", ""))) return true;
#if UNITY_EDITOR
            if (File.Exists("Temp/newcomer.txt")) return false;   // tests: as if this computer's folders were empty
#endif
            try {
                var root = Application.persistentDataPath;
                bool Any(string folder, string pattern) => Directory.Exists(Path.Combine(root, folder))
                    && Directory.EnumerateFiles(Path.Combine(root, folder), pattern, SearchOption.AllDirectories)
                        .Any(f => !SampleRobots.All.Any(s => new DirectoryInfo(Path.GetDirectoryName(f) ?? "").Name.StartsWith(s.name, StringComparison.OrdinalIgnoreCase)));
                return Any("Backups", "*.pbb") || Any("Saved Groups", "*");
            }
            catch (Exception e) {
                Debug.LogWarning("[Newcomer] " + e.Message);
                return true;   // when in doubt, leave them alone
            }
        }
    }
}
