using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Protobot.EditorTools {
    /// <summary>V2 (CAD import with mates): a Windows build carries the SOLIDWORKS/Inventor reader
    /// (Tools/CadBridge, built with `dotnet build -c Release -o out`) in a CadBridge folder next to the app
    /// (`CadImport.CadSources.BridgePath`).</summary>
    public class CadBridgeCopy : IPostprocessBuildWithReport {
        public int callbackOrder => 10;

        public void OnPostprocessBuild(BuildReport report) {
            if (report.summary.platform is not (BuildTarget.StandaloneWindows or BuildTarget.StandaloneWindows64)) return;
            var from = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "CadBridge", "out"));
            var to = Path.Combine(Path.GetDirectoryName(report.summary.outputPath) ?? "", "CadBridge");
            var exe = Path.Combine(from, "ProtobotCadBridge.exe");
            if (!File.Exists(exe)) {
                Debug.LogWarning("CAD reader not built (Tools/CadBridge: dotnet build -c Release -o out): SOLIDWORKS/Inventor import won't work in this build");
                return;
            }
            Directory.CreateDirectory(to);
            foreach (var name in new[] { "ProtobotCadBridge.exe", "ProtobotCadBridge.exe.config" }) {
                var source = Path.Combine(from, name);
                if (File.Exists(source)) File.Copy(source, Path.Combine(to, name), true);
            }
        }
    }
}
