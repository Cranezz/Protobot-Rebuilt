using UnityEngine;

namespace Protobot.Interface {
    // V2 (build 89, the layout rework): the five workspaces of the top bar. The app is in one at a time and each shows
    // its own tools: Build (tools, parts), Simulate (the sandbox), Code (the robot code window), Play (a game on the
    // field, or a replay), Notebook (pictures, parts list, exports). Which one it's in is read from what's open, so
    // starting the sandbox with its key or opening the code window from a menu lights the right one.
    public static class Workspace {
        public enum Kind { Build, Simulate, Code, Play, Notebook }

        public static Kind Current {
            get {
                if (Game.SkillsGame.Active || Game.ReplayViewer.Active || Game.PlayPage.IsOpen) return Kind.Play;
                if (NotebookPage.IsOpen) return Kind.Notebook;
                if (RobotCode.CodePanel.IsOpen) return Kind.Code;
                if (Motion.Sandbox.Running) return Kind.Simulate;
                return Kind.Build;
            }
        }

        public static string Describe(Kind kind) => kind switch {
            Kind.Build => "Put the robot together: the tools on the left, the parts list on the right.",
            Kind.Simulate => "Gravity and physics: drive the robot (W/A/S/D, arrows or a gamepad), motors turn, cylinders push. Build puts it back.",
            Kind.Code => "Program the robot (Python, C++ with PROS or VEXcode, or blocks) and run it on the simulated robot.",
            Kind.Play => "This season's field: driver skills, programming skills, match practice, multiplayer and replays.",
            _ => "Pictures, the parts list and cost, and 3D model exports for your engineering notebook.",
        };

        /// <summary>Leaves the workspace the app is in and opens <paramref name="kind"/>.</summary>
        public static void Switch(Kind kind) {
            HistoryView.Close();   // V2 (build 99)
            var current = Current;
            if (kind == current && kind != Kind.Play) return;
            if (kind == Kind.Play && current == Kind.Play) return;
            if (current == Kind.Play && !LeavePlay()) return;
            NotebookPage.Close();
            switch (kind) {
                case Kind.Build:
                    RobotCode.CodePanel.Close();
                    if (Motion.Sandbox.Running) Motion.Sandbox.Stop();
                    break;
                case Kind.Simulate:
                    RobotCode.CodePanel.Close();
                    if (!Motion.Sandbox.Running) Motion.Sandbox.Begin();
                    break;
                case Kind.Code:
                    // The sandbox keeps running if it was (the program runs in it).
                    RobotCode.CodePanel.Open();
                    break;
                case Kind.Play:
                    RobotCode.CodePanel.Close();
                    if (Motion.Sandbox.Running) Motion.Sandbox.Stop();
                    Game.PlayPage.Open();
                    break;
                case Kind.Notebook:
                    RobotCode.CodePanel.Close();
                    if (Motion.Sandbox.Running) Motion.Sandbox.Stop();
                    NotebookPage.Open();
                    break;
            }
        }

        // An online match is left from its own menu (leaving it here would drop the player by accident).
        private static bool LeavePlay() {
            Game.PlayPage.Close();
            if (Game.ReplayViewer.Active) {
                Game.ReplayViewer.Instance.Close();
                return true;
            }
            var game = Game.SkillsGame.Current;
            if (game == null) return true;
            if (game.online) {
                Interface.Say("Leave the online match from its menu first", false);
                return false;
            }
            game.Exit();
            return true;
        }
    }
}
