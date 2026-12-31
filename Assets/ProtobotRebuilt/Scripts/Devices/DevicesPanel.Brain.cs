using System.Linq;
using Protobot.Interface;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Devices {
    // V2 (a player's ask, #53): the Brain's own card: the picture on its screen (BrainPicture), chosen, changed or removed.
    // Only while building: it can't change while simulating.
    public partial class DevicesPanel {
        private static string BrainSignature() {
            var signature = "";
            foreach (var brain in BrainPicture.InBuild) signature += "b" + brain.Version;
            return signature;
        }

        private void BrainCards() {
            if (simulation) return;
            var brains = BrainPicture.InBuild.ToList();
            if (brains.Count == 0) return;
            Heading("Brain screen");
            foreach (var brain in brains) {
                var card = Box(content, "Brain Screen", Theme.PanelRaised, 8f).rect;
                Ui.Column(card, 6f, new RectOffset(10, 10, 8, 8));
                var row = Ui.Rect("Screen", card);
                Ui.Row(row, 12f);
                row.Size(-1, 85f);

                // What's on it now, in the screen's shape.
                var glass = Ui.Image(row, "Glass", Color.black, 0f);
                glass.Size(150f, 85f);
                if (brain.HasPicture) {
                    var raw = Ui.Rect("Picture", glass.transform).Fill().gameObject.AddComponent<RawImage>();
                    raw.raycastTarget = false;
                    raw.texture = brain.Shown;
                    live.Add(() => { if (brain != null && brain.Shown != null && raw.texture != brain.Shown) raw.texture = brain.Shown; });
                }
                else {
                    var none = Ui.Text(glass.transform, "None", "No picture", Theme.FontSmall, new Color(1f, 1f, 1f, 0.45f), null, TMPro.TextAlignmentOptions.Center);
                    none.rectTransform.Fill();
                }

                var side = Ui.Rect("Side", row);
                Ui.Column(side, 6f);
                side.Size(-1, 85f, 1f);
                Note(side, brain.HasPicture ? "Saved with the build. A robot program that draws on the screen shows instead while it runs."
                                            : "Put your own PNG or JPG on the screen: a team logo, a number.", null, 50f);
                var buttons = ButtonRow(side);
                var choose = Ui.Button(buttons, "Choose", brain.HasPicture ? "Change…" : "Choose picture…", () => { if (brain != null) brain.Choose(); }, !brain.HasPicture, 5f, Theme.FontSmall);
                choose.Size(brain.HasPicture ? 84f : 126f, 26f);
                Ui.Tip(choose, "Picture", null, "It's shrunk to the screen's 480 x 240 pixels. One in that shape (twice as wide as it's high) fills the screen.");
                if (!brain.HasPicture) continue;
                var remove = Ui.Button(buttons, "Remove", "Remove", () => { if (brain != null) brain.Remove(); }, false, 5f, Theme.FontSmall);
                remove.Size(76f, 26f);
                Ui.Tip(remove, "Remove", null, "Takes the picture off the screen.");
            }
        }
    }
}
