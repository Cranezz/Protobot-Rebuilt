using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Protobot.Builds {
    // V2 (build 217): updates on a Mac. Velopack can only package a Mac app on a Mac, so this does it with the release's own
    // ProtobotRebuiltV2-mac.zip: asks GitHub for the newest release, downloads its zip, checks it against the SHA-256 GitHub
    // lists for it, unpacks it beside the app and, once Protobot has closed, a small shell script swaps the whole app for the
    // new one and opens it. An app is never changed in place (its signature would break), and if the swap fails the script
    // puts the old app back; the next start says so (AfterUpdate).
    // An app opened straight from Downloads runs from a hidden read-only copy (App Translocation): it can't replace itself,
    // so Problem asks to move it to Applications first.
    public static class MacUpdate {
        private const string Latest = "https://api.github.com/repos/Cranezz/Protobot-Rebuilt/releases/latest";
        private const string ZipName = "ProtobotRebuiltV2-mac.zip";

        [Serializable] private class Release { public string tag_name, body; public Asset[] assets; }
        [Serializable] private class Asset { public string name, browser_download_url, digest; public long size; }

        public class Info {
            public int Build;
            public string Version, Notes, Url, Sha256;
            public long Bytes;
        }

        private static string Bundle => Path.GetDirectoryName(Application.dataPath);   // ".../Protobot Rebuilt V2.app" (dataPath: its Contents)
        private static string Home => Path.GetDirectoryName(Bundle);
        private static string Staging => Path.Combine(Home, ".Protobot update");   // beside the app: a move there is a rename, never a copy
        private static string Work => Path.Combine(Application.persistentDataPath, "Update");
        private static string ResultFile => Path.Combine(Work, "result.txt");

        /// <summary>Why this copy can't replace itself (null: it can).</summary>
        public static string Problem() {
            if (Application.dataPath.Contains("/AppTranslocation/"))
                return "macOS is running Protobot from a temporary copy, so it can't update itself. Quit Protobot, move it to your Applications folder in Finder, and open it from there.";
            if (!Bundle.EndsWith(".app")) return "Protobot can't find its own app, so it can't update itself. Download the new version from the releases page.";
            try {
                Directory.CreateDirectory(Staging);
                var probe = Path.Combine(Staging, "probe");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                Directory.Delete(Staging, true);
                return null;
            }
            catch (Exception e) {
                Debug.LogWarning("V2: Mac update: can't write beside the app: " + e.Message);
                return "Protobot isn't allowed to change the folder it's in, so it can't update itself. Download the new version from the releases page.";
            }
        }

        /// <summary>The newest release's Mac app when it's newer than this one, else null (also while a new release has no
        /// Mac zip yet: it's uploaded a few minutes after the Windows files). `folder`: tests, a folder with release.json.</summary>
        public static async Task<Info> Check(string folder) {
            using var request = UnityWebRequest.Get(folder != null ? new Uri(Path.Combine(folder, "release.json")).AbsoluteUri : Latest);
            request.timeout = 20;
            if (folder == null) request.SetRequestHeader("Accept", "application/vnd.github+json");
            await Send(request, null, CancellationToken.None);
            var release = JsonUtility.FromJson<Release>(request.downloadHandler.text);
            var tag = release?.tag_name ?? "";
            if (!int.TryParse(tag.Substring(tag.LastIndexOf('.') + 1), out var build) || build <= BuildInfo.Build) return null;
            var zip = release.assets?.FirstOrDefault(a => a.name == ZipName);
            if (zip == null || string.IsNullOrEmpty(zip.digest) || !zip.digest.StartsWith("sha256:")) {
                Debug.Log("[Updater] build " + build + " has no Mac app yet");
                return null;
            }
            return new Info { Build = build, Version = tag.TrimStart('v'), Notes = NotesOf(release.body), Url = zip.browser_download_url, Sha256 = zip.digest.Substring(7), Bytes = zip.size };
        }

        // The release page's text without its standing intro and download table (tidy_release.py's markers).
        private static string NotesOf(string body) {
            if (body == null) return "";
            const string from = "<!-- /discord -->", to = "<!-- downloads -->";
            var i = body.IndexOf(from, StringComparison.Ordinal);
            if (i >= 0) body = body.Substring(i + from.Length);
            i = body.IndexOf(to, StringComparison.Ordinal);
            return i >= 0 ? body.Substring(0, i) : body;
        }

        private static async Task Send(UnityWebRequest request, Action<int> progress, CancellationToken cancel) {
            var sending = request.SendWebRequest();
            while (!sending.isDone) {
                if (cancel.IsCancellationRequested) {
                    request.Abort();
                    throw new OperationCanceledException();
                }
                progress?.Invoke(Mathf.Clamp((int)(request.downloadProgress * 100f), 0, 99));
                await Task.Yield();
            }
            cancel.ThrowIfCancellationRequested();
            if (request.result != UnityWebRequest.Result.Success) throw new IOException(request.error);
        }

        /// <summary>Downloads, checks and unpacks the new app into Staging. `stage` says what it's doing after the download.</summary>
        public static async Task Download(Info info, Action<int> progress, Action<string> stage, CancellationToken cancel) {
            Directory.CreateDirectory(Work);
            var zip = Path.Combine(Work, ZipName);
            string staging = Staging, bundle = Bundle;   // (Application's paths are for the main thread only)
            try {
                using (var request = new UnityWebRequest(info.Url, UnityWebRequest.kHttpVerbGET, new DownloadHandlerFile(zip) { removeFileOnAbort = true }, null))
                    await Send(request, progress, cancel);
                progress(100);
                stage("Checking the download…");
                await Task.Run(() => {
                    using (var sha = SHA256.Create())
                    using (var file = File.OpenRead(zip)) {
                        var got = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "").ToLowerInvariant();
                        if (got != info.Sha256.ToLowerInvariant()) throw new IOException("the file arrived damaged, try again");
                    }
                }, cancel);
                stage("Unpacking…");
                await Task.Run(() => {
                    if (Directory.Exists(staging)) Directory.Delete(staging, true);
                    Directory.CreateDirectory(staging);
                    Run("/usr/bin/ditto", "-x -k " + Quoted(zip) + " " + Quoted(staging));
                    var app = Directory.GetDirectories(staging, "*.app").FirstOrDefault() ?? throw new IOException("there's no app in the download");
                    var plist = Path.Combine(app, "Contents", "Info.plist");
                    if (!File.Exists(plist) || !File.ReadAllText(plist).Contains("build " + info.Build + "<")) throw new IOException("the download isn't build " + info.Build);
                    Directory.Move(app, Path.Combine(staging, "new.app"));
                }, cancel);
                cancel.ThrowIfCancellationRequested();
            }
            catch (Exception) {
                try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch (Exception) { }
                throw;
            }
            finally {
                try { File.Delete(zip); } catch (Exception) { }
            }
        }

        private static string Quoted(string path) => "\"" + path.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        private static void Run(string program, string arguments) {
            using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(program, arguments) { UseShellExecute = false, RedirectStandardError = true, CreateNoWindow = true });
            var error = p.StandardError.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode != 0) throw new IOException(Path.GetFileName(program) + ": " + error.Trim());
        }

        // $1 this app's process, $2 the app, $3 the staging folder, $4 the result file, then what to pass on to the new app.
        // The old app is only deleted once the new one is in its place.
        private const string Swap = @"#!/bin/sh
pid=$1; app=$2; staging=$3; result=$4; shift 4
n=0
while kill -0 ""$pid"" 2>/dev/null; do
  n=$((n+1))
  if [ $n -gt 300 ]; then echo 'failed: Protobot did not close' > ""$result""; exit 1; fi
  sleep 0.2
done
if error=$(mv ""$app"" ""$staging/old.app"" 2>&1); then
  if error=$(mv ""$staging/new.app"" ""$app"" 2>&1); then
    echo 'installed' > ""$result""
  else
    echo ""failed: $error"" > ""$result""
    rm -rf ""$app""; mv ""$staging/old.app"" ""$app""
  fi
else
  echo ""failed: $error"" > ""$result""
fi
if [ -d ""$app"" ]; then rm -rf ""$staging""; fi
if [ $# -gt 0 ]; then open -n ""$app"" --args ""$@""; else open -n ""$app""; fi
";

        /// <summary>Starts the script that swaps the apps; Protobot has to quit right after.</summary>
        public static void Install() {
            Directory.CreateDirectory(Work);
            if (File.Exists(ResultFile)) File.Delete(ResultFile);
            var script = Path.Combine(Work, "swap.sh");
            File.WriteAllText(script, Swap.Replace("\r\n", "\n"));
            var args = string.Join(" ", new[] { script, System.Diagnostics.Process.GetCurrentProcess().Id.ToString(), Bundle, Staging, ResultFile }
                .Concat(Updater.PassedOn()).Select(Quoted));
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/nohup", "/bin/sh " + args) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = "/" });
        }

        /// <summary>At start: how the last update went (null: none, or it's installed). Read once.</summary>
        public static string AfterUpdate() {
            try {
                if (!File.Exists(ResultFile)) return null;
                var result = File.ReadAllText(ResultFile).Trim();
                File.Delete(ResultFile);
                Debug.Log("[Updater] the last update: " + result);
                return result.StartsWith("failed") ? "The update couldn't be installed, so this is still the old version. Download the new one from the releases page." : null;
            }
            catch (Exception e) {
                Debug.LogWarning("V2: Mac update result: " + e.Message);
                return null;
            }
        }
    }
}
