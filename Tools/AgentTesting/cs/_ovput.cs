// Override: a red/yellow pin into the red Goal nearest the robot, red half up, then read.
var g = Protobot.Game.SkillsGame.Current; var f = g.field;
var goal = f.goals.Where(x => x.alliance && x.position.x < 0).OrderBy(x => x.position.y).First();
var p = g.Pins.First(x => x != null && (x.ColorOf(0) == Protobot.Game.PieceColor.Red || x.ColorOf(1) == Protobot.Game.PieceColor.Red) && f.HeightOf(x.transform.position) < 2f);
var rb = p.GetComponent<Rigidbody>();
var half = p.ColorOf(0) == Protobot.Game.PieceColor.Red ? 0 : 1;
var rot = Quaternion.FromToRotation(p.End(half) - p.transform.position, f.transform.up) * p.transform.rotation;
var at = f.ToWorld(goal.position, 4.5f);
rb.position = at; rb.rotation = rot; rb.transform.SetPositionAndRotation(at, rot); rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
return "put into " + goal.position;
