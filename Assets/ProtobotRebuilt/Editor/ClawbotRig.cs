using System.Collections.Generic;
using UnityEngine;

namespace Protobot.EditorTools {
    // V2 (polish): the VEX V5 Clawbot (276-6009-750 build instructions), built from Protobot's parts for the community
    // posts (Play mode, called from Tools/AgentTesting/cs/t_clawbot.cs; save it as Sample Builds/V5 Clawbot.pbb). Robot
    // frame: +z the front (the claw), +x right, floor at y = 0.
    // - Chassis: two 2x2 U-channel rails (20 holes) along the robot, web on top, 3 1/2" each side of the middle; four
    //   1x2 C-channels (15 holes) across on them (front, back, and two under the Brain), flanges up.
    // - Drive: a motor inside each rail at the back on a 3" shaft out through the rail to a 4" traction wheel; free 4"
    //   omni wheels at the front on their own shafts.
    // - The V5 Brain on the middle cross-members, the battery under it, the radio at the back.
    // - Tower: two 15-hole C-channels standing on the back cross-member, 2" apart; the arm motor outside the left one
    //   turns a 12T pinion between them, meshing with an 84T high strength gear on the arm's pivot shaft 2" below.
    // - Arm: two 25-hole C-channels outside the tower on that shaft, sloping down to the front; the V5 Claw on a shaft
    //   through their end holes and its mounting prongs, level, with its motor on top.
    public static class ClawbotRig {
        private const float RailX = 3.75f, RailTop = 2.75f, AxleY = 2f, BackZ = -3.25f, FrontZ = 3.25f, WheelX = 4.85f;
        private const float TowerX = 1.25f, TowerZ = -4.25f, PivotY = 8.05f, ArmX = 2.6f;   // (pivot and motor on upright holes)
        private const float BackCross = -3.5f, TowerMid = -4.5f;   // the uprights stand against the back cross-member's back flange

        public static readonly List<GameObject> Parts = new();
        public static bool ChassisOnly, NoClaw;   // tests: stop after the chassis and electronics; leave the claw out
        public static GameObject LeftMotor, RightMotor, ArmMotor, ClawMotor;

        private static GameObject M(string id, Vector3 position, Quaternion rotation) {
            var part = MotionTestRig.Make(id, position, rotation);
            if (part != null) Parts.Add(part);
            return part;
        }

        public static string Build() {
            Parts.Clear();
            // Chassis rails: local x -> +z, web normal (local z) -> up, flanges down.
            var rail = Quaternion.LookRotation(Vector3.up, Vector3.right);
            foreach (var s in new[] { -1f, 1f }) M("UCHL-2x2-20", new Vector3(s * RailX, RailTop, 0f), rail);
            // Cross-members: along x, web on the rails, flanges up.
            var cross = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            // (each's two hole rows on the rails' rows: their middles 1/4" off a rail hole)
            foreach (var z in new[] { BackCross, 4.5f, -1.0f, 1.0f }) M("CCHL-1x2-15", new Vector3(0f, RailTop + 0.06f, z), cross);   // (web on web: their faces touch)

            // Drive: motors inside the rails at the back, shafts out to traction wheels; omni wheels at the front.
            LeftMotor = MotionTestRig.Motor(new Vector3(-(RailX - 0.56f), AxleY, BackZ), Vector3.left, Vector3.forward);
            RightMotor = MotionTestRig.Motor(new Vector3(RailX - 0.56f, AxleY, BackZ), Vector3.right, Vector3.forward);
            Parts.Add(LeftMotor);
            Parts.Add(RightMotor);
            foreach (var s in new[] { -1f, 1f }) {
                M("SHFT-Normal-3", new Vector3(s * 4.3f, AxleY, BackZ), Quaternion.LookRotation(Vector3.right));
                M("VXWHEELS-4\" Traction Wheel", new Vector3(s * WheelX, AxleY, BackZ), Quaternion.FromToRotation(Vector3.up, Vector3.right));
                M("SHFT-Normal-3", new Vector3(s * 4.4f, AxleY, FrontZ), Quaternion.LookRotation(Vector3.right));
                M("VXWHEELS-4\" Omni Wheel", new Vector3(s * WheelX, AxleY, FrontZ), Quaternion.FromToRotation(Vector3.up, Vector3.right));
                foreach (var z in new[] { BackZ, FrontZ })
                    M("VXSHAFTPARTS-Rubber Shaft Collar", new Vector3(s * 5.55f, AxleY, z), Quaternion.LookRotation(Vector3.right));
            }

            // Electronics: the Brain on the middle cross-members (screen up), the battery under it, the radio at the back.
            M("BRAN", new Vector3(0f, RailTop + 0.55f + 0.62f, -0.75f), Quaternion.Euler(0f, 90f, 0f));   // (long way along the robot: clear of the arms)
            // The battery in two V5 Battery Clips (step 18) under the middle cross-members' webs, its length along the
            // robot under the Brain: each clip's base against a web, its holes on the web's (x -0.5, 0, 0.5; z +-0.75).
            var clips = new List<GameObject>();
            foreach (var z in new[] { -0.75f, 0.75f })
                clips.Add(M("BTCL", new Vector3(0f, RailTop + 0.01f - 0.355f, z), Quaternion.LookRotation(Vector3.down, Vector3.forward)));   // (its base's underside 0.355" below its origin)
            Physics.SyncTransforms();
            var battery = M("BTRY", Vector3.zero, Quaternion.identity);
            var (batteryAt, batteryTurn) = Motion.BatteryClip.Seat(clips[0], battery.GetComponent<MeshFilter>().sharedMesh, Quaternion.identity, battery);
            battery.transform.SetPositionAndRotation(batteryAt, batteryTurn);
            M("RDIO", new Vector3(2.6f, RailTop + 1.8f, -4.5f), Quaternion.Euler(0f, 0f, 90f));   // standing on the back cross-member, inside the frame

            if (ChassisOnly) { Physics.SyncTransforms(); return "chassis only: " + Parts.Count + " parts"; }   // (tests)
            // Tower: uprights on the back cross-member, web outward, flanges in.
            var up = RailTop + 0.05f + 3.75f;   // standing on the rails behind the back cross-member
            M("CCHL-1x2-15", new Vector3(-TowerX, up, TowerMid), Quaternion.LookRotation(Vector3.left, Vector3.back));
            M("CCHL-1x2-15", new Vector3(TowerX, up, TowerMid), Quaternion.LookRotation(Vector3.right, Vector3.forward));
            // The arm, down to the front, its end hole 2" off the floor; pivoting on its fourth hole.
            var pivot = new Vector3(0f, PivotY, TowerZ);
            var end = new Vector3(0f, 2.0f, 0f);   // (the claw ~1/2" off the floor: a claw dragging on it stops the robot)
            var reach = 10.5f;   // (pivot on the fourth hole: the robot stays inside 18")
            var dy = end.y - pivot.y;
            var dz = Mathf.Sqrt(reach * reach - dy * dy);
            end.z = pivot.z + dz;
            var d = new Vector3(0f, dy, dz).normalized;
            // Arm motor outside the right upright, 2" above the pivot, its shaft in through both uprights to a 12T pinion
            // beside the left one; the 84T gear on the pivot shaft meshes with it, against the left arm's flanges (1/2"
            // spacer) and screwed to it (step 32): the arm turns with the gear.
            var motorY = PivotY + 2f;
            const float GearX = -1.85f;
            ArmMotor = MotionTestRig.Motor(new Vector3(TowerX + 0.04f, motorY, TowerZ), Vector3.left, Vector3.back);   // (a screw hole on the upright)
            Parts.Add(ArmMotor);
            M("SHFT-Normal-4", new Vector3(TowerX + 0.44f - 2f, motorY, TowerZ), Quaternion.LookRotation(Vector3.right));   // 0.4" into the motor
            M("VXGEARS-Normal 12T Steel Gear", new Vector3(GearX, motorY, TowerZ), Quaternion.identity);
            M("SHFT-Normal-6", new Vector3(0f, PivotY, TowerZ), Quaternion.LookRotation(Vector3.right));
            // (turned so one of its holes, 1.5" out, is on the arm's hole 1.5" along it)
            M("GEAR-High Strength-84T", new Vector3(GearX, PivotY, TowerZ), Quaternion.FromToRotation(Vector3.up, d) * Quaternion.LookRotation(Vector3.right));
            foreach (var s in new[] { -1f, 1f }) {
                var outward = s < 0f ? Vector3.left : Vector3.right;
                var rotation = Quaternion.LookRotation(outward, Vector3.Cross(outward, d));
                var arm = M("CCHL-1x2-25", new Vector3(s * ArmX, 0f, 0f) + pivot + d * 4.5f, rotation);
                MotionTestRig.Seat(arm, new Vector3(s * ArmX, pivot.y, pivot.z) - d * 0.2f, new Vector3(s * ArmX, pivot.y, pivot.z), Vector3.right);
            }
            var screwAt = pivot + d * 1.5f;
            MotionTestRig.Screw(new Vector3(-ArmX - 0.04f, screwAt.y, screwAt.z), Vector3.left, "1.25in");   // (through the nut past the gear)
            M("SPCR-Nylon-1/2in", new Vector3(-ArmX + 0.25f, screwAt.y, screwAt.z), Quaternion.LookRotation(Vector3.right));
            MotionTestRig.Nut(new Vector3(GearX + 0.25f, screwAt.y, screwAt.z), Vector3.left);
            // The claw, level, its prongs' hole on the arm's end hole.
            var claw = NoClaw ? null : M("VXMOTIONPARTS-V5 Claw", Vector3.zero, Quaternion.Euler(0f, 180f, 0f));
            if (claw != null) {
                claw.transform.position = new Vector3(0f, end.y - 0.25f, end.z + 2.0f);
                // fastened to the arm: a 2 1/4" screw from each arm's end hole through the claw's prong, a nut inside it
                foreach (var s in new[] { -1f, 1f }) {
                    var outward = s < 0f ? Vector3.left : Vector3.right;
                    MotionTestRig.Screw(new Vector3(s * (ArmX + 0.04f), end.y, end.z), outward, "2.25in");
                    MotionTestRig.Nut(new Vector3(s * 0.5f, end.y, end.z), outward);
                }
                // its motor on top, the shaft down into the claw's gear
                // (its shaft in the claw's hole at x -0.75, in its 12T gear (ClawMotion drives the claw from it), its two
                // screw holes over the claw's screw channels at -0.25 and 0.25: 1 1/2" screws up from under the claw, step 38)
                var top = claw.transform.TransformPoint(new Vector3(-0.75f, 0.62f, 1.0f));
                ClawMotor = MotionTestRig.Motor(top, Vector3.down, claw.transform.TransformDirection(Vector3.right));
                Parts.Add(ClawMotor);
                Physics.SyncTransforms();
                foreach (var x in new[] { -0.25f, 0.25f })
                    MotionTestRig.Bolt(claw.transform.TransformPoint(new Vector3(x, -0.62f, 1.0f)), Vector3.up);   // (from under the claw)
            }
            Physics.SyncTransforms();

            // Fasten what lines up: rails to cross-members.
            var bolts = 0;
            foreach (var x in new[] { -3.5f, 3.5f })
                foreach (var z in new[] { -3.75f, 4.25f, -0.75f, 0.75f })
                    if (MotionTestRig.Bolt(new Vector3(x, RailTop + 0.4f, z), Vector3.down)) bolts++;

            // Motors: the drive's sides, names, keys.
            // the uprights to the back cross-member's flanges (through both, along z)
            foreach (var x in new[] { -1.0f, 1.0f })
                if (MotionTestRig.Bolt(new Vector3(x, RailTop + 0.3f, -3.9f), Vector3.forward)) bolts++;
            // the battery clips to the cross-members' webs (from above, nuts inside the clips)
            foreach (var z in new[] { -0.75f, 0.75f })
                foreach (var x in new[] { -0.5f, 0.5f })
                    if (MotionTestRig.Bolt(new Vector3(x, RailTop + 0.3f, z), Vector3.down)) bolts++;
            // the drive motors to the rails' inner flanges (their screw holes 1/2" and 1" ahead of the shaft)
            foreach (var x in new[] { -1f, 1f })
                foreach (var ahead in new[] { 0.5f, 1.0f })
                    if (MotionTestRig.Bolt(new Vector3(x * (RailX - 0.53f), AxleY, BackZ + ahead), x < 0f ? Vector3.right : Vector3.left)) bolts++;
            // the arm motor to the right upright (its screw hole 1/2" behind its shaft)
            if (MotionTestRig.Bolt(new Vector3(TowerX, PivotY + 2f, TowerZ - 0.5f), Vector3.right)) bolts++;

            Motion.Controls.SetSide(LeftMotor, "L");
            Motion.Controls.SetSide(RightMotor, "R");
            Motion.Controls.SetReversed(LeftMotor, true);   // (mirrored: both drive forward together, W toward the claw)
            Motion.Controls.SetName(LeftMotor, "Left drive");
            Motion.Controls.SetName(RightMotor, "Right drive");
            Motion.Controls.SetName(ArmMotor, "Arm");
            Motion.Controls.SetHold(ArmMotor, true);
            Motion.Controls.SetForwardKey(ArmMotor, UnityEngine.InputSystem.Key.U);
            Motion.Controls.SetReverseKey(ArmMotor, UnityEngine.InputSystem.Key.J);
            Motion.Controls.SetReversed(ArmMotor, true);   // (U lifts the arm: the pinion turns the 84T gear the other way)
            if (ClawMotor != null) {
                Motion.Controls.SetName(ClawMotor, "Claw");
                Motion.Controls.SetForwardKey(ClawMotor, UnityEngine.InputSystem.Key.I);
                Motion.Controls.SetReverseKey(ClawMotor, UnityEngine.InputSystem.Key.K);
            }
            if (ArmMotor.TryGetComponent(out Motion.MotorDrive armDrive)) armDrive.SetCartridge(100, false);
            Motion.Controls.Drive = Motion.Controls.DriveMode.SplitArcade;
            return "clawbot: " + Parts.Count + " parts, " + bolts + " bolts, arm end " + end.ToString("F2") + ", claw " + (claw != null);
        }
    }
}
