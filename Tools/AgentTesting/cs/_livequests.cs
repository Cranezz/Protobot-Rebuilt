// Play mode: the daily goals and quests against the LIVE Cloud Code, with a throwaway account in its own profile (the
// editor's player is left alone). Temp/livequests.txt says what: "go" makes the account and plays 3 runs and 3 matches a
// minute apart (about 2.5 min, result in Temp/livequests_result.txt); "delete" removes its scores, data and the account
// and goes back to the editor's player.
var what = System.IO.File.ReadAllText("Temp/livequests.txt").Trim();
var outPath = System.IO.Path.GetFullPath("Temp/livequests_result.txt");
var sb = new System.Text.StringBuilder();
System.Action<string> Say = s => { sb.AppendLine(s); System.IO.File.WriteAllText(outPath, sb.ToString()); };
var auth = Unity.Services.Authentication.AuthenticationService.Instance;
var cloud = Unity.Services.CloudCode.CloudCodeService.Instance;
System.Func<string, System.Collections.Generic.Dictionary<string, object>, System.Threading.Tasks.Task<Newtonsoft.Json.Linq.JObject>> Ask = async (name, args) =>
    Newtonsoft.Json.Linq.JObject.Parse(await cloud.CallEndpointAsync(name, args));
System.Func<System.Threading.Tasks.Task> run = async () => {
    try {
        await Protobot.Online.OnlineServices.Start();
        if (what == "go") {
            var editorPlayer = auth.PlayerId;
            auth.SignOut();
            auth.SwitchProfile("tgoals" + new System.Random().Next(1000, 9999));
            await auth.SignInAnonymouslyAsync();
            Say(auth.PlayerId != editorPlayer ? "throwaway player" : "SAME AS THE EDITOR'S PLAYER");
            if (auth.PlayerId == editorPlayer) return;
            await auth.AddUsernamePasswordAsync("pbtest" + new System.Random().Next(100000, 999999), "Pb!" + System.Guid.NewGuid().ToString("N").Substring(0, 10) + "x7Q");
            var first = await Ask("Locker", new System.Collections.Generic.Dictionary<string, object> { { "action", "get" } });
            Say("new account: gears " + first["gears"] + " solo " + first["solo"]?.ToString(Newtonsoft.Json.Formatting.None) + " together " + first["together"]?.ToString(Newtonsoft.Json.Formatting.None));
            for (var i = 0; i < 3; i++) {
                if (i > 0) await System.Threading.Tasks.Task.Delay(62000);
                var score = i == 2 ? 10 : 5;
                var items = new System.Collections.Generic.List<object>();
                for (var k = 0; k < score / 5; k++) items.Add(new System.Collections.Generic.Dictionary<string, object> { { "kind", "Red pin halves" }, { "points", 5 } });
                var r = await Ask("SubmitSkillsRun", new System.Collections.Generic.Dictionary<string, object> { { "run", new System.Collections.Generic.Dictionary<string, object> {
                    { "score", score }, { "items", items }, { "footprint", new[] { 15f, 15f, 15f } }, { "seconds", 60f }, { "build", 220 }, { "robot", "test" }, { "kind", i == 1 ? "programming" : "driving" } } } });
                Say("run " + (i + 1) + ": accepted " + r["accepted"] + " " + r["reason"] + " earned " + r["gears"]?["earned"] + " goals " + r["gears"]?["goals"]?.ToString(Newtonsoft.Json.Formatting.None) + " gears " + r["gears"]?["gears"]);
                var m = await Ask("RecordMatch", new System.Collections.Generic.Dictionary<string, object> { { "mine", 3 }, { "theirs", 7 }, { "red", "1" }, { "others", "testotherA,testotherB" } });
                Say("match " + (i + 1) + ": recorded " + m["recorded"] + " " + m["reason"] + " earned " + m["gears"]?["earned"] + " quests " + m["gears"]?["quests"]?.ToString(Newtonsoft.Json.Formatting.None) + " gears " + m["gears"]?["gears"]);
            }
            var last = await Ask("Locker", new System.Collections.Generic.Dictionary<string, object> { { "action", "get" } });
            Say("after: gears " + last["gears"] + " solo " + last["solo"]?.ToString(Newtonsoft.Json.Formatting.None) + " together " + last["together"]?.ToString(Newtonsoft.Json.Formatting.None));
            Say("done");
        }
        else {
            if (!auth.Profile.StartsWith("tgoals")) { Say("not the throwaway player: nothing deleted"); return; }
            var gone = await Ask("DeleteMyData", new System.Collections.Generic.Dictionary<string, object>());
            Say("data deleted " + gone["deleted"]);
            await auth.DeleteAccountAsync();
            if (auth.IsSignedIn) auth.SignOut(true);
            auth.SwitchProfile("default");
            await auth.SignInAnonymouslyAsync();
            Say("account deleted, back to " + auth.Profile + ", done");
        }
    }
    catch (System.Exception e) { Say("error " + e.GetType().Name + " " + e.Message); }
};
run();
return "started " + what;
