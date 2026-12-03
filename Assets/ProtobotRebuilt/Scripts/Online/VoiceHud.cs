using System.Collections.Generic;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.Online {
    /// <summary>V2 (build 132): the voice chat mic button at the bottom of the screen, wherever voice chat is on (an online
    /// match, Build together). The microphone drawing shows its state: crossed out in red when voice chat is off, white
    /// when it's on, filling with blue from the bottom with this player's voice level while it sends (push to talk held,
    /// or open mic), so a working mic is easy to see. Click it to switch voice chat off or on. Beside it, a key chip shows
    /// the push to talk key (click: Keyboard shortcuts), and the names of whoever else is talking.</summary>
    public class VoiceHud : MonoBehaviour {
        private const float Size = 46f;
        private static VoiceHud instance;
        private RectTransform root, row, keyChip;
        private Image back;
        private ShapeGraphic glyph;
        private TextMeshProUGUI keyText, keyLabel, talking;
        private string drawn;
        private TipSource micTip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Voice HUD") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<VoiceHud>();
        }

        private static bool Wanted => Voice.Active && (OnlineMatch.Active || BuildTogether.Active);

        private void Update() {
            Voice.UpdateMic();
            var wanted = Wanted && Interface.Interface.Root != null && !OnlineWindow.IsOpen;
            if (!wanted) {
                if (root != null && root.gameObject.activeSelf) root.gameObject.SetActive(false);
                return;
            }
            if (root == null) Build();
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            Place();
            root.SetAsLastSibling();
            Refresh();
        }

        // In a match: bottom right, left of the Players / Leave buttons (the match loads are bottom left). Building
        // together: bottom left, right of the tool rail and the save indicator (or the docked code window).
        private void Place() {
            if (OnlineMatch.Active) {
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 0f);
                root.anchoredPosition = new Vector2(-338f, 12f);
                row.anchorMin = row.anchorMax = row.pivot = new Vector2(1f, 0.5f);   // (grows to the left of the buttons)
            }
            else {
                root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 0f);
                row.anchorMin = row.anchorMax = row.pivot = new Vector2(0f, 0.5f);
                var left = 76f + 34f;
                var code = RobotCode.CodePanel.DockedWidth;
                if (code > 0f) left = code + 16f + 34f;
                root.anchoredPosition = new Vector2(left, 12f);
            }
        }

        private void Build() {
            root = Ui.Rect("Voice HUD", Interface.Interface.Root);
            root.sizeDelta = new Vector2(Size, Size);
            row = Ui.Rect("Row", root);
            row.anchoredPosition = Vector2.zero;
            Ui.Row(row, 8f, null, TextAnchor.MiddleLeft);
            row.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            row.sizeDelta = new Vector2(0f, Size);
            // the mic: a round button with the drawing on it
            var mic = Ui.Rect("Mic", row);
            mic.Size(Size, Size);
            back = mic.gameObject.AddComponent<Image>();
            back.sprite = Theme.Circle;
            back.color = Theme.Panel;
            var button = mic.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            button.onClick.AddListener(() => {
                Voice.Toggle();
                Audio.Sounds.Play(Audio.Sounds.Tick);
                drawn = null;
            });
            glyph = ShapeGraphic.Create(mic);
            Ui.Tip(button, "Voice chat");
            micTip = mic.GetComponent<TipSource>();
            // the push to talk key
            keyChip = Ui.Rect("Key", row);
            var chipBack = Ui.Image(keyChip, "Back", Theme.Panel, 8f, true);
            chipBack.rectTransform.Fill();
            chipBack.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Row(keyChip, 6f, new RectOffset(8, 10, 0, 0), TextAnchor.MiddleLeft);
            keyChip.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            keyChip.Size(-1, 34f);
            var cap = Ui.Image(keyChip, "Cap", Theme.Field, 5f);
            cap.rectTransform.Size(28f, 24f);
            keyText = Ui.Text(cap.transform, "Text", "T", Theme.FontSmall, Theme.Text, Theme.Medium);
            keyText.alignment = TextAlignmentOptions.Center;
            keyText.rectTransform.Fill();
            keyLabel = Ui.Text(keyChip, "Label", "Push to talk", Theme.FontSmall, Theme.TextDim);
            keyLabel.textWrappingMode = TextWrappingModes.NoWrap;
            var chipButton = keyChip.gameObject.AddComponent<Button>();
            chipButton.targetGraphic = chipBack;
            chipButton.onClick.AddListener(Tools.KeybindsWindow.Open);
            Ui.Tip(chipButton, "Change key");
            // who else is talking
            talking = Ui.Text(row, "Talking", "", Theme.FontSmall, Theme.Success);
            talking.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private void Refresh() {
            var under13 = AgeCheck.Under13;
            var off = under13 || Voice.Current == Voice.Mode.Off;
            var ptt = Voice.Current == Voice.Mode.PushToTalk;
            // the key chip: the push to talk key (shown with push to talk; open mic and off say so)
            var key = Tools.Keybinds.Label("VoiceTalk");
            keyText.text = string.IsNullOrEmpty(key) ? "?" : key;
            keyChip.gameObject.SetActive(!under13);
            keyLabel.text = off ? "Voice chat off" : ptt ? (Voice.MicOpen ? "Talking" : "Push to talk") : "Open mic";
            keyLabel.color = Voice.MicOpen ? Theme.Success : Theme.TextDim;
            keyText.transform.parent.gameObject.SetActive(ptt && !off);
            var names = off ? new List<string>() : Voice.TalkingNow();
            talking.text = names.Count == 0 ? "" : string.Join(", ", names) + (names.Count == 1 ? " is talking" : " are talking");
            micTip.title = under13 ? "Voice chat is off for players under 13" : off ? "Voice chat off: click to turn it on"
                : !Voice.Connected ? (Voice.Problem ?? "Connecting to voice chat…") : "Voice chat on: click to turn it off";
            back.color = Voice.MicOpen ? new Color(0.12f, 0.2f, 0.32f, 0.97f) : Theme.Panel;
            // the drawing, redrawn when it changes (the level in 20 steps)
            var level = Voice.MicOpen ? Mathf.Clamp01(Voice.Level * 1.6f) : 0f;   // (speech sits around 0.3-0.6)
            var state = (off ? "off" : Voice.Connected ? "on" : "wait") + (Voice.MicOpen ? "open" : "") + Mathf.RoundToInt(level * 20f);
            if (state == drawn) return;
            drawn = state;
            Draw(off, !Voice.Connected && !off, level);
        }

        // A microphone: a capsule head (filled with blue from the bottom by the level), the holder's U round it, a stem
        // and a base; crossed out in red when voice chat is off.
        private void Draw(bool off, bool waiting, float level) {
            glyph.Clear();
            var r = glyph.rectTransform.rect;
            var c = r.center + new Vector2(0f, 4f);
            const float w = 11f, h = 19f;
            var line = off || waiting ? Theme.TextFaint : Color.white;
            var head = new Vector2(c.x, c.y + 2f);
            float bottom = head.y - h / 2f, top = head.y + h / 2f, rad = w / 2f;
            // the inside (dark), then the level from the bottom
            Capsule(head, w, h, new Color(0f, 0f, 0f, 0.35f));
            if (level > 0.01f) {
                var fill = Theme.Accent;
                var y = bottom + level * h;
                glyph.Disc(new Vector2(head.x, bottom + rad), rad, fill, 20);
                if (y > bottom + rad) glyph.Rect(new Vector2(head.x - rad, bottom + rad), new Vector2(head.x + rad, Mathf.Min(y, top - rad)), fill);
                if (y > top - rad) glyph.Disc(new Vector2(head.x, top - rad), rad, fill, 20);
            }
            // the outline of the head
            var outline = new List<Vector2>();
            for (var i = 0; i <= 12; i++) {
                var a = Mathf.PI * i / 12f;
                outline.Add(new Vector2(head.x + rad * Mathf.Cos(a), top - rad + rad * Mathf.Sin(a)));
            }
            for (var i = 0; i <= 12; i++) {
                var a = Mathf.PI + Mathf.PI * i / 12f;
                outline.Add(new Vector2(head.x + rad * Mathf.Cos(a), bottom + rad + rad * Mathf.Sin(a)));
            }
            glyph.Polyline(outline, line, 2f, true);
            // the holder's U, the stem and the base
            var u = new List<Vector2>();
            var uc = new Vector2(head.x, head.y - 1f);
            const float ur = 9.5f;
            for (var i = 0; i <= 14; i++) {
                var a = Mathf.PI + Mathf.PI * i / 14f;
                u.Add(new Vector2(uc.x + ur * Mathf.Cos(a), uc.y + ur * Mathf.Sin(a)));
            }
            u.Insert(0, new Vector2(uc.x - ur, uc.y + 3f));
            u.Add(new Vector2(uc.x + ur, uc.y + 3f));
            glyph.Polyline(u, line, 2f);
            glyph.Line(new Vector2(uc.x, uc.y - ur), new Vector2(uc.x, uc.y - ur - 4.5f), line, 2f);
            glyph.Line(new Vector2(uc.x - 5f, uc.y - ur - 4.5f), new Vector2(uc.x + 5f, uc.y - ur - 4.5f), line, 2f);
            if (off) glyph.Line(new Vector2(c.x - 12f, c.y + 12f), new Vector2(c.x + 12f, c.y - 16f), Theme.Danger, 2.6f);
        }

        private void Capsule(Vector2 head, float w, float h, Color color) {
            var rad = w / 2f;
            glyph.Disc(new Vector2(head.x, head.y + h / 2f - rad), rad, color, 20);
            glyph.Disc(new Vector2(head.x, head.y - h / 2f + rad), rad, color, 20);
            glyph.Rect(new Vector2(head.x - rad, head.y - h / 2f + rad), new Vector2(head.x + rad, head.y + h / 2f - rad), color);
        }
    }
}
