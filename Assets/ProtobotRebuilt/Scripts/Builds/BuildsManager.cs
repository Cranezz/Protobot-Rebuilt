using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEngine;
using UnityEngine.UI;
using SFB;

using Protobot.UI;
using Protobot.InputEvents;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem.Utilities;   // V2 (onAnyButtonPress.CallOnce)

namespace Protobot.Builds {
    public class BuildsManager : MonoBehaviour {
        [SerializeField] private InputEvent saveInput;

        [SerializeField] private UnsavedChangesUI unsavedChangesMenu;
        
        /// <summary>
        /// Stores the path where the current build is located
        /// </summary>
        public string buildPath = "";
        
        /// <summary>
        /// Stores the currently saved data for the loaded build
        /// </summary>
        private BuildData savedBuildData;

        private string attemptPath = "";
        private BuildData attemptData;
        
        public BuildDataUnityEvent OnLoadBuild;
        public BuildDataUnityEvent OnSaveBuild;

        private bool avoidingQuit = false;
        private bool forceQuit = false;

        private bool IsNotSaved => buildPath == "";

        private void Awake() {
            saveInput.performed += Save;
        }

        public void Start() {
            buildPath = "";
            
            SceneBuild.OnGenerateBuild += (data) => {
                OnLoadBuild.Invoke(data);
            };
            

            Application.wantsToQuit += () => {
                avoidingQuit = HasUnsavedChanges() && !forceQuit;
                if (avoidingQuit) {
                    unsavedChangesMenu.Enable(IsNotSaved);
                }

                return !avoidingQuit;
            };

            unsavedChangesMenu.OnPressDiscard += () => {
                if (avoidingQuit) 
                    Quit();
                else
                    LoadAttempt();
            };

            unsavedChangesMenu.OnPressSave += () => {
                if (avoidingQuit)
                    SaveAndQuit();
                else
                    SaveAndLoadAttempt();
            };
            
            string[] arguments = Environment.GetCommandLineArgs();
            string initPath = arguments[0];
            var initData = ParsePath(initPath);

            if (initData != null)
                AttemptLoad(initData, initPath);
        }

        public string GetFileName() => PathToFileName(buildPath);
        
        // V2 (build 159): "/" too (a path written with forward slashes, and every path on a Mac, showed whole as the name).
        public static string PathToFileName(string path) => !string.IsNullOrEmpty(path) ? path.Split('\\', '/')[^1] : "";
        
        public void Save() => SaveThen(null);

        /// <summary>V2 (build 98): saves without the "Saved" notice (autosave after every change).</summary>
        public void SaveQuietly() {
            quiet = true;
            try { SaveThen(null); }
            finally { quiet = false; }
        }

        private bool quiet;

        // V2: saving may first ask about custom parts (old-format files): what comes after (quitting, opening
        // another build) waits for the answer.
        private void SaveThen(Action then) {
            if (buildPath == "") {
                SaveAs();
                return;
            }

            var sceneBuildData = SceneBuild.ToBuildData();

            // V2: a zip with the build and the custom parts it uses (BuildFile).
            try {
                BuildFile.Write(buildPath, sceneBuildData);
            }
            catch (Exception e) {
                Debug.LogError("Couldn't save " + buildPath + ": " + e);
                Interface.Interface.Say("Couldn't save the build: " + e.Message, false);
                return;
            }
            if (!quiet) Interface.Interface.Announce("Saved " + PathToFileName(buildPath));

            savedBuildData = sceneBuildData;
            recovered = false;   // V2 (build 214)
            StopSettling();
            OnSaveBuild?.Invoke(sceneBuildData);
            then?.Invoke();
        }

        /// <summary>V2: what's in the scene now counts as saved (after the file was written elsewhere).</summary>
        public void MarkSaved() {
            savedBuildData = SceneBuild.ToBuildData();
            recovered = false;   // V2 (build 214)
            StopSettling();
            OnSaveBuild?.Invoke(savedBuildData);
        }

        // ------------------------------------------------------------------ V2 (build 214): what counts as saved

        // A build just opened is compared with what it is in the scene once it has settled, not with its file: older files
        // have no ids, colors or edits as they're written now, and some parts finish a moment after (ties and strings look
        // for their parts). It has settled at the first key or button pressed (nothing can be edited before that), or after
        // this long. Until then only which parts there are and where is compared, with the file.
        private const float SettleTime = 2.5f;
        private const int SettleFrames = 90, FirstFrames = 3;
        private bool settling, pressed;
        private float settleFrom;
        private int settleFrame;
        private IDisposable press;

        // A recovery copy opened: unsaved until it's saved, whatever it's like.
        private bool recovered;

        private void StartSettling() {
            StopSettling();
            settling = true;
            settleFrom = Time.realtimeSinceStartup;
            settleFrame = Time.frameCount;
            press = UnityEngine.InputSystem.InputSystem.onAnyButtonPress.CallOnce(_ => {
                pressed = true;
                if (settling && Time.frameCount - settleFrame >= FirstFrames) Settled();
            });
        }

        private void StopSettling() {
            settling = pressed = false;
            press?.Dispose();
            press = null;
        }

        private void Settled() {
            // (parts put away or moving: wait for the build itself)
            if (Motion.Sandbox.Running || Game.SkillsGame.Active) return;
            StopSettling();
            savedBuildData = SceneBuild.ToBuildData();
        }

        private void Update() {
            if (!settling) return;
            var frames = Time.frameCount - settleFrame;
            if (pressed ? frames >= FirstFrames : frames >= SettleFrames && Time.realtimeSinceStartup - settleFrom >= SettleTime) Settled();
        }

        private void OnDestroy() => StopSettling();

        private static BuildsManager current;

        /// <summary>The app itself (not the player) rewrote a part's edits: what was saved counts as this now, unless the player
        /// had changed the part.</summary>
        public static void Rewritten(SavedObject part, string before) {
            if (current == null) current = FindAnyObjectByType<BuildsManager>();
            var saved = current != null ? current.savedBuildData : null;
            if (saved == null || !saved.fromScene || part == null || !saved.ByUid.TryGetValue(part.uid, out var was)) return;
            if (ObjectData.SameStates(was.states, before)) was.states = part.state;
        }

        public void SaveAs() {
            var path = StandaloneFileBrowser.SaveFilePanel("Save Build File", "", "", "pbb");
            InputEvents.TextInput.AfterFileWindow();  // V2

            if (path == "") return;

            buildPath = path;
            Save();
        }

        public void SaveAndQuit() {
            if (buildPath == "") {
                Save();
                Quit();
                return;
            }
            SaveThen(Quit);  // V2
        }

        public void Quit() {
            forceQuit = true;
            Application.Quit();
        }

        public void AttemptQuit() {
            Application.Quit();
        }

        public bool HasUnsavedChanges() { // V2: public (autosave and its reminders ask)
            var sceneBuild = SceneBuild.ToBuildData();
            
            if (IsNotSaved || savedBuildData?.parts == null) {   // V2 (build 109): nothing to compare with (it threw every frame)
                return sceneBuild.parts.Length > 0;
            }

            if (settling && !recovered) return false;   // V2 (build 214): just opened, nothing pressed yet
            return recovered || !sceneBuild.CompareData(savedBuildData);
        }

        public void OpenBuild() {
            var paths = StandaloneFileBrowser.OpenFilePanel("Open Build File", "", "pbb", false);
            InputEvents.TextInput.AfterFileWindow();  // V2

            if (paths.Length == 0 || paths[0] == "") return;

            var path = paths[0];

            var build = ParsePath(path);
            if (build == null) return;  // V2: ParsePath said why
            AttemptLoad(build, path);
        }
        
        /// <summary>
        /// Converts a given file path to BuildData
        /// </summary>
        public static BuildData ParsePath(string filePath) {
            if (!File.Exists(filePath) || !filePath.Contains(".pbb")) return null;

            // V2: the new zip format, or the original's BinaryFormatter file (BuildFile).
            try {
                return BuildFile.Read(filePath);
            }
            catch (Exception e) {
                Debug.LogError("Couldn't open " + filePath + ": " + e);
                Interface.Interface.Say("Couldn't open " + PathToFileName(filePath) + ": it isn't a build file this version can read", false);
                return null;
            }
        }
        
        /// <summary>
        /// Sets the attempt variables to be ready once a load call is given
        /// </summary>
        /// <param name="newData"></param>
        /// <param name="newPath"></param>
        public void AttemptLoad(BuildData newData, string newPath) {
            // V2: a copy of this build saved before Protobot closed unexpectedly, newer than the file: offered first.
            if (!skipRecoveryCheck && CrashGuard.OfferForOpen(newPath, () => {
                    skipRecoveryCheck = true;
                    AttemptLoad(newData, newPath);
                    skipRecoveryCheck = false;
                })) return;
            attemptData = newData;
            attemptPath = newPath;

            if (HasUnsavedChanges()) {
                unsavedChangesMenu.Enable(IsNotSaved);
            }
            else {
                LoadAttempt();
            }
        }

        public void SaveAndLoadAttempt() {
            if (buildPath == "") {
                Save();
                LoadAttempt();
                return;
            }
            SaveThen(LoadAttempt);  // V2
        }

        private bool skipRecoveryCheck;

        /// <summary>V2: a recovery copy (CrashGuard) opened as the build at <paramref name="originalPath"/>, with its
        /// changes unsaved (saving writes them to that file).</summary>
        public void LoadRecovered(BuildData data, string originalPath) {
            buildPath = originalPath ?? "";   // before the build is made: its name is drawn then (it said "untitled.pbb")
            SceneBuild.GenerateBuild(data);
            savedBuildData = buildPath != "" && File.Exists(buildPath) ? ParsePath(buildPath) ?? SceneBuild.DefaultBuild : SceneBuild.DefaultBuild;
            recovered = true;   // V2 (build 214)
            StopSettling();
            FindObjectOfType<PartListOutput>()?.CalculatePartsList();
        }

        public void LoadAttempt() {
            savedBuildData = attemptData;
            buildPath = attemptPath;
            recovered = false;   // V2 (build 214)
            SceneBuild.GenerateBuild(attemptData);
            StartSettling();

            // V2: a file from an older version: ask whether to upgrade it to the new format.
            if (buildPath != "" && BuildFile.IsOld(buildPath))
                UpgradePrompt.Ask(buildPath, this);

            // Call OutputPartsList to update the weight display after placing a part
                PartListOutput partListOutput = FindObjectOfType<PartListOutput>();
                if (partListOutput != null) {
                    partListOutput.CalculatePartsList(); // Recalculate and notify weight update
                }
        }

        /// <summary>
        /// Loads an empty build with an untitled.pbb
        /// </summary>
        public void CreateNewBuild() {
            AttemptLoad(SceneBuild.DefaultBuild, "");
        }
    }
}