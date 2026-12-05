var g = Protobot.PartsManager.GeneratePart("VXADVANCEDGEARS-Cam Follower", new Vector3(0, -50, 0), Quaternion.identity);
var sb = new System.Text.StringBuilder();
foreach (var h in g.GetComponentsInChildren<Protobot.HoleCollider>(true)) sb.AppendLine("hole " + h.transform.localPosition.ToString("0.000") + " fwd " + h.transform.localRotation * Vector3.forward + " scale " + h.transform.localScale.ToString("0.000") + " " + h.holeType);
// the roller: vertices with z > 1.8 and |x| > 0.12 (outside the bar's 0.1 half width): their y range, and |y|>0.2 x range
var m = g.GetComponent<MeshFilter>().sharedMesh; float yl=9,yh=-9,xl=9,xh=-9,zl=9,zh=-9;
foreach (var v in m.vertices) { if (v.z < 1.8f) continue; if (Mathf.Abs(v.x) > 0.15f) { yl=Mathf.Min(yl,v.y); yh=Mathf.Max(yh,v.y);} if (Mathf.Abs(v.y) > 0.2f) { xl=Mathf.Min(xl,v.x); xh=Mathf.Max(xh,v.x); zl=Mathf.Min(zl,v.z); zh=Mathf.Max(zh,v.z);} }
sb.AppendLine("x>0.15: y " + yl.ToString("0.00") + ".." + yh.ToString("0.00") + "; |y|>0.2: x " + xl.ToString("0.00") + ".." + xh.ToString("0.00") + " z " + zl.ToString("0.00") + ".." + zh.ToString("0.00"));
UnityEngine.Object.Destroy(g);
return sb.ToString();
