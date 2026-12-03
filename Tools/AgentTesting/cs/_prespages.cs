// Edit mode: pages through private custom "presence" like Presence.js's Count; result Temp/prespages.txt.
var project = UnityEditor.CloudProjectSettings.projectId;
var env = Unity.Services.Core.Editor.Environments.EnvironmentsApi.Instance.ActiveEnvironmentId;
var outPath = System.IO.Path.GetFullPath("Temp/prespages.txt");
System.IO.File.WriteAllText(outPath, "working");
var gatewayTask = new Unity.Services.Core.Editor.AccessTokens().GetServicesGatewayTokenAsync();
System.Threading.Tasks.Task.Run(async () => {
    var log = new System.Text.StringBuilder();
    try {
        var bearer = await gatewayTask;
        using (var http = new System.Net.Http.HttpClient()) {
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
            string after = null; var pages = 0; var total = 0;
            var now = System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var online = 0; var created = new System.Collections.Generic.List<string>();
            do {
                var url = "https://services.api.unity.com/cloud-save/v1/data/projects/" + project + "/environments/" + env + "/custom/presence/private/items" + (after != null ? "?after=" + after : "");
                var r = await http.GetAsync(url);
                var body = await r.Content.ReadAsStringAsync();
                var j = Newtonsoft.Json.Linq.JObject.Parse(body);
                foreach (var it in j["results"]) { total++; var v = (double)it["value"]; if (now - v < 150000) online++; created.Add((string)it["created"]["date"]); }
                var next = (string)j["links"]["next"];
                log.AppendLine("page " + pages + " " + (int)r.StatusCode + " items " + j["results"].Count() + " next " + (next ?? "none"));
                after = next == null ? null : System.Web.HttpUtility.ParseQueryString(new System.Uri("https://x" + next).Query)["after"];
                pages++;
            } while (after != null && pages < 50);
            created.Sort();
            log.AppendLine("total " + total + " online " + online + "; the 20th/21st created " + (created.Count > 20 ? created[19] + " / " + created[20] : "-"));
        }
    }
    catch (System.Exception e) { log.AppendLine("error " + e.GetType().Name + ": " + e.Message); }
    System.IO.File.WriteAllText(outPath, log.ToString());
});
return "started";
