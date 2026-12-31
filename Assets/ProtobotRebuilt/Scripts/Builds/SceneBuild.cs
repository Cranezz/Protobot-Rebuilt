using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using UnityEditor;

namespace Protobot.Builds {
    public static class SceneBuild {
        public static Action<BuildData> OnGenerateBuild;

        public static BuildData DefaultBuild => new BuildData {
            name = "DefaultBuild",
            camera = new CameraData {
                xPos = 0,
                yPos = 0,
                zPos = 0,
                xRot = 30,
                yRot = 45,
                zRot = 0,
                zoom = -15,
                isOrtho = false
            },
            lastWriteTime = DateTime.Now.ToString("MMMM dd, yyyy h:mm tt")
        };

        /// <summary>
        /// Generates all the objects into the scene using given BuildData
        /// </summary>
        public static void GenerateBuild(BuildData buildData) {
            Debug.Log("Generating a build with " +
                      (buildData.parts == null ? 0 : buildData.parts.Length) + " parts");

            PartsManager.DestroyLoadedObjects();
            Motion.Controls.LoadDrive(buildData.drive);   // V2: the build's drive control
            Devices.V5Controller.Load(buildData.controller);   // V2: its controller bindings (Phase 7)
            RobotCode.CodeStore.Load(buildData.code);   // V2 (Phase 9): its program

            //Camera Data
            CameraData camData = buildData.camera;

            Vector3 savedCamPos = new Vector3((float)camData.xPos, (float)camData.yPos, (float)camData.zPos);
            Vector3 savedCamAngle = new Vector3((float)camData.xRot, (float)camData.yRot, (float)camData.zRot);
            // V2 (build 159): a saved view far from every part (a file saved while the camera was off somewhere, e.g.
            // round a game's field) opened looking at empty space: look at the build instead.
            if (buildData.parts != null && buildData.parts.Length > 0) {
                var points = buildData.parts.Where(p => p.partId != "Error").Select(p => p.GetPos()).ToList();
                if (points.Count > 0) {
                    var box = new Bounds(points[0], Vector3.zero);
                    foreach (var p in points) box.Encapsulate(p);
                    var reach = Mathf.Max(48f, box.extents.magnitude * 3f);
                    if (box.SqrDistance(savedCamPos) > reach * reach) {
                        savedCamPos = box.center;
                        camData.zoom = -Mathf.Clamp(box.extents.magnitude * 2.5f + 6f, 12f, 200f);
                    }
                }
            }

            PivotCamera.Main.SetTransform(savedCamPos, savedCamAngle, (float)camData.zoom);

            var projectionSwitcher = PivotCamera.Main.GetComponent<ProjectionSwitcher>();

            if (camData.isOrtho)
                projectionSwitcher.SwitchToOrtho(0);
            else
                projectionSwitcher.SwitchToPers(0);

            //Parts
            if (buildData.parts != null) {
                List<ObjectData> connectingObjects = new();

                foreach (ObjectData part in buildData.parts) {
                    if (part.partId == "Error") continue; //this is jank but I'm avoiding editing main scene
                    if (PartsManager.GetPartType(part.partId).connectingPart) {
                        connectingObjects.Add(part);
                    }
                    else
                        GenerateObject(part, buildData, true);
                }

                foreach (ObjectData part in connectingObjects)
                    GenerateObject(part, buildData, true);

            }
            
            OnGenerateBuild?.Invoke(buildData);

            if (AppPlatform.OnMac)
            {
                try
                {
                    GameObject.Find("Mac Support Check").GetComponent<MacRebind>().RebindCheck();
                }
                catch (Exception ex)
                {
                    Debug.LogError("An error occurred while performing Mac rebind check: " + ex.Message);
                }
            }
        }

        /// <summary>V2: one saved part into the build (saved groups place theirs this way).</summary>
        public static GameObject GeneratePart(ObjectData objectData, BuildData buildData) => GenerateObject(objectData, buildData, false);

        /// <summary>V2 (build 104): one part, keeping its lasting id (a part someone made in a shared build).</summary>
        public static GameObject GeneratePart(ObjectData objectData, BuildData buildData, bool keepUid) => GenerateObject(objectData, buildData, keepUid);

        // V2 (build 97): `keepUid`: the part keeps its lasting id (a build opened); a copy (a saved group) gets a new one.
        private static GameObject GenerateObject(ObjectData objectData, BuildData buildData, bool keepUid)
        {
            GameObject generatedObject = PartsManager.GeneratePart(objectData.partId, objectData.GetPos(), objectData.GetRot());
            if (keepUid && objectData.uid > 0 && generatedObject.TryGetComponent(out SavedObject identity)) identity.uid = objectData.uid;
            //there are only 2 versions of Protobot legacy publicly released that I could find most before Beta 1.3.1 are just guesses
            string[] versionsNoColor = new string[] {"1.0", "1.1", "1.1.1", "Beta 1.2", "Beta 1.3", "Beta 1.3.1", "1.3.2", "1.3.3", "1.3.4" };
            //Debug.Log(buildData.version);    
            if(!versionsNoColor.Contains(buildData.version) && buildData.version != null)
            { 
                // V2: saved colors have no alpha: see-through parts (polycarbonate) keep theirs.
                var renderer = generatedObject.GetComponent<Renderer>();
                var color = objectData.GetColor();
                color.a = renderer.material.color.a;
                renderer.material.color = color;
                // V2: the other colors of a part made of several.
                if (!string.IsNullOrEmpty(objectData.colors)) {
                    var codes = objectData.colors.Split(',');
                    var materials = renderer.materials;
                    for (var m = 0; m < materials.Length && m < codes.Length; m++)
                        if (ColorUtility.TryParseHtmlString("#" + codes[m], out var partColor)) {
                            partColor.a = materials[m].color.a;
                            materials[m].color = partColor;
                        }
                }
            }
            // V2: edits kept in the part's state (drilled holes) are made again.
            if (!string.IsNullOrEmpty(objectData.states) && generatedObject.TryGetComponent(out SavedObject savedObject)) {
                savedObject.state = objectData.states;
                Tools.PartDrilling.ApplySaved(generatedObject);
                if (generatedObject.TryGetComponent(out Devices.BrainPicture brain)) brain.Refresh();   // V2 (#53): there before a simulation started this frame
            }
            return generatedObject;
        }
            


        /// <summary>
        /// Generates an empty build with default camera data into the scene
        /// </summary>
        public static BuildData GenerateDefault(string buildName) {
            var newBuild = DefaultBuild;
            newBuild.name = buildName;

            var invalidChars = System.IO.Path.GetInvalidFileNameChars();
            newBuild.fileName = new string(buildName.Where(m => !invalidChars.Contains(m)).ToArray<char>());

            GenerateBuild(newBuild);

            return newBuild;
        }

        /// <summary>V2 (build 104): one part as saved (what ToBuildData writes for it).</summary>
        public static ObjectData PartData(GameObject part) {
            Transform tForm = part.transform;
            SavedObject savedData = tForm.GetComponent<SavedObject>();
            Renderer savedColor = tForm.GetComponent<Renderer>();
            var position = tForm.position;
            var eulerAngles = tForm.eulerAngles;
            return new ObjectData {
                partId = savedData.id,
                uid = Timeline.IdOf(savedData),   // V2 (build 97)
                states = savedData.state,

                xPos = position.x,
                yPos = position.y,
                zPos = position.z,

                xRot = eulerAngles.x,
                yRot = eulerAngles.y,
                zRot = eulerAngles.z,

                rColor = savedColor.material.color.r,
                bColor = savedColor.material.color.b,
                gColor = savedColor.material.color.g,
                colors = savedColor.sharedMaterials.Length > 1
                    ? string.Join(",", savedColor.sharedMaterials.Select(m => m != null ? ColorUtility.ToHtmlStringRGB(m.color) : "FFFFFF"))
                    : null,
            };
        }

        /// <summary>
        /// Converts scene objects into BuildData
        /// </summary>
        /// <remarks>Does not contain lastWriteTime, createTime, fileName, or name</remarks>
        public static BuildData ToBuildData() {
            //Camera
            PivotCamera cam = PivotCamera.Main;
            ProjectionSwitcher projectionSwitcher = cam.GetComponent<ProjectionSwitcher>();

            CameraData newCameraData = new CameraData {
                xPos = cam.focusPosition.x,
                yPos = cam.focusPosition.y,
                zPos = cam.focusPosition.z,

                xRot = cam.lookAngle.x,
                yRot = cam.lookAngle.y,
                zRot = cam.lookAngle.z,

                zoom = cam.focusDistance,

                isOrtho = projectionSwitcher.isOrtho
            };

            //Parts
            List<GameObject> sceneObjs = PartsManager.FindLoadedObjects();
            // V2: parts a game left behind (hidden while it's open: not connected to the Brain) are still the build's
            sceneObjs.AddRange(Game.SkillsGame.LeftBehindParts.Where(p => !sceneObjs.Contains(p)));

            Timeline.PrepareIds();   // V2 (build 97): copies made whole get their own ids
            ObjectData[] newParts = new ObjectData[sceneObjs.Count];

            for (int i = 0; i < newParts.Length; i++) newParts[i] = PartData(sceneObjs[i]);   // V2 (build 104): PartData


            return new BuildData {
                camera = newCameraData,
                parts = newParts,
                drive = Motion.Controls.DriveToken,   // V2
                controller = Devices.V5Controller.Token,   // V2
                code = RobotCode.CodeStore.Token,   // V2 (Phase 9): the robot's program
                timeline = Timeline.Serialize(),   // V2 (build 97)
                versions = Versions.Serialize(),   // V2 (build 99)
                fromScene = true,   // V2 (build 214)
            };
        }
    }
}