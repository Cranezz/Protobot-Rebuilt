// Compares Online/Cosmetics.cs with Cloud Code Locker.js: item ids and rarities, odds, duplicate refunds, case prices.
// Returns "ok N items" or the differences.
var js = System.IO.File.ReadAllText("Assets/Protobot/Cloud/Locker.js");
var problems = new System.Collections.Generic.List<string>();
var rarities = new[] { "common", "rare", "epic", "legendary", "mythic" };
var server = new System.Collections.Generic.Dictionary<string, string>();
foreach (var r in rarities) {
    var m = System.Text.RegularExpressions.Regex.Match(js, @"\n\s*" + r + @":\s*\[([^\]]*)\]");
    if (!m.Success) { problems.Add("no " + r + " list in Locker.js"); continue; }
    foreach (System.Text.RegularExpressions.Match id in System.Text.RegularExpressions.Regex.Matches(m.Groups[1].Value, "\"([^\"]+)\"")) {
        if (server.ContainsKey(id.Groups[1].Value)) problems.Add("twice on the server: " + id.Groups[1].Value);
        server[id.Groups[1].Value] = r;
    }
}
foreach (var item in Protobot.Online.Cosmetics.All) {
    var r = rarities[(int)item.rarity];
    if (!server.TryGetValue(item.id, out var sr)) problems.Add("not on the server: " + item.id);
    else if (sr != r) problems.Add(item.id + ": app " + r + ", server " + sr);
    var kind = item.id.Split('.')[0];
    var want = item.kind.ToString().ToLowerInvariant();
    if (kind != want) problems.Add(item.id + ": id says " + kind + ", kind " + want);
}
foreach (var id in server.Keys) if (Protobot.Online.Cosmetics.Find(id) == null) problems.Add("not in the app: " + id);
System.Func<string, string> Nums = name => { var m = System.Text.RegularExpressions.Regex.Match(js, "const " + name + @" = \{([^}]*)\}"); return m.Success ? string.Join(",", System.Linq.Enumerable.Select(System.Text.RegularExpressions.Regex.Matches(m.Groups[1].Value, @":\s*(\d+)"), x => ((System.Text.RegularExpressions.Match)x).Groups[1].Value)) : "?"; };
if (Nums("ODDS") != string.Join(",", Protobot.Online.Cosmetics.Odds)) problems.Add("odds: server " + Nums("ODDS"));
if (Nums("DUPLICATE") != string.Join(",", Protobot.Online.Cosmetics.DuplicateGears)) problems.Add("refunds: server " + Nums("DUPLICATE"));
foreach (var c in Protobot.Online.Cosmetics.Cases) {
    var m = System.Text.RegularExpressions.Regex.Match(js, @"\n\s*" + c.id + @":\s*\{[^}]*price:\s*(\d+)[^}]*kinds:\s*(null|\[[^\]]*\])[^}]*odds:\s*\[([^\]]*)\]");
    if (!m.Success) { problems.Add("case not on the server: " + c.id); continue; }
    if (m.Groups[1].Value != c.price.ToString()) problems.Add(c.id + " price: server " + m.Groups[1].Value + ", app " + c.price);
    var kinds = c.kinds == null ? "null" : "[" + string.Join(", ", System.Linq.Enumerable.Select(c.kinds, k => "\"" + k.ToString().ToLowerInvariant() + "\"")) + "]";
    if (m.Groups[2].Value != kinds) problems.Add(c.id + " kinds: server " + m.Groups[2].Value + ", app " + kinds);
    var odds = string.Join(",", System.Linq.Enumerable.Select(m.Groups[3].Value.Split(','), x => x.Trim()));
    if (odds != string.Join(",", c.odds)) problems.Add(c.id + " odds: server " + odds + ", app " + string.Join(",", c.odds));
    if (System.Linq.Enumerable.Sum(c.odds) != 100) problems.Add(c.id + " odds don't add up to 100");
}
return problems.Count == 0 ? "ok " + server.Count + " items, " + Protobot.Online.Cosmetics.Cases.Length + " cases" : string.Join("\n", problems);
