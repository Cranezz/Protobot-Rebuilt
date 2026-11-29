var cmd = System.IO.File.ReadAllText("Temp/zipsim.txt").Trim();
var tie = Protobot.Motion.ZipTie.All.First(t => !t.Tight);
var a = tie.posts[0]; var b = tie.posts[1];
System.Func<Protobot.Motion.BandPost, Vector3> W = p => Protobot.Motion.Sandbox.SimPoint(p.part, p.Center);
if (cmd == "push") {
    if (!Protobot.Motion.Sandbox.Running) Protobot.Motion.Sandbox.Toggle();
    var rb = Protobot.Motion.Sandbox.BodyOf(a.part);
    rb.linearVelocity = (a.Center - b.Center).normalized * 30f;
    return "pushed " + a.part.name + " limit " + tie.Pairs()[0].most.ToString("F2") + " built apart " + Vector3.Distance(a.Center, b.Center).ToString("F2");
}
var o = "apart now " + Vector3.Distance(W(a), W(b)).ToString("F2");
if (cmd == "stop") Protobot.Motion.Sandbox.Toggle();
return o;
