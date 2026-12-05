var claw = UnityEngine.Object.FindObjectsByType<Protobot.Motion.ClawMotion>(FindObjectsSortMode.None).First();
var s = "gearPin " + claw.GearPoint.ToString("F3") + " sides " + string.Join(" ", claw.Sides.Select(d => d.sign + "/" + d.sigma)) + " | gear mesh center " + claw.Gear.GetComponent<MeshFilter>().sharedMesh.bounds.center.ToString("F3") + " sector A center " + claw.Sides[0].sector.GetComponent<MeshFilter>().sharedMesh.bounds.center.ToString("F3");
foreach (var m in Protobot.Motion.MotorDrive.Live()) s += " | " + Protobot.Motion.Controls.GivenName(m.gameObject) + " local " + claw.transform.InverseTransformPoint(m.ShaftPoint).ToString("F2") + " fwd·up " + Vector3.Dot(m.Forward.normalized, claw.transform.up).ToString("F2");
return s;
