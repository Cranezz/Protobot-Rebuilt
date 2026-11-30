// (Play, sandbox running) the heaviest robot body's speed, spin and where each driven/free wheel touches.
var bodies = UnityEngine.Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16).ToList();
var o = new System.Text.StringBuilder();
foreach (var r in bodies.OrderByDescending(r => r.mass).Take(15))
    o.Append(r.name + " m " + r.mass.ToString("F3") + " kin " + r.isKinematic + " v " + r.linearVelocity.ToString("F3") + " w " + (r.angularVelocity * Mathf.Rad2Deg).ToString("F1") + " sleep " + r.IsSleeping() + "\n");
o.Append("time " + Time.time.ToString("F2") + " fixed " + Time.fixedDeltaTime);
return o.ToString();
