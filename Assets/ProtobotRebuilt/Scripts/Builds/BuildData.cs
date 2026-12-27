using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;

namespace Protobot.Builds {
    [Serializable]
    public class BuildData {
        public string name;
        public string fileName; //the name used to determine path

        public ObjectData[] parts = Array.Empty<ObjectData>();
        public CameraData camera;

        public string lastWriteTime;

        public string version = AppData.Version;

        // V2: the drivetrain's control (Motion.Controls.DriveMode), "" or null when the build never chose one.
        [System.Runtime.Serialization.OptionalField] public string drive;

        // V2: the robot's V5 controller bindings (Devices.V5Controller), "" or null when it uses the player's default.
        [System.Runtime.Serialization.OptionalField] public string controller;

        // V2 (Phase 9): the robot's program (RobotCode.CodeStore: Python source), "" or null when it has none.
        [System.Runtime.Serialization.OptionalField] public string code;

        // V2 (build 97): the net timeline (Builds/Timeline.Serialize): when each part still in the build was placed,
        // moved and edited.
        [System.Runtime.Serialization.OptionalField] public string timeline;

        // V2 (build 99): named versions of the build (Builds/Versions), as JSON.
        [System.Runtime.Serialization.OptionalField] public string versions;

        public bool CompareData(BuildData data) {
            if (data.parts.Length != parts.Length) {
                return false;
            }
            if ((data.drive ?? "") != (drive ?? "")) return false;   // V2
            if ((data.controller ?? "") != (controller ?? "")) return false;   // V2
            if ((data.code ?? "") != (code ?? "")) return false;   // V2 (Phase 9)
            if ((data.versions ?? "") != (versions ?? "")) return false;   // V2 (build 99): a version saved or removed

            // V2 (build 214): what was saved came from the scene: part by part by their lasting ids, colors and edits too.
            if (data.fromScene) {
                var saved = data.ByUid;
                foreach (var part in parts)
                    if (!saved.TryGetValue(part.uid, out var was) || !part.Equals(was) || !part.SameLook(was)) return false;
                return true;
            }

            foreach (ObjectData part in parts) {
                if (!data.parts.Contains(part))
                    return false;
            }

            return true;
        }

        /// <summary>V2 (build 214): made from the parts in the scene (SceneBuild.ToBuildData), not read from a file: every part
        /// has its lasting id and its colors and edits as the app writes them.</summary>
        [NonSerialized] public bool fromScene;

        [NonSerialized] private Dictionary<int, ObjectData> byUid;

        public Dictionary<int, ObjectData> ByUid {
            get {
                if (byUid != null) return byUid;
                byUid = new Dictionary<int, ObjectData>(parts.Length);
                foreach (var part in parts) byUid[part.uid] = part;
                return byUid;
            }
        }
    }
}