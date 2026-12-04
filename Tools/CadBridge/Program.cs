using System;
using System.IO;

namespace ProtobotCadBridge {
    /// <summary>ProtobotCadBridge.exe INPUT OUTPUT.pbcad: reads a SolidWorks (.sldasm) or Inventor (.iam) assembly with
    /// the program installed on this computer and writes Protobot's CAD file (parts, meshes, mates).
    /// INPUT "solidworks" / "inventor": the assembly open in that program now. Progress lines on stdout ("PROGRESS text"),
    /// the result as "DONE path" or "ERROR text" (exit code 1).</summary>
    public static class Program {
        [STAThread]
        public static int Main(string[] args) {
            if (args.Length < 2) {
                Console.WriteLine("ERROR usage: ProtobotCadBridge INPUT OUTPUT.pbcad");
                return 1;
            }
            var input = args[0];
            var output = args[1];
            void Progress(string text) {
                Console.WriteLine("PROGRESS " + text);
                Console.Out.Flush();
            }
            try {
                Pbcad file;
                var lower = input.ToLowerInvariant();
                if (lower == "solidworks") file = SolidWorksReader.Read(null, true, Progress);
                else if (lower == "inventor") file = InventorReader.Read(null, true, Progress);
                else {
                    if (!File.Exists(input)) throw new Exception("there's no file at " + input);
                    var extension = Path.GetExtension(input).ToLowerInvariant();
                    if (extension == ".sldasm") file = SolidWorksReader.Read(Path.GetFullPath(input), false, Progress);
                    else if (extension == ".iam") file = InventorReader.Read(Path.GetFullPath(input), false, Progress);
                    else throw new Exception(extension + " isn't an assembly this reads (SolidWorks .sldasm, Inventor .iam)");
                }
                Progress("Writing " + file.Parts.Count + " parts, " + file.Mates.Count + " mates…");
                file.Write(output);
                Console.WriteLine("DONE " + output);
                return 0;
            }
            catch (Exception e) {
                var inner = e;
                while (inner.InnerException != null) inner = inner.InnerException;
                Console.WriteLine("ERROR " + inner.Message.Replace('\n', ' '));
                Console.Error.WriteLine(e);
                return 1;
            }
        }
    }
}
