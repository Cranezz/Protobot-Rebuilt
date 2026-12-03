// Edit mode: GETs (or POSTs a body) admin API paths listed in Temp/admget.txt (one per line: "GET path" or "POST path|json"),
// {p} = project, {e} = environment. Result in Temp/admget_out.txt.
var project = UnityEditor.CloudProjectSettings.projectId;
var env = Unity.Services.Core.Editor.Environments.EnvironmentsApi.Instance.ActiveEnvironmentId;
var lines = System.IO.File.ReadAllLines("Temp/admget.txt");
var outPath = System.IO.Path.GetFullPath("Temp/admget_out.txt");
System.IO.File.WriteAllText(outPath, "working");
var gatewayTask = new Unity.Services.Core.Editor.AccessTokens().GetServicesGatewayTokenAsync();
System.Threading.Tasks.Task.Run(async () => {
    var log = new System.Text.StringBuilder();
    try {
        var bearer = await gatewayTask;
        using (var http = new System.Net.Http.HttpClient()) {
            http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearer);
            foreach (var raw in lines) {
                if (raw.Trim().Length == 0) continue;
                var sp = raw.IndexOf(' ');
                var verb = raw.Substring(0, sp);
                var rest = raw.Substring(sp + 1).Replace("{p}", project).Replace("{e}", env.ToString());
                var bar = rest.IndexOf('|');
                var path = bar >= 0 ? rest.Substring(0, bar) : rest;
                var body = bar >= 0 ? rest.Substring(bar + 1) : null;
                var url = path.StartsWith("http") ? path : "https://services.api.unity.com" + path;
                System.Net.Http.HttpResponseMessage r;
                if (verb == "GET") r = await http.GetAsync(url);
                else r = await http.SendAsync(new System.Net.Http.HttpRequestMessage(new System.Net.Http.HttpMethod(verb), url) { Content = new System.Net.Http.StringContent(body ?? "{}", System.Text.Encoding.UTF8, "application/json") });
                log.AppendLine("@@@@ " + verb + " " + path + " -> " + (int)r.StatusCode);
                log.AppendLine(await r.Content.ReadAsStringAsync());
            }
        }
    }
    catch (System.Exception e) { log.AppendLine("error " + e.GetType().Name + ": " + e.Message); }
    System.IO.File.WriteAllText(outPath, log.ToString());
});
return "started";
