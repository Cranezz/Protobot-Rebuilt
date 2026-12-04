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

        // V2 (CAD import): measures every part's shape into Resources/Parts/Signatures.json (Play mode).
        [MenuItem("Tools/Protobot/Bake Part Shapes (CAD import)")]
        private static void BakeShapes() {
            if (!EditorApplication.isPlaying) {
                EditorUtility.DisplayDialog("Bake Part Shapes", "Enter Play mode first (the parts are made by the running app), then choose this again.", "OK");
                return;
            }
            CadImport.PartSignatures.Bake();
        }
    }
}
