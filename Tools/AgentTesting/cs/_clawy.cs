var claw = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).First();
var b = claw.GetComponent<MeshFilter>().sharedMesh.bounds;
var sim = Protobot.Motion.Sandbox.SimPoint(claw.gameObject, claw.transform.position);
return "claw build origin " + claw.transform.position.ToString("F2") + " core mesh y " + b.min.y.ToString("F2") + ".." + b.max.y.ToString("F2") + " renderer " + claw.GetComponent<Renderer>().bounds.min.ToString("F2") + " | sim origin " + sim.ToString("F2");
