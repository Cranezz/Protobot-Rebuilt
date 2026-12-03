using UnityEditor;

namespace Protobot.EditorTools {
    // V2 (build 134): Tools > Protobot > Check Every Part: makes every part and checks it against its standard
    // (Builds/PartChecker); the report is Docs/Part check results.md. The parts need the app running: Play mode.
    public static class PartCheckMenu {
        [MenuItem("Tools/Protobot/Check Every Part")]
        private static void Check() {
            if (!EditorApplication.isPlaying) {
                EditorUtility.DisplayDialog("Check Every Part", "Enter Play mode first (the parts are made by the running app), then choose this again.", "OK");
                return;
            }
            Builds.PartChecker.Run();
        }
    }
}
