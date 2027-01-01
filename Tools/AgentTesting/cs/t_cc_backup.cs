// (read only) saves the live version of Cloud Code scripts through the admin API with the editor's sign-in:
// the names in PlayerPrefs "t_cc_names" (comma list; files Assets/Protobot/Cloud/<name>.js, parameters from its .meta).
// Shows the server's own answer (the Deployment window only says "status 0"). Result (never the token) in
// Temp/cc_backup.txt.
var project = UnityEditor.CloudProjectSettings.projectId;
var env = Unity.Services.Core.Editor.Environments.EnvironmentsApi.Instance.ActiveEnvironmentId;
var outPath = System.IO.Path.GetFullPath("Temp/cc_backup.txt");
System.IO.File.WriteAllText(outPath, "working");
var names = UnityEngine.PlayerPrefs.GetString("t_cc_names", "").Split(',');
var folder = System.IO.Path.GetFullPath("Temp/cc_backup");
System.IO.Directory.CreateDirectory(folder);
var tokenTask = new Unity.Services.Core.Editor.AccessTokens().GetServicesGatewayTokenAsync();
System.Threading.Tasks.Task.Run(async () => {
    var log = new System.Text.StringBuilder();
    try {
        var token = await tokenTask;
        var baseUrl = "https://services.api.unity.com/cloud-code/v1/projects/" + project + "/environments/" + env + "/scripts";
        using (var http = new System.Net.Http.HttpClient()) {
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            foreach (var n in names) {
                var r = await http.GetAsync(baseUrl + "/" + n.Trim());
                System.IO.File.WriteAllText(folder + "/" + n.Trim() + ".json", await r.Content.ReadAsStringAsync());
                log.AppendLine(n + " " + (int)r.StatusCode);
            }
        }
    }
    catch (System.Exception e) { log.AppendLine("error " + e.GetType().Name + ": " + e.Message); }
    System.IO.File.WriteAllText(outPath, log.ToString());
});
return "started";
