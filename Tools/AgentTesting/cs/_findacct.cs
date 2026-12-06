// Finds accounts whose username contains Temp/findacct_q.txt (Player Management admin API, every page). Result in Temp/findacct.txt.
var q = System.IO.File.ReadAllText("Temp/findacct_q.txt").Trim().ToLowerInvariant();
var project = UnityEditor.CloudProjectSettings.projectId;
var outPath = System.IO.Path.GetFullPath("Temp/findacct.txt");
System.IO.File.WriteAllText(outPath, "working");
var tokenTask = new Unity.Services.Core.Editor.AccessTokens().GetServicesGatewayTokenAsync();
System.Threading.Tasks.Task.Run(async () => {
    var log = new System.Text.StringBuilder(); int n = 0;
    try {
        var http = new System.Net.Http.HttpClient();
        http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", await tokenTask);
        string after = null; var url = "https://services.api.unity.com/player-identity/v1/projects/" + project + "/users?limit=100";
        for (int page = 0; page < 200; page++) {
            var text = await (await http.GetAsync(after == null ? url : url + "&after=" + System.Uri.EscapeDataString(after))).Content.ReadAsStringAsync();
            var json = Newtonsoft.Json.Linq.JObject.Parse(text);
            var results = json["results"] as Newtonsoft.Json.Linq.JArray;
            if (results == null || results.Count == 0) break;
            foreach (var u in results) { n++; var name = u["usernamePasswordLoginMetadata"]?["username"]?.ToString(); if (name != null && name.ToLowerInvariant().Contains(q)) log.AppendLine(u["id"] + " " + name); }
            after = json["next"]?.ToString(); if (string.IsNullOrEmpty(after)) break;
        }
        log.AppendLine("checked " + n);
    } catch (System.Exception e) { log.AppendLine("error " + e.Message); }
    System.IO.File.WriteAllText(outPath, log.ToString());
});
return "started";
