// (Edit mode) Puts the physics project settings back to Temp/dyn_head.asset's (a sandbox made outside Play changed them).
if (Application.isPlaying) return "leave Play first";
var text = System.IO.File.ReadAllText("Temp/dyn_head.asset");
var hex = System.Text.RegularExpressions.Regex.Match(text, @"m_LayerCollisionMatrix: ([0-9a-f]+)").Groups[1].Value;
var changed = 0;
for (var i = 0; i < 32; i++) {
  var s = hex.Substring(i * 8, 8);
  uint mask = 0; for (var b = 0; b < 4; b++) mask |= (uint)System.Convert.ToByte(s.Substring(b * 2, 2), 16) << (8 * b);
  for (var j = 0; j < 32; j++) {
    var ignore = (mask & (1u << j)) == 0;
    if (Physics.GetIgnoreLayerCollision(i, j) != ignore) { Physics.IgnoreLayerCollision(i, j, ignore); changed++; }
  }
}
Physics.gravity = new Vector3(0f, -9.81f, 0f);
Physics.bounceThreshold = 0.35f;
Physics.defaultSolverIterations = 12;
Physics.defaultSolverVelocityIterations = 4;
Physics.defaultMaxAngularSpeed = 40f;
return "layer pairs changed " + changed + "; bundleVersion " + UnityEditor.PlayerSettings.bundleVersion;
