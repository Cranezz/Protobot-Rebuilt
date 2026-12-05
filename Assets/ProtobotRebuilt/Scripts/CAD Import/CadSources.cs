using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Protobot.InputEvents;
using Protobot.Interface;
using SFB;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Protobot.CadImport {
    /// <summary>V2 (CAD import with mates): File > Import robot from CAD… opens this: where the robot is, each way with the
    /// fewest steps that gets its mates.
    /// - SOLIDWORKS and Inventor: Protobot reads the assembly through the program itself (`Tools/CadBridge`,
    ///   ProtobotCadBridge.exe next to the app): the one open in it, or a file chosen here. Nothing to install.
    /// - Fusion: a script Protobot puts in Fusion's scripts folder (it asks first), run once from Fusion
    ///   (Utilities > Add-ins > Scripts and Add-ins > ProtobotExport > Run); what it saves is picked up here by itself.
    /// - Onshape and anything else: a model file (glTF/GLB, 3MF, OBJ): no mates, held as modelled.</summary>
    public static class CadSources {
        public const string FusionScriptName = "ProtobotExport";
        private const string FusionSetUpPref = "V2.CadImport.FusionSetUp";

        /// <summary>Where the Fusion script saves its files (Protobot watches it).</summary>
        public static string ExportFolder => Path.Combine(Application.persistentDataPath, "CAD Exports");

        /// <summary>The helper that reads SOLIDWORKS and Inventor (Windows only).</summary>
        public static string BridgePath {
            get {
                var root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                return Application.isEditor ? Path.Combine(root, "Tools", "CadBridge", "out", "ProtobotCadBridge.exe")
                                            : Path.Combine(root, "CadBridge", "ProtobotCadBridge.exe");
            }
        }

        public static bool OnWindows => Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor;

        /// <summary>Tests: a folder to use instead of Fusion's.</summary>
        public static string TestScriptsFolder;

        /// <summary>Fusion's own scripts folder (where Utilities > Scripts and Add-ins lists "My Scripts").</summary>
        public static string FusionScriptsFolder {
            get {
                if (!string.IsNullOrEmpty(TestScriptsFolder)) return TestScriptsFolder;
                var appData = OnWindows ? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                                        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Library", "Application Support");
                return Path.Combine(appData, "Autodesk", "Autodesk Fusion 360", "API", "Scripts");
            }
        }

        /// <summary>Fusion has run on this computer (its API folder is there).</summary>
        public static bool FusionFound => Directory.Exists(Path.GetDirectoryName(FusionScriptsFolder));

        private static string FusionScriptPath => Path.Combine(FusionScriptsFolder, FusionScriptName, FusionScriptName + ".py");

        /// <summary>The script as Protobot would write it (its export folder filled in).</summary>
        private static string FusionScript() {
            var text = Resources.Load<TextAsset>("CAD/ProtobotExport.py")?.text ?? "";
            return text.Replace("EXPORT_FOLDER = r\"\"", "EXPORT_FOLDER = r\"" + ExportFolder.Replace('/', Path.DirectorySeparatorChar) + "\"");
        }

        /// <summary>The script is in Fusion's folder and up to date.</summary>
        public static bool FusionSetUp {
            get {
                try { return File.Exists(FusionScriptPath) && File.ReadAllText(FusionScriptPath) == FusionScript(); }
                catch { return false; }
            }
        }

        /// <summary>Puts (or updates) the script in Fusion's scripts folder.</summary>
        public static bool SetUpFusion(out string error) {
            error = null;
            try {
                var folder = Path.GetDirectoryName(FusionScriptPath);
                Directory.CreateDirectory(folder);
                Directory.CreateDirectory(ExportFolder);
                File.WriteAllText(FusionScriptPath, FusionScript());
                File.WriteAllText(Path.Combine(folder, FusionScriptName + ".manifest"), Resources.Load<TextAsset>("CAD/ProtobotExport.manifest")?.text ?? "");
                PlayerPrefs.SetInt(FusionSetUpPref, 1);
                FusionWatcher.Watch();
                return true;
            }
            catch (Exception e) {
                error = e.Message;
                return false;
            }
        }

        // ------------------------------------------------------------------ the window

        private static Dialog chooser;

        public static bool ChooserOpen => chooser != null;

        public static void Open() {
            if (!Application.isPlaying) return;
            if (chooser != null) chooser.Close();
            var dialog = Dialog.Open("Import robot from CAD", new Vector2(660f, 780f));
            chooser = dialog;
            var body = dialog.Body;
            // Taller than the window with the banner: a scroll view (squeezed into it, the cards' texts overlapped).
            var viewport = Ui.Rect("Viewport", body).Fill();
            viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var scroll = Ui.Rect("Ways", viewport);
            scroll.anchorMin = new Vector2(0f, 1f);
            scroll.anchorMax = new Vector2(1f, 1f);
            scroll.pivot = new Vector2(0.5f, 1f);
            scroll.sizeDelta = Vector2.zero;
            Ui.Column(scroll, 10f, new RectOffset(0, 6, 0, 6));
            scroll.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var scrolling = viewport.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            scrolling.viewport = viewport;
            scrolling.content = scroll;
            scrolling.horizontal = false;
            scrolling.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scrolling.scrollSensitivity = 30f;
            ComingSoon(scroll);

            Card(scroll, "SOLIDWORKS", OnWindows
                    ? "Parts read straight from SOLIDWORKS (" + (CadImporter.MatesReady ? "with its mates" : "its mates: coming soon") + "). Open the robot's assembly in it, or choose the file."
                    : "Needs Windows (SOLIDWORKS runs only there): save the assembly as a glTF and choose it below.",
                OnWindows ? new (string, Action, bool)[] {
                    ("Read the open assembly", () => Bridge.Begin("solidworks", "SOLIDWORKS"), true),
                    ("Choose a .SLDASM…", () => ChooseFor("SOLIDWORKS assembly", "sldasm", "SOLIDWORKS"), false),
                } : Array.Empty<(string, Action, bool)>());

            Card(scroll, "Inventor", OnWindows
                    ? "Parts read straight from Inventor (signed in to Autodesk" + (CadImporter.MatesReady ? ", with its constraints" : "; its constraints: coming soon") + "). Open the assembly in it, or choose the file."
                    : "Needs Windows (Inventor runs only there): save the assembly as a glTF and choose it below.",
                OnWindows ? new (string, Action, bool)[] {
                    ("Read the open assembly", () => Bridge.Begin("inventor", "Inventor"), true),
                    ("Choose an .iam…", () => ChooseFor("Inventor assembly", "iam", "Inventor"), false),
                } : Array.Empty<(string, Action, bool)>());

            var fusionText = !FusionFound
                ? "Fusion wasn't found on this computer: open Fusion once, then come back here."
                : FusionSetUp
                    ? "Ready. In Fusion, with the robot open: Utilities > Add-ins > Scripts and Add-ins (Shift+S) > ProtobotExport > Run. It comes in here by itself."
                    : "Set up once (adds a script to Fusion). Then in Fusion: Utilities > Add-ins > Scripts and Add-ins (Shift+S) > ProtobotExport > Run.";
            var fusionButtons = new List<(string, Action, bool)>();
            if (FusionFound) fusionButtons.Add((FusionSetUp ? "Set up again" : File.Exists(FusionScriptPath) ? "Update the Fusion script" : "Set up Fusion", AskSetUpFusion, !FusionSetUp));
            fusionButtons.Add(("Open a .pbcad…", () => ChooseFor("Protobot CAD export", CadAssembly.Extension, null), false));
            Card(scroll, "Fusion", fusionText, fusionButtons.ToArray());

            Card(scroll, "Onshape or any other CAD file", "A glTF/GLB, 3MF or OBJ (Onshape: right-click the Assembly tab > Export > glTF). No mates in these: parts are held where they touch.",
                new (string, Action, bool)[] { ("Choose a file…", () => {
                    Close();
                    CadImporter.ChooseFile();
                }, true) });
        }

        private static void Close() {
            if (chooser != null) chooser.Close();
            chooser = null;
        }

        /// <summary>V2 (build 138): the import is an early beta; what's coming next, so players know what to look forward to.</summary>
        public static string ComingSoonText => (CadImporter.MatesReady ? "" : "mates and constraints from your CAD program · ")
            + (CadImporter.GuessReady ? "" : "screws worked out from holes that line up · ")
            + "Onshape straight from your account (with its mates) · STEP files opened in Protobot · "
            + "parts you drilled or cut on an angle recognized · four-bars and linkages in the mechanism check";

        private static void ComingSoon(RectTransform parent) {
            var banner = Ui.Rect("Coming soon", parent);
            var fill = Ui.Image(banner, "Fill", new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.16f), Theme.Radius);
            fill.rectTransform.Fill();
            fill.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            Ui.Column(banner, 3f, new RectOffset(14, 14, 9, 10));
            var title = Ui.Text(banner, "Title", "Early beta · coming soon", Theme.FontBody + 1f, Theme.Accent, Theme.Medium);
            title.textWrappingMode = TextWrappingModes.Normal;
            title.overflowMode = TextOverflowModes.Overflow;
            var words = Ui.Text(banner, "Text", "Importing from CAD is new: check your robot after importing and report anything it got wrong "
                + "(the import window has a Report button). On the way: " + ComingSoonText + ".", Theme.FontBody - 1f, Theme.Text);
            words.textWrappingMode = TextWrappingModes.Normal;
            words.overflowMode = TextOverflowModes.Overflow;
        }

        private static void Card(RectTransform parent, string title, string text, (string label, Action action, bool accent)[] buttons) {
            // A plain rect laid out by its contents, the rounded fill behind it out of the layout (a rounded Image
            // reports its sprite's 66 px as a size).
            var card = Ui.Rect(title, parent);
            var fill = Ui.Image(card, "Fill", Theme.PanelRaised, Theme.Radius);
            fill.rectTransform.Fill();
            fill.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().ignoreLayout = true;
            Ui.Column(card, 6f, new RectOffset(14, 14, 10, 12));
            Ui.Text(card, "Title", title, Theme.FontBody + 2f, Theme.Text, Theme.Medium).Size(-1, 22);
            var words = Ui.Text(card, "Text", text, Theme.FontBody, Theme.TextDim);
            words.textWrappingMode = TextWrappingModes.Normal;
            words.overflowMode = TextOverflowModes.Overflow;
            if (buttons.Length == 0) return;
            var row = Ui.Rect("Buttons", card);
            Ui.Row(row, 8f);
            row.Size(-1, 32);
            foreach (var (label, action, accent) in buttons) Ui.Button(row, label, label, action, accent).Size(-1, 30);
        }

        /// <summary>Reads a .SLDASM or .iam through its program.</summary>
        public static void ReadAssembly(string path) {
            var extension = Path.GetExtension(path).TrimStart('.').ToLowerInvariant();
            if (!OnWindows) {
                Interface.Interface.Say("Reading " + (extension == "iam" ? "Inventor" : "SOLIDWORKS") + " files needs Windows: export the assembly as a glTF", false);
                return;
            }
            Bridge.Begin(path, extension == "iam" ? "Inventor" : "SOLIDWORKS");
        }

        private static void ChooseFor(string kind, string extension, string program) {
            var paths = StandaloneFileBrowser.OpenFilePanel("Choose the robot's " + kind, extension == CadAssembly.Extension && Directory.Exists(ExportFolder) ? ExportFolder : "", new[] { new ExtensionFilter(kind, extension) }, false);
            TextInput.AfterFileWindow();
            if (paths == null || paths.Length == 0 || string.IsNullOrEmpty(paths[0])) return;
            if (program == null) {
                Close();
                CadImporter.Open(paths[0]);
            }
            else Bridge.Begin(paths[0], program);
        }

        private static void AskSetUpFusion() {
            var ask = Dialog.Open("Set up Fusion", new Vector2(520f, 260f));
            var words = Ui.Text(ask.Body, "Text", "Protobot will add a script called ProtobotExport to Fusion's scripts folder:\n" + Path.GetDirectoryName(FusionScriptPath)
                                                   + "\n\nIt only reads the design you have open and saves it for Protobot. You can remove it from Fusion's Scripts and Add-ins window at any time.",
                                Theme.FontBody, Theme.Text);
            words.rectTransform.Fill();
            words.alignment = TextAlignmentOptions.TopLeft;
            words.textWrappingMode = TextWrappingModes.Normal;
            Ui.Button(ask.Footer, "Cancel", "Cancel", ask.Close);
            Ui.Button(ask.Footer, "Add", "Add the script", () => {
                ask.Close();
                if (!SetUpFusion(out var error)) {
                    Interface.Interface.Say("Couldn't add the script to Fusion: " + error, false);
                    return;
                }
                Open();   // shows the steps
            }, true);
        }

        // ------------------------------------------------------------------ reading through SOLIDWORKS / Inventor

        /// <summary>Runs ProtobotCadBridge.exe (input: "solidworks", "inventor" or an assembly file) and imports what it
        /// writes; a small window shows its progress.</summary>
        private class Bridge : MonoBehaviour {
            private Process process;
            private readonly ConcurrentQueue<string> lines = new();
            private Dialog window;

            public static void Begin(string input, string program) {
                if (!File.Exists(BridgePath)) {
                    Interface.Interface.Say("The CAD reader is missing from this copy of Protobot (CadBridge folder): reinstall Protobot", false);
                    return;
                }
                if (FindAnyObjectByType<Bridge>() != null) {
                    Interface.Interface.Say("Protobot is already reading an assembly", false);
                    return;
                }
                Close();
                CadLog.Begin("read the open assembly in " + program);   // V2 (build 138): troubleshooting log
                var host = new GameObject("CAD Bridge").AddComponent<Bridge>();
                host.StartCoroutine(host.Run(input, program));
            }

            private IEnumerator Run(string input, string program) {
                window = Dialog.Open("Reading from " + program, new Vector2(520f, 220f));
                var status = Ui.Text(window.Body, "Status", "Starting " + program + "…", Theme.FontBody, Theme.Text);
                status.rectTransform.Fill();
                status.alignment = TextAlignmentOptions.TopLeft;
                status.textWrappingMode = TextWrappingModes.Normal;
                var output = Path.Combine(Application.temporaryCachePath, "CAD", "assembly-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".pbcad");
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                try {
                    var info = new ProcessStartInfo(BridgePath, Quote(input) + " " + Quote(output)) {
                        UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    };
                    process = new Process { StartInfo = info, EnableRaisingEvents = true };
                    process.OutputDataReceived += (_, e) => { if (e.Data != null) lines.Enqueue(e.Data); };
                    process.ErrorDataReceived += (_, e) => { if (e.Data != null && !e.Data.StartsWith("DEBUG")) lines.Enqueue("LOG " + e.Data); };
                    process.Start();
                    process.BeginOutputReadLine();
                    process.BeginErrorReadLine();
                }
                catch (Exception e) {
                    CadLog.Error("starting the CAD reader", e);
                    status.text = "Couldn't start the CAD reader: " + e.Message;
                    process = null;
                    Destroy(gameObject);
                    yield break;
                }
                string done = null, error = null;
                var started = Time.realtimeSinceStartup;
                while (done == null && error == null) {
                    if (window == null) {   // closed: stop reading
                        Stop();
                        Destroy(gameObject);
                        yield break;
                    }
                    while (lines.TryDequeue(out var line)) {
                        if (line.StartsWith("PROGRESS ")) {
                            status.text = line.Substring(9);
                            if (!line.Contains("part ") || line.EndsWith("0")) CadLog.Line(program + ": " + line.Substring(9));
                        }
                        else if (line.StartsWith("DONE ")) done = line.Substring(5).Trim();
                        else if (line.StartsWith("ERROR ")) error = line.Substring(6).Trim();
                        else if (line.StartsWith("LOG ")) CadLog.Line(program + " reader: " + line.Substring(4));
                    }
                    if (done == null && error == null && process.HasExited) {
                        yield return null;
                        while (lines.TryDequeue(out var line)) {
                            if (line.StartsWith("DONE ")) done = line.Substring(5).Trim();
                            else if (line.StartsWith("ERROR ")) error = line.Substring(6).Trim();
                        }
                        if (done == null && error == null) error = "The CAD reader stopped without saying why";
                    }
                    if (Time.realtimeSinceStartup - started > 1800f) error = "Reading took over half an hour: stopped";
                    yield return null;
                }
                Stop();
                CadLog.Line(program + " reader " + (error != null ? "failed: " + error : "done in " + CadLog.F(Time.realtimeSinceStartup - started) + " s: " + Path.GetFileName(done)));
                if (error != null) {
                    status.text = error;
                    Destroy(gameObject);
                    yield break;
                }
                window.Close();
                Destroy(gameObject);
                CadImporter.Open(done);
            }

            private static string Quote(string s) => "\"" + s.Replace("\"", "") + "\"";

            private void Stop() {
                try { if (process != null && !process.HasExited) process.Kill(); }
                catch { }
                process = null;
            }

            private void OnDestroy() => Stop();
        }

        // ------------------------------------------------------------------ Fusion's exports

        /// <summary>Watches the export folder once Fusion is set up: a file Fusion's script saves is imported (at once
        /// while the import window is open, else after asking).</summary>
        private class FusionWatcher : MonoBehaviour {
            private static FusionWatcher instance;
            private DateTime since;
            private readonly Dictionary<string, long> sizes = new();
            private float next;

            [RuntimeInitializeOnLoadMethod]
            private static void Install() {
                if (PlayerPrefs.GetInt(FusionSetUpPref, 0) == 1) Watch();
            }

            public static void Watch() {
                if (instance != null) return;
                var go = new GameObject("Fusion Exports") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<FusionWatcher>();
                instance.since = DateTime.Now;
            }

            private void Update() {
                if (Time.unscaledTime < next) return;
                next = Time.unscaledTime + 1.5f;
                string[] files;
                try {
                    if (!Directory.Exists(ExportFolder)) return;
                    files = Directory.GetFiles(ExportFolder, "*." + CadAssembly.Extension);
                }
                catch { return; }
                foreach (var file in files) {
                    DateTime written;
                    long size;
                    try {
                        var info = new FileInfo(file);
                        written = info.LastWriteTime;
                        size = info.Length;
                    }
                    catch { continue; }
                    if (written <= since) continue;
                    // Wait until it's stopped growing (Fusion writes it as .part and renames it: this is extra care).
                    if (!sizes.TryGetValue(file, out var last) || last != size) {
                        sizes[file] = size;
                        continue;
                    }
                    sizes.Remove(file);
                    since = written;
                    Arrived(file);
                    return;
                }
            }

            private static void Arrived(string file) {
                Debug.Log("[CadImport] Fusion saved " + Path.GetFileName(file) + " (" + new FileInfo(file).Length / 1024 + " KB)");
                if (ChooserOpen) {
                    Close();
                    CadImporter.Open(file);
                    return;
                }
                var ask = Dialog.Open("From Fusion", new Vector2(460f, 200f));
                var words = Ui.Text(ask.Body, "Text", "Fusion saved \"" + Path.GetFileNameWithoutExtension(file) + "\" for Protobot. Import it now?", Theme.FontBody, Theme.Text);
                words.rectTransform.Fill();
                words.alignment = TextAlignmentOptions.TopLeft;
                words.textWrappingMode = TextWrappingModes.Normal;
                Ui.Button(ask.Footer, "Later", "Not now", ask.Close);
                Ui.Button(ask.Footer, "Import", "Import", () => {
                    ask.Close();
                    CadImporter.Open(file);
                }, true);
            }
        }
    }
}
