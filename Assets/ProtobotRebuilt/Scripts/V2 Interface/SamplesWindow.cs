using Protobot.Builds;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 197): the sample robots with a picture and a line each (home menu, File > Sample robots…, the Play page
    // without a robot). Open makes a copy the player's build; Drive puts one straight on the field (Game/SampleDrive).
    public static class SamplesWindow {
        private const float CardW = 330f, CardH = 262f, Gap = 14f, PictureH = 138f;
        private const int Columns = 3;

        public static void Open() {
            var rows = (SampleRobots.All.Length + Columns - 1) / Columns;
            var size = new Vector2(Columns * CardW + (Columns - 1) * Gap + 48f, 92f + rows * CardH + (rows - 1) * Gap + 24f);
            var dialog = Dialog.Open("Sample robots", size);
            dialog.Body.Fill(24, 92, 24, 24);
            dialog.Footer.gameObject.SetActive(false);
            var line = Ui.Text(dialog.Panel, "Line", "Each opens as your own copy: change it as you like, the sample stays as it is.", Theme.FontBody, Theme.TextDim);
            line.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -52f), new Vector2(size.x - 48f, 24f));
            for (var i = 0; i < SampleRobots.All.Length; i++) Card(dialog, SampleRobots.All[i], i % Columns, i / Columns);
        }

        private static void Card(Dialog dialog, SampleRobots.Sample sample, int column, int row) {
            var card = Ui.Panel(dialog.Body, sample.name, Theme.PanelRaised, Theme.RadiusPanel).rectTransform;
            card.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(column * (CardW + Gap), -row * (CardH + Gap)), new Vector2(CardW, CardH));
            Picture(card, sample.name, new Vector2(8f, -8f), new Vector2(CardW - 16f, PictureH));
            var name = Ui.Text(card, "Name", sample.name, 16.5f, Theme.Text, Theme.SemiBold);
            name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -PictureH - 14f), new Vector2(CardW - 28f, 24f));
            var line = Ui.Text(card, "Line", sample.line, 14f, Theme.TextDim, null, TextAlignmentOptions.TopLeft);
            line.textWrappingMode = TextWrappingModes.Normal;
            line.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -PictureH - 38f), new Vector2(CardW - 28f, 38f));
            var buttons = Ui.Rect("Buttons", card).Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(12f, 10f), new Vector2(CardW - 24f, 34f));
            Ui.Row(buttons, 8f);
            if (sample.drives) Ui.Button(buttons, "Drive", "Drive", () => { dialog.Close(); Game.SampleDrive.Begin(sample.name); }, true, Theme.Radius).Size(-1, 34f, 1f);
            var open = Ui.Button(buttons, "Open", "Open", () => OpenOne(dialog, sample.name), false, Theme.Radius).Size(-1, 34f, 1f);
            open.targetGraphic.color = Theme.Hover;   // (the button's own fill is the card's)
        }

        /// <summary>A sample's picture on the dark stage every robot picture has, whatever the theme.</summary>
        public static void Picture(Transform parent, string sample, Vector2 at, Vector2 size) {
            var stage = Ui.Image(parent, "Stage", PageStyle.Stage, Theme.Radius);
            stage.gameObject.AddComponent<ThemeKeep>();
            stage.rectTransform.Place(new Vector2(0f, 1f), new Vector2(0f, 1f), at, size);
            FillPicture(stage.transform, sample);
        }

        /// <summary>The picture alone, as big as fits in <paramref name="stage"/>.</summary>
        public static void FillPicture(Transform stage, string sample) {
            var texture = SampleRobots.Picture(sample);
            if (texture == null) return;
            var picture = Ui.Rect("Picture", stage).gameObject.AddComponent<RawImage>();
            picture.texture = texture;
            picture.raycastTarget = false;
            var fit = picture.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)texture.width / texture.height;
        }

        private static void OpenOne(Dialog dialog, string name) {
            dialog.Close();
            if (SampleRobots.Open(name) != null) Online.OnlineLaunch.CloseLaunchWindow();
        }
    }
}
