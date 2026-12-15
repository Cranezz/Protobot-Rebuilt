// (Play, a game open) an L-shaped alignment tool (two 1x2 C-channels at a right angle), its footprint drawn coarsely,
// then the robot's corner put 3" into the L's empty corner (inside the tool's box, clear of its parts): hits?; then moved
// 3" more (into an arm): hits?
var g = Protobot.Game.SkillsGame.Current;
if (g == null) return "no game";
var sb = new System.Text.StringBuilder();
var a = new Protobot.Builds.ObjectData { partId = "CCHL-1x2-25", rColor = 0.7, gColor = 0.7, bColor = 0.7 };
var b = new Protobot.Builds.ObjectData { partId = "CCHL-1x2-25", yRot = 90, xPos = 0, zPos = 0, rColor = 0.7, gColor = 0.7, bColor = 0.7 };
g.LoadToolParts(new[] { a, b }, "L test");
var f = typeof(Protobot.Game.SkillsGame).GetField("toolCells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
var cells = (System.Collections.Generic.List<Vector2>)f.GetValue(g);
sb.AppendLine("tool " + g.toolSize.x.ToString("F2") + " x " + g.toolSize.y.ToString("F2") + ", cells " + (cells == null ? -1 : cells.Count) + " (box " + Mathf.RoundToInt(g.toolSize.x * g.toolSize.y * 256) + ")");
// coarse map 12 x 12, +y (front) up
var grid = new bool[12, 12];
foreach (var c in cells) {
    int i = Mathf.Clamp(Mathf.FloorToInt((c.x / g.toolSize.x + 0.5f) * 12), 0, 11), j = Mathf.Clamp(Mathf.FloorToInt((c.y / g.toolSize.y + 0.5f) * 12), 0, 11);
    grid[i, j] = true;
}
for (var j = 11; j >= 0; j--) { for (var i = 0; i < 12; i++) sb.Append(grid[i, j] ? '#' : '.'); sb.AppendLine(); }
// the empty corner: the quadrant with fewest cells
int best = 0, least = int.MaxValue;
var sx = new[] { 1, -1, 1, -1 }; var sy = new[] { 1, 1, -1, -1 };
for (var q = 0; q < 4; q++) { var n = 0; foreach (var c in cells) if (c.x * sx[q] > 0 && c.y * sy[q] > 0) n++; if (n < least) { least = n; best = q; } }
sb.AppendLine("empty corner " + sx[best] + "," + sy[best] + " cells there " + least);
// tool turned as the robot, the robot's opposite corner `inside` inches into that corner of the tool's box
var fw = Protobot.Game.SkillsGame.Dir(g.heading); var rw = new Vector2(fw.y, -fw.x);
var mi = typeof(Protobot.Game.SkillsGame).GetMethod("Corners");
var rc = (Vector2[])mi.Invoke(g, null);
float minR = float.MaxValue, maxR = float.MinValue, minF = float.MaxValue, maxF = float.MinValue;
foreach (var c in rc) { minR = Mathf.Min(minR, Vector2.Dot(c, rw)); maxR = Mathf.Max(maxR, Vector2.Dot(c, rw)); minF = Mathf.Min(minF, Vector2.Dot(c, fw)); maxF = Mathf.Max(maxF, Vector2.Dot(c, fw)); }
foreach (var inside in new[] { 3f, 6f, 9f }) {
    g.toolHeading = g.heading;
    // robot edge on the -sx side meets tool's +sx side: tool's +sx edge at robot's -sx edge + sx*inside
    float edgeR = sx[best] > 0 ? minR : maxR, edgeF = sy[best] > 0 ? minF : maxF;
    var cr = edgeR + sx[best] * inside - sx[best] * g.toolSize.x / 2f;
    var cf = edgeF + sy[best] * inside - sy[best] * g.toolSize.y / 2f;
    var p = rw * cr + fw * cf;
    g.toolX = p.x; g.toolY = p.y;
    var cellsSaved = cells;
    f.SetValue(g, null);
    var boxHit = g.HitsTool();
    f.SetValue(g, cellsSaved);
    sb.AppendLine(inside + "\" into the empty corner: box says " + boxHit + ", shape says " + g.HitsTool());
}
return sb.ToString();
