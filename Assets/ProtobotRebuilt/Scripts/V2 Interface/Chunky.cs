using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Protobot.Interface {
    /// <summary>V2 (build 149, the owner's ask for a more colorful look with bolder buttons): chunky buttons, a solid face
    /// sitting on a darker lip that it presses down onto, and menu rows with a colored icon tile. Used by the Multiplayer
    /// screen, the full pages (Play, Notebook), the shop and the case opening.</summary>
    public static class Chunky {
        // The menus' colors, one per kind of page, so the rows read apart at a glance.
        public static readonly Color Blue = new(0.22f, 0.56f, 1f), Gold = new(1f, 0.74f, 0.2f), Green = new(0.24f, 0.78f, 0.44f),
                                     Purple = new(0.6f, 0.42f, 1f), Red = new(1f, 0.36f, 0.42f), Orange = new(1f, 0.55f, 0.2f),
                                     Teal = new(0.16f, 0.8f, 0.82f), Gray = new(0.42f, 0.45f, 0.52f);

        public const float Lip = 5f;

        public static Color Darker(Color c, float k = 0.55f) => new(c.r * k, c.g * k, c.b * k, c.a);

        /// <summary>A chunky button (its height includes the lip). Returns the Button (on the holder).</summary>
        public static Button Make(Transform parent, string name, string label, Action click, Color face, float fontSize = 22f, float height = 56f,
                                  float radius = 12f, Color? text = null) {
            var holder = Ui.Rect(name, parent);
            holder.Size(-1f, height);
            var lip = Ui.Image(holder, "Lip", Darker(face), radius, true);
            lip.rectTransform.Fill();
            var faceImage = Ui.Image(holder, "Face", face, radius);
            faceImage.rectTransform.Fill(0f, 0f, 0f, Lip);
            var shine = Ui.Image(faceImage.transform, "Shine", new Color(1f, 1f, 1f, 0.07f), radius - 3f);
            shine.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            shine.rectTransform.anchorMax = new Vector2(1f, 1f);
            shine.rectTransform.offsetMin = new Vector2(4f, 0f);
            shine.rectTransform.offsetMax = new Vector2(-4f, -4f);
            var words = Ui.Text(faceImage.transform, "Label", label, fontSize, text ?? Color.white, Theme.Bold, TextAlignmentOptions.Center);
            words.rectTransform.Fill(10f, 0f, 10f, 0f);
            var button = holder.gameObject.AddComponent<Button>();
            button.targetGraphic = lip;
            button.transition = Selectable.Transition.None;
            if (click != null) button.onClick.AddListener(() => click());
            var press = holder.gameObject.AddComponent<ChunkyPress>();
            press.Set(button, faceImage, face);
            return button;
        }

        /// <summary>A menu row: a colored icon tile and the label; the chosen one is filled with its color.</summary>
        public static Button Nav(Transform parent, string label, bool selected, Action click, Color accent, Sprite icon, float height = 58f) {
            var face = selected ? accent : new Color(0.12f, 0.13f, 0.17f, 0.9f);
            var button = Make(parent, label, "", click, face, 22f, height, 14f);
            if (!selected) button.transform.Find("Lip").GetComponent<Image>().color = new Color(0.03f, 0.035f, 0.05f, 0.9f);
            var faceRect = (RectTransform)button.transform.Find("Face");
            var labelText = faceRect.Find("Label").GetComponent<TextMeshProUGUI>();
            labelText.text = label;
            labelText.alignment = TextAlignmentOptions.MidlineLeft;
            labelText.rectTransform.Fill(68f, 0f, 12f, 0f);
            var tile = Ui.Image(faceRect, "Tile", selected ? new Color(1f, 1f, 1f, 0.22f) : accent, 10f);
            tile.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(40f, 40f));
            if (icon != null) {
                var glyph = Ui.Image(tile.transform, "Icon", Color.white);
                glyph.sprite = icon;
                glyph.preserveAspect = true;
                glyph.rectTransform.Fill(8f, 8f, 8f, 8f);
            }
            if (click == null && !selected) button.interactable = false;
            return button;
        }

        /// <summary>A menu row's color and icon by its label (the same page keeps its color on every screen).</summary>
        public static (Color color, Sprite icon) StyleOf(string label) {
            switch (label) {
                case "Play online": case "Room": case "Multiplayer": return (Blue, LaunchRestyle.PeopleSprite());
                case "Skills leaderboard": case "Leaderboard": return (Gold, Trophy());
                case "Events": return (Green, Calendar());
                case "Profile": return (Purple, Person());
                case "Locker": return (Orange, Chest());
                case "Back to menu": case "Leave room": return (Gray, Back());
                case "Driver Skills": case "Solo Driving": return (Blue, LaunchRestyle.PlaySprite());
                case "Programming Skills": case "Solo Coding": return (Teal, Robot());
                case "Match Practice": return (Red, LaunchRestyle.PlaySprite());
                case "Replays": return (Purple, LaunchRestyle.ReplaySprite());
                case "Play against bots": return (Orange, Robot());
                case "Robot library": return (Green, Chest());
                case "Pictures": return (Blue, Picture());
                case "Exploded view": return (Purple, Gear());
                case "Drawings": return (Teal, Picture());
                case "Build instructions": return (Green, Calendar());
                case "Parts list": return (Orange, Chest());
                case "3D model": return (Red, Robot());
                default: return (Blue, null);
            }
        }

        // ------------------------------------------------------------------ icons (white, 64 px, from inside distances)

        private static Sprite trophy, calendar, person, chest, back, robot, picture, gearIcon;

        private static float Box(Vector2 p, Vector2 centre, Vector2 half, float r) {
            var q = new Vector2(Mathf.Abs(p.x - centre.x), Mathf.Abs(p.y - centre.y)) - (half - Vector2.one * r);
            return r - (Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f));
        }

        public static Sprite Trophy() => trophy != null ? trophy : trophy = LaunchRestyle.Glyph("Trophy icon", p => {
            var bowl = Mathf.Min(19f - Vector2.Distance(p, new Vector2(32f, 42f)), 56f - p.y);
            var handles = Mathf.Max(5f - Mathf.Abs(Vector2.Distance(p, new Vector2(14f, 44f)) - 7f), 5f - Mathf.Abs(Vector2.Distance(p, new Vector2(50f, 44f)) - 7f));
            handles = Mathf.Min(handles, 56f - p.y);
            var stem = Box(p, new Vector2(32f, 20f), new Vector2(4f, 6f), 1f);
            var foot = Box(p, new Vector2(32f, 10f), new Vector2(13f, 4f), 2f);
            return Mathf.Max(Mathf.Max(bowl, handles), Mathf.Max(stem, foot));
        });

        public static Sprite Calendar() => calendar != null ? calendar : calendar = LaunchRestyle.Glyph("Calendar icon", p => {
            var outer = Box(p, new Vector2(32f, 28f), new Vector2(25f, 22f), 6f);
            var inner = Box(p, new Vector2(32f, 23f), new Vector2(19f, 12f), 2f);
            var page = Mathf.Min(outer, -inner);
            var rings = Mathf.Max(Box(p, new Vector2(20f, 52f), new Vector2(3.5f, 7f), 3f), Box(p, new Vector2(44f, 52f), new Vector2(3.5f, 7f), 3f));
            var day = Box(p, new Vector2(24f, 26f), new Vector2(5f, 5f), 1f);
            return Mathf.Max(Mathf.Max(page, rings), day);
        });

        public static Sprite Person() => person != null ? person : person = LaunchRestyle.Glyph("Person icon", p => LaunchRestyle.Person(p * 0.9f + new Vector2(3.2f, 3f), new Vector2(32f, 0f), 1.1f));

        public static Sprite Chest() => chest != null ? chest : chest = LaunchRestyle.Glyph("Chest icon", p => {
            var body = Box(p, new Vector2(32f, 26f), new Vector2(26f, 18f), 4f);
            var lid = Box(p, new Vector2(32f, 48f), new Vector2(26f, 8f), 6f);
            var seam = 2f - Mathf.Abs(p.y - 40f);
            var shape = Mathf.Min(Mathf.Max(body, lid), -seam);
            var latch = Box(p, new Vector2(32f, 38f), new Vector2(5f, 7f), 2f);
            var hole = Box(p, new Vector2(32f, 37f), new Vector2(2f, 3f), 1f);
            return Mathf.Max(Mathf.Min(shape, -(latch + 2f)), Mathf.Min(latch, -hole));
        });

        public static Sprite Back() => back != null ? back : back = LaunchRestyle.Glyph("Back icon", p => {
            float Edge(Vector2 u, Vector2 v) => Vector2.Dot(p - u, new Vector2(v.y - u.y, u.x - v.x).normalized);
            Vector2 a = new(10f, 32f), b = new(32f, 54f), c = new(32f, 10f);
            var head = Mathf.Min(Edge(a, c), Mathf.Min(Edge(c, b), Edge(b, a)));
            head = Mathf.Max(head, Mathf.Min(-Edge(a, c), Mathf.Min(-Edge(c, b), -Edge(b, a))));
            var bar = Box(p, new Vector2(40f, 32f), new Vector2(16f, 7f), 3f);
            return Mathf.Max(head, bar);
        });

        public static Sprite Robot() => robot != null ? robot : robot = LaunchRestyle.Glyph("Robot icon", p => {
            var head = Box(p, new Vector2(32f, 30f), new Vector2(22f, 17f), 6f);
            var eyes = Mathf.Max(5f - Vector2.Distance(p, new Vector2(23f, 32f)), 5f - Vector2.Distance(p, new Vector2(41f, 32f)));
            var mouth = Box(p, new Vector2(32f, 21f), new Vector2(8f, 2f), 1f);
            var antenna = Mathf.Max(Box(p, new Vector2(32f, 51f), new Vector2(2f, 5f), 1f), 4.5f - Vector2.Distance(p, new Vector2(32f, 57f)));
            return Mathf.Max(Mathf.Min(head, -Mathf.Max(eyes, mouth)), antenna);
        });

        public static Sprite Picture() => picture != null ? picture : picture = LaunchRestyle.Glyph("Picture icon", p => {
            var frame = Mathf.Min(Box(p, new Vector2(32f, 32f), new Vector2(26f, 20f), 5f), -Box(p, new Vector2(32f, 32f), new Vector2(20f, 14f), 2f));
            float Edge(Vector2 u, Vector2 v) => Vector2.Dot(p - u, new Vector2(v.y - u.y, u.x - v.x).normalized);
            Vector2 a = new(14f, 20f), b = new(28f, 38f), c = new(40f, 20f);
            var hill = Mathf.Max(Mathf.Min(Edge(a, b), Mathf.Min(Edge(b, c), Edge(c, a))), Mathf.Min(-Edge(a, b), Mathf.Min(-Edge(b, c), -Edge(c, a))));
            var sun = 4.5f - Vector2.Distance(p, new Vector2(42f, 37f));
            return Mathf.Max(frame, Mathf.Max(hill, sun));
        });

        public static Sprite Gear() => gearIcon != null ? gearIcon : gearIcon = LaunchRestyle.Glyph("Gear icon", p => {
            var d = p - new Vector2(32f, 32f);
            var angle = Mathf.Atan2(d.y, d.x);
            var r = 19f + (Mathf.Cos(angle * 8f) > 0.2f ? 6f : 0f);
            return Mathf.Min(r - d.magnitude, d.magnitude - 7f);
        });
    }

    /// <summary>The face of a chunky button: lighter under the mouse, pressed down onto its lip while held.</summary>
    public class ChunkyPress : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler {
        private Button button;
        private Image face;
        private Color color;
        private bool over, down, wasInteractable = true;

        public void Set(Button b, Image f, Color c) {
            button = b;
            face = f;
            color = c;
            Show();
        }

        public void OnPointerEnter(PointerEventData e) { over = true; Show(); }
        public void OnPointerExit(PointerEventData e) { over = false; down = false; Show(); }
        public void OnPointerDown(PointerEventData e) { down = true; Show(); }
        public void OnPointerUp(PointerEventData e) { down = false; Show(); }

        private void Update() {
            if (button != null && button.interactable != wasInteractable) Show();
        }

        private void Show() {
            if (face == null) return;
            var on = button == null || button.interactable;
            wasInteractable = on;
            var c = !on ? Color.Lerp(color, new Color(0.3f, 0.32f, 0.36f, color.a), 0.7f) : over ? Color.Lerp(color, Color.white, down ? 0.04f : 0.14f) : color;
            face.color = c;
            var sink = on && down ? Chunky.Lip * 0.8f : 0f;
            face.rectTransform.offsetMin = new Vector2(0f, Chunky.Lip - sink);
            face.rectTransform.offsetMax = new Vector2(0f, -sink);
        }
    }
}
