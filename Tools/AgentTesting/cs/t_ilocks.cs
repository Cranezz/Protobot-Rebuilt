var o = new System.Text.StringBuilder();
foreach (var it in Protobot.Motion.Sandbox.Interlocks) { var a = it.Item1; var b = it.Item2; var down = it.Item3; var up = it.Item4;
    var ba = a.GetComponentInChildren<MeshRenderer>().bounds; var bb = b.GetComponentInChildren<MeshRenderer>().bounds;
    o.Append(a.name + "#" + Protobot.Builds.Timeline.IdOf(a.GetComponent<Protobot.SavedObject>()) + " y " + ba.min.y.ToString("0.00") + "-" + ba.max.y.ToString("0.00") + " on " + b.name + "#" + Protobot.Builds.Timeline.IdOf(b.GetComponent<Protobot.SavedObject>()) + " y " + bb.min.y.ToString("0.00") + "-" + bb.max.y.ToString("0.00") + "  down " + down.ToString("0.00") + " up " + up.ToString("0.00") + " bodyA " + Protobot.Motion.Sandbox.BodyOf(a).mass.ToString("0.00") + " bodyB " + Protobot.Motion.Sandbox.BodyOf(b).mass.ToString("0.00") + "\n");
}
return o.ToString();
