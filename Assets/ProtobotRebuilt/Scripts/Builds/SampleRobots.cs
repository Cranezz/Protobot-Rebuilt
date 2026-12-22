using System;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 197): the sample robots, shipped inside the app (Resources/Samples: each .pbb renamed .bytes, its picture
    // in Samples/Pictures), so the installed app, the Mac app and test builds all have them. One opens as a copy in
    // persistentDataPath/Sample robots: saving changes only the copy, and a copy that was changed is kept (the next time
    // the sample is opened it gets a new one, "V5 Clawbot 2"). Adding one: its .bytes, its picture (cs/_samplepic.cs) and
    // a line here.
    public static class SampleRobots {
        public class Sample {
            public string name, line;
            public bool drives;   // has a drivetrain: "Drive" puts it on the field
            /// <summary>What its motors do on screen while driving a sample: (motor's name, "raise / lower").</summary>
            public (string motor, string words)[] motors = Array.Empty<(string, string)>();
            public string WordsFor(string motor) => motors.Where(m => m.motor == motor).Select(m => m.words).FirstOrDefault();
        }

        public const string Clawbot = "V5 Clawbot";

        public static readonly Sample[] All = {
            new() { name = Clawbot, line = "VEX's starter robot, with an arm and a claw. The easiest one to drive.", drives = true,
                    motors = new[] { ("Arm", "Arm up / down"), ("Claw", "Claw open / close") } },
            new() { name = "Override Demo Robot", line = "A six-motor robot with a roller intake and an arm, for this season's game.", drives = true,
                    motors = new[] { ("Arm", "Arm up / down"), ("Intake", "Intake out / in") } },
            new() { name = "Odometry Robot", line = "Tracking wheels and an inertial sensor, for trying autonomous code.", drives = true },
            new() { name = "6 Motor Drive", line = "The fast drivetrain many teams start from: 3.25\" omni wheels at 360 rpm.", drives = true },
            new() { name = "Mecanum Drive", line = "Drives sideways as well as forward and back.", drives = true },
            new() { name = "Cascade Lift (string)", line = "A lift whose stages rise together, pulled by string on winches." },
            new() { name = "Cascade Lift (chain)", line = "The same lift, pulled by chain." },
            new() { name = "Winch and Ratchet", line = "A winch made of standoffs, with a ratchet that holds its load." },
            new() { name = "Chain Tensioners", line = "Two ways to keep a chain tight with rubber bands." },
        };

        public static string Folder => Path.Combine(Application.persistentDataPath, "Sample robots");

        public static Sample Find(string name) => All.FirstOrDefault(s => s.name == name);

        /// <summary>A build file that is a copy of a sample.</summary>
        public static bool IsCopy(string path) =>
            !string.IsNullOrEmpty(path) && path.Trim().Replace('\\', '/').StartsWith(Folder.Replace('\\', '/') + "/", StringComparison.OrdinalIgnoreCase);

        private static BuildsManager manager;

        /// <summary>The sample whose copy is the open build (null: a build of their own).</summary>
        public static Sample Opened() {
            if (manager == null) manager = UnityEngine.Object.FindAnyObjectByType<BuildsManager>();
            if (manager == null || !IsCopy(manager.buildPath)) return null;
            var name = Path.GetFileNameWithoutExtension(manager.buildPath);
            return All.FirstOrDefault(s => name.StartsWith(s.name, StringComparison.OrdinalIgnoreCase));
        }

        public static Texture2D Picture(string name) => Resources.Load<Texture2D>("Samples/Pictures/" + name);

        /// <summary>The path of a fresh copy of a sample (null, with a message, when it couldn't be made).</summary>
        public static string CopyOf(string name) {
            var sample = Resources.Load<TextAsset>("Samples/" + name);
            if (sample == null) {
                Interface.Interface.Say("That sample isn't in this copy of Protobot: open one of your builds", false);
                return null;
            }
            var bytes = sample.bytes;
            Resources.UnloadAsset(sample);
            try {
                Directory.CreateDirectory(Folder);
                for (var i = 1; i < 1000; i++) {
                    var path = Path.Combine(Folder, name + (i == 1 ? "" : " " + i) + ".pbb");
                    if (File.Exists(path)) {
                        if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) continue;   // changed: theirs to keep
                        return path;
                    }
                    File.WriteAllBytes(path, bytes);
                    return path;
                }
            }
            catch (Exception e) {
                Debug.LogWarning("[Samples] " + name + ": " + e);
                Interface.Interface.Say("Couldn't open the sample: " + e.Message, false);
            }
            return null;
        }

        /// <summary>Opens a copy of a sample as the build (asking about unsaved changes first). Its path, or null.</summary>
        public static string Open(string name) {
            var path = CopyOf(name);
            return path != null && OpenCopy(path) ? path : null;
        }

        /// <summary>Opens a copy made by <see cref="CopyOf"/> as the build.</summary>
        public static bool OpenCopy(string path) {
            if (manager == null) manager = UnityEngine.Object.FindAnyObjectByType<BuildsManager>();
            var data = manager != null ? BuildsManager.ParsePath(path) : null;
            if (data == null) return false;
            ActionLog.Write("build", "opening the sample " + Path.GetFileNameWithoutExtension(path));
            manager.AttemptLoad(data, path);
            return true;
        }
    }
}
