// Edit mode (build 107): the match records the Discord stats boards use (Cloud Save private custom "matches", admin API,
// the editor's sign-in). PlayerPrefs "t_sm" = "list" (default) lists them; "delete PREFIX" deletes the items whose key
// starts with PREFIX (test records: "mtest"). Result in Temp/stats_matches.txt.
var project = UnityEditor.CloudProjectSettings.projectId;
var env = Unity.Services.Core.Editor.Environments.EnvironmentsApi.Instance.ActiveEnvironmentId;
var what = UnityEngine.PlayerPrefs.GetString("t_sm", "list").Split(' ');
var outPath = System.IO.Path.GetFullPath("Temp/stats_matches.txt");
System.IO.File.WriteAllText(outPath, "working");
var gatewayTask = new Unity.Services.Core.Editor.AccessTokens().GetServicesGatewayTokenAsync();
System.Threading.Tasks.Task.Run(async () => {
    var log = new System.Text.StringBuilder();
    try {
        var bearer = await gatewayTask;
        using (var http = new System.Net.Http.HttpClient()) {
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
            var items = "https://services.api.unity.com/cloud-save/v1/data/projects/" + project + "/environments/" + env + "/custom/matches/private/items";
            var r = await http.GetAsync(items);
            var text = await r.Content.ReadAsStringAsync();
            log.AppendLine("list " + (int)r.StatusCode + " " + text);
            if (what[0] == "delete" && what.Length > 1) {
                foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, "\"key\":\"([^\"]+)\"")) {
                    var key = m.Groups[1].Value;
                    if (!key.StartsWith(what[1])) continue;
                    var d = await http.DeleteAsync(items + "/" + key);
                    log.AppendLine("delete " + key + " " + (int)d.StatusCode);
                }
            }
        }
    }
    catch (System.Exception e) { log.AppendLine("error " + e.GetType().Name + ": " + e.Message); }
    System.IO.File.WriteAllText(outPath, log.ToString());
});
return "started " + string.Join(" ", what);
