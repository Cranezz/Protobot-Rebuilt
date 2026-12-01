#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

// Test helper (Tools/AgentTesting/cs/t_physwatch.cs): what the simulation does during a run, to see what looks unreal.
public class PhysWatchHolder : MonoBehaviour {
    private float robotTop, tiltMost, robotVert;
    private readonly Dictionary<Rigidbody, (Vector3 start, float speed, float lift, float spin)> pieces = new();
    private readonly Dictionary<Rigidbody, float> last = new();
    private readonly Dictionary<Rigidbody, string> kicker = new();
    private int frames;

    private void FixedUpdate() {
        frames++;
        var robot = FindObjectsByType<Rigidbody>(FindObjectsSortMode.None).Where(r => r.gameObject.layer == 16 && !r.isKinematic).OrderByDescending(r => r.mass).FirstOrDefault();
        if (robot != null) {
            var v = robot.linearVelocity;
            robotTop = Mathf.Max(robotTop, new Vector2(v.x, v.z).magnitude);
            robotVert = Mathf.Max(robotVert, Mathf.Abs(v.y));
            tiltMost = Mathf.Max(tiltMost, Vector3.Angle(robot.transform.up, Vector3.up) > 90f ? 180f - Vector3.Angle(robot.transform.up, Vector3.up) : Vector3.Angle(robot.transform.up, Vector3.up));
        }
        foreach (var r in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None)) {
            if (r.gameObject.layer != 18 || r.isKinematic) continue;
            if (!pieces.TryGetValue(r, out var p)) p = (r.position, 0f, 0f, 0f);
            var now = r.linearVelocity.magnitude;
            var before = last.TryGetValue(r, out var b0) ? b0 : 0f;
            last[r] = now;
            if (now - before > 15f && now > p.speed) {
                // what of the robot is nearest it as it's kicked (and how fast that point moves)
                string best = null; var bestD = 3f;
                foreach (var c in Physics.OverlapSphere(r.worldCenterOfMass, 4f, 1 << 16)) {
                    var q = c.ClosestPoint(r.worldCenterOfMass);
                    var d = Vector3.Distance(q, r.worldCenterOfMass);
                    if (d < bestD) {
                        bestD = d;
                        var body = c.attachedRigidbody;
                        var pv = body != null ? body.GetPointVelocity(q).magnitude : 0f;
                        best = c.name + " (" + c.GetType().Name + ") on " + (body != null ? body.name + " m " + body.mass.ToString("F2") : "-") + ", point at " + pv.ToString("F0") + " in/s, jump " + before.ToString("F0") + "->" + now.ToString("F0");
                    }
                }
                if (best != null) kicker[r] = best;
            }
            p.speed = Mathf.Max(p.speed, now);
            p.lift = Mathf.Max(p.lift, r.position.y - p.start.y);
            p.spin = Mathf.Max(p.spin, r.angularVelocity.magnitude * Mathf.Rad2Deg);
            pieces[r] = p;
        }
    }

    public string Report() {
        var sb = new StringBuilder();
        sb.Append("frames " + frames + " robot top " + robotTop.ToString("F1") + " in/s, vertical " + robotVert.ToString("F1") + " in/s, tilt most " + tiltMost.ToString("F1") + " deg\n");
        var moved = pieces.Where(kv => kv.Key != null && kv.Value.speed > 2f).OrderByDescending(kv => kv.Value.speed).ToList();
        sb.Append("pieces moved " + moved.Count + " of " + pieces.Count + "\n");
        foreach (var kv in moved.Take(8))
            sb.Append("  " + kv.Key.name + " top " + kv.Value.speed.ToString("F1") + " in/s, lift " + kv.Value.lift.ToString("F1") + "\", spin " + kv.Value.spin.ToString("F0") + " deg/s, travelled " + Vector3.Distance(kv.Key.position, kv.Value.start).ToString("F0") + "\", kicked by " + (kicker.TryGetValue(kv.Key, out var k) ? k : "?") + "\n");
        return sb.ToString();
    }
}
#endif
