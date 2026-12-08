using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Protobot.Online;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Interface {
    // V2 (build 93, the layout rework): the Notebook workspace's page (PageStyle, like Play).
    // Pictures: the robot in a live preview with its own camera (RobotPicture): the angle presets (front right, front,
    // back left, a side, the top) set it, then drag to turn, right- or middle-drag to pan, scroll to zoom in on a detail;
    // perspective or flat like a drawing; the whole robot or chosen parts only (Choose parts: click parts in the
    // preview, Shift+drag a box round several); a see-through, white or dark background; saved in Pictures\Protobot.
    // "The view as you see it" is the old Save picture. Parts list: the count and weight, the parts list and cost
    // window. 3D model: OBJ/STL export. Esc (or another workspace) closes it.
    public partial class NotebookPage : MonoBehaviour {   // V2 (build 100): partial, Build instructions in NotebookPage.Instructions.cs
        private static NotebookPage open;
        public static bool IsOpen => open != null;

        private enum Section { Pictures, Parts, Model, Instructions, Exploded, Drawings }   // V2 (build 102): Exploded; (103) Drawings

        private static readonly (string name, Vector3 from)[] Angles = {
            ("Front right", new Vector3(0.8f, 0.6f, 1f)), ("Front", new Vector3(0f, 0.12f, 1f)), ("Back left", new Vector3(-0.8f, 0.6f, -1f)),
            ("Left side", new Vector3(-1f, 0.12f, 0f)), ("Right side", new Vector3(1f, 0.12f, 0f)), ("Top", new Vector3(0f, 1f, 0.001f)),
        };
        private static readonly string[] Backgrounds = { "See-through", "White", "Dark" };
        private static readonly int[] Widths = { 1600, 3200 };
        private const float Aspect = 4f / 3f;
        private const string Key = "V2.Notebook.";
        private const string HighlightKey = "notebook";

        private Section section;
        private int angle, background, size;   // angle -1: moved by hand
        private bool chosenOnly, picking;
        private readonly HashSet<GameObject> chosen = new();
        private readonly RobotPicture view = new();
        private RectTransform nav, card, box;
        private RawImage image;
        private RenderTexture preview;
        private int redraw;          // frames to draw the preview again
        private bool pillsStale;     // moved by hand: the angle pills show it once the drag ends

        public static void Open() {
            if (open != null) return;
            open = PageStyle.Create("Notebook Page").gameObject.AddComponent<NotebookPage>();
            open.section = (Section)Mathf.Clamp(PlayerPrefs.GetInt(Key + "Section", 0), 0, 5);
            open.size = Mathf.Clamp(PlayerPrefs.GetInt(Key + "Size", 0), 0, Widths.Length - 1);
            open.Build();   // V2 (build 171): the tab's own angle, view, background and parts are loaded in Show (LoadTab)
            ViewHider.Set(open, true);
        }

        public static void Close() {
            if (open == null) return;
            Destroy(open.gameObject);
            open = null;
        }

        // ------------------------------------------------------------------ each tab's own settings
        // V2 (build 171): Pictures, Exploded view, Drawings and Build instructions each keep their own angle, flat or
        // perspective, background and whole robot / chosen parts (PlayerPrefs per tab; the camera as it was turned by hand
        // while the page is open). They shared one camera and one set of choices: turning the exploded view turned the
        // instructions, and choosing parts for one changed the others. The chosen parts themselves are one list.
        private class TabState {
            public Vector3 target;
            public float yaw, pitch, distance, half;
            public bool orthographic, chosenOnly;
            public int angle, background;
        }

        private readonly Dictionary<Section, TabState> tabs = new();
        private Section? loadedTab;

        private static string TabKey(Section tab, string name) => Key + tab + "." + name;

        private void SaveTab(Section tab) {
            tabs[tab] = new TabState {
                target = view.target, yaw = view.yaw, pitch = view.pitch, distance = view.distance, half = view.half,
                orthographic = view.orthographic, chosenOnly = chosenOnly, angle = angle, background = background
            };
            PlayerPrefs.SetInt(TabKey(tab, "Angle"), Mathf.Max(0, angle));
            PlayerPrefs.SetInt(TabKey(tab, "Flat"), view.orthographic ? 1 : 0);
            PlayerPrefs.SetInt(TabKey(tab, "Background"), background);
            PlayerPrefs.SetInt(TabKey(tab, "Chosen"), chosenOnly ? 1 : 0);
        }

        private void LoadTab(Section tab) {
            if (tabs.TryGetValue(tab, out var state)) {
                angle = state.angle;
                background = state.background;
                chosenOnly = state.chosenOnly;
                view.orthographic = state.orthographic;
                view.target = state.target;
                view.yaw = state.yaw;
                view.pitch = state.pitch;
                view.distance = state.distance;
                view.half = state.half;
            }
            else {
                // First time this run: the tab's saved choices (before build 171 one set for all: that's the default).
                angle = Mathf.Clamp(PlayerPrefs.GetInt(TabKey(tab, "Angle"), PlayerPrefs.GetInt(Key + "Angle", 0)), 0, Angles.Length - 1);
                background = Mathf.Clamp(PlayerPrefs.GetInt(TabKey(tab, "Background"), PlayerPrefs.GetInt(Key + "Background", 0)), 0, Backgrounds.Length - 1);
                view.orthographic = PlayerPrefs.GetInt(TabKey(tab, "Flat"), tab == Section.Drawings ? 1 : PlayerPrefs.GetInt(Key + "Flat", 0)) == 1;
                chosenOnly = PlayerPrefs.GetInt(TabKey(tab, "Chosen"), 0) == 1;
                view.only.Clear();
                view.Fit(Angles[angle].from, Aspect);
            }
            view.only.Clear();
            if (chosenOnly && !picking && tab != Section.Exploded) foreach (var part in chosen) if (part != null) view.only.Add(part);
            redraw = Mathf.Max(redraw, 2);
        }

        private void OnDestroy() {
            if (loadedTab.HasValue) SaveTab(loadedTab.Value);
            ViewHider.Set(this, false);
            Motion.Highlights.Clear(HighlightKey);
            LeaveInstructions();
            LeaveExploded();
            FreeDrawing();
            if (preview != null) {
                preview.Release();
                Destroy(preview);
            }
            if (open == this) open = null;
        }

        private void Update() {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Dialog.OpenCount == 0 && !Popup.IsOpen) {
                if (picking) StopPicking();
                else Close();
            }
        }

        // The preview is drawn again (at most once a frame) after the view or the parts change; Highlights puts the
        // chosen parts' outlines on in its LateUpdate, so a frame later they show.
        private void LateUpdate() {
            LateInstructions();
            if (redraw <= 0 || image == null) return;
            redraw--;
            preview = view.Render(BackgroundColor, 1200, 900, preview);
            image.texture = preview;
        }

        private void Build() {
            PageStyle.Backdrop(transform);
            nav = PageStyle.Menu(transform, "Notebook", Builds.ModelExport.BuildName());
            card = PageStyle.Card(transform);
            Show(section);
        }

        private void Show(Section next) {
            section = next;
            PlayerPrefs.SetInt(Key + "Section", (int)next);
            if (next != Section.Pictures && picking) StopPicking(false);
            if (next != Section.Instructions) LeaveInstructions();
            if (next != Section.Exploded) LeaveExploded();
            if (loadedTab != next) {
                if (loadedTab.HasValue) SaveTab(loadedTab.Value);
                LoadTab(next);
                loadedTab = next;
            }
            FreeDrawing();
            foreach (Transform child in nav) Destroy(child.gameObject);
            foreach (Transform child in card) Destroy(child.gameObject);
            image = null;
            PageStyle.NavButton(nav, "Pictures", section == Section.Pictures, () => Show(Section.Pictures));
            PageStyle.NavButton(nav, "Exploded view", section == Section.Exploded, () => Show(Section.Exploded));
            PageStyle.NavButton(nav, "Drawings", section == Section.Drawings, () => Show(Section.Drawings));
            PageStyle.NavButton(nav, "Build instructions", section == Section.Instructions, () => Show(Section.Instructions));
            PageStyle.NavButton(nav, "Parts list", section == Section.Parts, () => Show(Section.Parts));
            PageStyle.NavButton(nav, "3D model", section == Section.Model, () => Show(Section.Model));
            var content = Ui.Rect("Content", card).Fill(32, 28, 32, 28);
            Ui.Column(content, 10f);
            if (section == Section.Pictures) PicturesPage(content);
            else if (section == Section.Instructions) InstructionsPage(content);
            else if (section == Section.Exploded) ExplodedPage(content);
            else if (section == Section.Drawings) DrawingPage(content);
            else if (section == Section.Parts) PartsPage(content);
            else ModelPage(content);
        }

        // ------------------------------------------------------------------ pictures

        private Color BackgroundColor => background == 0 ? new Color(0f, 0f, 0f, 0f) : background == 1 ? Color.white : PageStyle.Stage;

        private void PicturesPage(RectTransform content) {
            PageStyle.Heading(content, "Pictures", "The robot or some of its parts, from any angle. Saved in Pictures\\Protobot.");
            var middle = Ui.Rect("Middle", content);
            var row = Ui.Row(middle, 24f);
            row.childForceExpandHeight = true;
            middle.Size(-1, 380f);
            middle.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;

            // The preview: drag to turn, right/middle-drag to pan, scroll to zoom; clicks pick parts while choosing.
            var left = Ui.Rect("Left", middle);
            Ui.Column(left, 6f);
            left.Size(-1, -1, 1f);
            var frame = Ui.Image(left, "Picture", background == 1 ? Color.white : PageStyle.Stage, 12f);
            frame.gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            image = Ui.Rect("Preview", frame.transform).gameObject.AddComponent<RawImage>();
            image.color = Color.white;
            var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            aspect.aspectRatio = Aspect;
            image.gameObject.AddComponent<PreviewInput>().page = this;
            box = Ui.Image(image.transform, "Box", new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.18f)).rectTransform;
            box.gameObject.AddComponent<Outline>().effectColor = Theme.Accent;
            box.anchorMin = box.anchorMax = box.pivot = Vector2.zero;
            box.gameObject.SetActive(false);
            redraw = Mathf.Max(redraw, 1);
            var hint = picking
                ? "Click parts to add or remove them · Shift+drag a box to add many"
                : "Drag to turn · right-drag to pan · scroll to zoom";
            Ui.Text(left, "Hint", hint, 13f, picking ? Theme.Text : PageStyle.Faint, null, TextAlignmentOptions.Center).Size(-1, 20f);

            var options = Ui.Rect("Options", middle);
            Ui.Column(options, 6f);
            options.Size(380f, -1f, 0f);
            PageStyle.Label(options, "Angle");
            PageStyle.Pills(options, Angles.Take(3).Select(a => a.name).ToArray(), angle >= 0 && angle < 3 ? angle : -1, i => SetAngle(i));
            PageStyle.Pills(options, Angles.Skip(3).Select(a => a.name).ToArray(), angle >= 3 ? angle - 3 : -1, i => SetAngle(i + 3));
            Ui.Rect("Gap", options).Size(-1, 4f);
            PageStyle.Label(options, "View");
            PageStyle.Pills(options, new[] { "Perspective", "Flat (drawing)" }, view.orthographic ? 1 : 0, i => {
                view.orthographic = i == 1;
                PlayerPrefs.SetInt(TabKey(section, "Flat"), i);
                AfterViewChange();
                Show(section);
            });
            Ui.Rect("Gap", options).Size(-1, 4f);
            PageStyle.Label(options, "Parts");
            // V2 (polish): the drivetrain in one click (choosing it part by part was the confusing bit); "Pick parts" for
            // anything else.
            PageStyle.Pills(options, new[] { "Whole robot", "Drivetrain", chosenOnly && !drivetrainChosen && chosen.Count > 0 ? "Picked (" + chosen.Count + ")" : "Pick parts" },
                !chosenOnly ? 0 : drivetrainChosen ? 1 : 2, i => {
                    if (picking) StopPicking(false);
                    if (i == 0) {
                        chosenOnly = false;
                        Apply(true);
                    }
                    else if (i == 1) {
                        var drive = DrivetrainParts();
                        if (drive.Count == 0) {
                            Interface.Say("No drivetrain found: give the drive motors a Left or Right side (Robot > Devices)", false);
                            return;
                        }
                        chosen.Clear();
                        chosen.UnionWith(drive);
                        drivetrainChosen = true;
                        chosenOnly = true;
                        Apply(true);
                    }
                    else {
                        if (drivetrainChosen) chosen.Clear();
                        drivetrainChosen = false;
                        StartPicking();
                    }
                });
            if (chosenOnly && !drivetrainChosen) {
                var buttons = Ui.Rect("Choose", options);
                var buttonsRow = Ui.Row(buttons, 6f);
                buttonsRow.childForceExpandWidth = true;
                buttons.Size(-1, 36f);
                if (picking) {
                    var done = Ui.Button(buttons, "Done", "Done choosing", () => StopPicking(), true, 8f, Theme.FontSmall);
                    done.Size(-1, 36f, 1f);
                }
                else PageStyle.Soft(buttons, "Choose", "Change…", StartPicking, 36f).Size(-1, 36f, 1f);
                PageStyle.Soft(buttons, "Clear", "Clear", () => {
                    chosen.Clear();
                    Apply(false);
                }, 36f).Size(-1, 36f, 1f);
            }
            Ui.Rect("Gap", options).Size(-1, 4f);
            PageStyle.Label(options, "Background");
            PageStyle.Pills(options, Backgrounds, background, i => {
                background = i;
                PlayerPrefs.SetInt(TabKey(section, "Background"), i);
                Show(section);
            });
            Ui.Rect("Gap", options).Size(-1, 4f);
            PageStyle.Label(options, "Size");
            PageStyle.Pills(options, Widths.Select(w => w + " × " + w * 3 / 4).ToArray(), size, i => {
                size = i;
                PlayerPrefs.SetInt(Key + "Size", i);
                Show(section);
            });

            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            PageStyle.Soft(bottom, "View", "The view as you see it…", () => {
                Close();
                Builds.PictureSaver.Open();
            }, 48f);
            PageStyle.Soft(bottom, "Folder", "Show the folder", Builds.PictureSaver.OpenFolder, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var save = Ui.Button(bottom, "Save", "Save picture", Save, true, 10f, Theme.FontTitle);
            save.Size(200f, 48f);
            save.interactable = RobotPicture.BoundsOf(RobotPicture.Parts()) != null && !picking;
        }

        private void SetAngle(int i) {
            angle = i;
            PlayerPrefs.SetInt(TabKey(section, "Angle"), i);
            view.Fit(Angles[i].from, Aspect);
            AfterViewChange();
            Show(section);
        }

        // V2 (build 171): the exploded view and the instructions frame their own picture from the tab's side.
        private void AfterViewChange() {
            if (section == Section.Exploded) FitExploded();
            else if (section == Section.Instructions && stands != null) Repaginate();
            redraw = Mathf.Max(redraw, 2);
        }

        /// <summary>Angle, flat/perspective and background pills for a tab (the Exploded view and the instructions).</summary>
        private void ViewOptions(RectTransform options) {
            PageStyle.Label(options, "Angle");
            PageStyle.Pills(options, Angles.Take(3).Select(a => a.name).ToArray(), angle >= 0 && angle < 3 ? angle : -1, i => SetAngle(i));
            PageStyle.Pills(options, Angles.Skip(3).Select(a => a.name).ToArray(), angle >= 3 ? angle - 3 : -1, i => SetAngle(i + 3));
            PageStyle.Pills(options, new[] { "Perspective", "Flat (drawing)" }, view.orthographic ? 1 : 0, i => {
                view.orthographic = i == 1;
                PlayerPrefs.SetInt(TabKey(section, "Flat"), i);
                AfterViewChange();
                Show(section);
            });
            PageStyle.Label(options, "Background");
            PageStyle.Pills(options, Backgrounds, background, i => {
                background = i;
                PlayerPrefs.SetInt(TabKey(section, "Background"), i);
                redraw = Mathf.Max(redraw, 2);
                instrRedraw = Mathf.Max(instrRedraw, 2);
                Show(section);
            });
        }

        // What the picture shows: the chosen parts only once they're chosen (all, with the chosen ones outlined, while
        // choosing). `refit`: frame what's shown again from the same side.
        private void Apply(bool refit) {
            view.only.Clear();
            if (chosenOnly && !picking) foreach (var part in chosen) if (part != null) view.only.Add(part);
            view.outlines = picking;
            if (picking) Motion.Highlights.Set(HighlightKey, chosen, Theme.Accent, true);
            else Motion.Highlights.Clear(HighlightKey);
            if (refit) view.Fit(view.Facing, Aspect);
            Show(section);
            redraw = 2;   // the outlines are put on in Highlights' LateUpdate: they show a frame later
        }

        private bool drivetrainChosen;

        // The drivetrain: the drive motors (a Left or Right side) and the wheels, and every part inside their box (2"
        // round it sideways, up to 1" over the motors), so the frame they're on comes too but not what stands above it.
        private static HashSet<GameObject> DrivetrainParts() {
            var parts = RobotPicture.Parts().ToList();
            static bool IsWheel(string id) => id.StartsWith("OMNI") || id.StartsWith("WHEL") || id.StartsWith("TRAC") || id.StartsWith("VXWHEELS");
            var core = parts.Where(p => {
                var id = p.GetComponent<SavedObject>()?.id ?? "";
                return (id.StartsWith("MOTR") && Motion.Controls.Side(p) is "L" or "R") || IsWheel(id);
            }).ToList();
            if (!core.Any(p => (p.GetComponent<SavedObject>()?.id ?? "").StartsWith("MOTR"))) return new HashSet<GameObject>();
            var box = RobotPicture.BoundsOf(core);
            if (box == null) return new HashSet<GameObject>();
            var b = box.Value;
            var motors = RobotPicture.BoundsOf(core.Where(p => (p.GetComponent<SavedObject>()?.id ?? "").StartsWith("MOTR")));
            var top = Mathf.Max(b.max.y, motors?.max.y ?? b.max.y) + 1f;
            var min = b.min - new Vector3(2f, 2f, 2f);
            var max = new Vector3(b.max.x + 2f, top, b.max.z + 2f);
            var inside = parts.Where(p => {
                var c = RobotPicture.BoundsOf(new[] { p })?.center ?? p.transform.position;
                return c.x >= min.x && c.x <= max.x && c.y >= min.y && c.y <= max.y && c.z >= min.z && c.z <= max.z;
            }).ToList();
            // Screws, nuts and spacers only where they sit on a chosen part (else they float where a left-out part was).
            var bodies = inside.Where(p => !AssemblyOrder.IsFastener(p)).Select(p => RobotPicture.BoundsOf(new[] { p })).Where(x => x != null).Select(x => {
                var e = x.Value;
                e.Expand(0.3f);
                return e;
            }).ToList();
            return new HashSet<GameObject>(inside.Where(p => {
                if (!AssemblyOrder.IsFastener(p)) return true;
                var c = RobotPicture.BoundsOf(new[] { p })?.center ?? p.transform.position;
                return bodies.Any(b => b.Contains(c));
            }));
        }

        private void StartPicking() {
            picking = true;
            chosenOnly = true;
            Apply(false);
        }

        private void StopPicking(bool show = true) {
            picking = false;
            view.outlines = false;
            Motion.Highlights.Clear(HighlightKey);
            if (show) Apply(chosen.Count > 0);
        }

        private void Moved() {
            if (angle >= 0) {
                angle = -1;
                pillsStale = true;
            }
            redraw = Mathf.Max(redraw, 1);
        }

        // A drag or scroll ended: the angle pills let go of the preset (rebuilding during a drag would drop it).
        private void MoveEnded() {
            if (!pillsStale) return;
            pillsStale = false;
            Show(section);
        }

        // A click while choosing: the part under it in or out.
        private void Pick(Vector2 uv) {
            var ray = view.RayAt(uv, Aspect);
            const int skip = (1 << 2) | (1 << 5) | (1 << 9) | (1 << 11) | (1 << 12);
            var hits = Physics.RaycastAll(ray, 100000f, ~skip, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
            foreach (var hit in hits) {
                var saved = hit.collider.GetComponentInParent<SavedObject>();
                if (saved == null || saved.gameObject.IsDeleted()) continue;
                if (!chosen.Remove(saved.gameObject)) chosen.Add(saved.gameObject);
                Apply(false);
                return;
            }
        }

        // Shift+drag while choosing: every part whose middle is in the box is added.
        private void PickBox(Vector2 a, Vector2 b) {
            var min = Vector2.Min(a, b);
            var max = Vector2.Max(a, b);
            foreach (var part in RobotPicture.Parts()) {
                var bounds = RobotPicture.BoundsOf(new[] { part });
                if (bounds == null) continue;
                var uv = view.UvOf(bounds.Value.center, Aspect);
                if (uv == null) continue;
                var p = uv.Value;
                if (p.x >= min.x && p.x <= max.x && p.y >= min.y && p.y <= max.y) chosen.Add(part);
            }
            Apply(false);
        }

        private void Save() => Save(null);

        private void Save(string kind) {
            var width = Widths[size];
            var height = width * 3 / 4;
            var target = view.Render(BackgroundColor, width, height);
            if (target == null) return;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            RenderTexture.active = previous;
            target.Release();
            Destroy(target);
            if (background != 0) {
                var pixels = texture.GetPixels32();
                for (var i = 0; i < pixels.Length; i++) pixels[i].a = 255;
                texture.SetPixels32(pixels);
            }
            Directory.CreateDirectory(Builds.PictureSaver.Folder);
            var what = (angle >= 0 ? Angles[angle].name.ToLowerInvariant() : "view") + (view.orthographic ? " flat" : "")
                       + (view.only.Count > 0 || (kind != null && chosenOnly && chosen.Count > 0) ? " parts" : "") + (kind != null ? " " + kind : "");
            var path = Path.Combine(Builds.PictureSaver.Folder, Builds.ModelExport.BuildName() + " " + what + " "
                + DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture) + ".png");
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Destroy(texture);
            Audio.Sounds.Play(Audio.Sounds.Tick);
            Interface.Announce("Saved the picture in Pictures\\Protobot: " + Path.GetFileName(path));
        }

        // The preview's mouse: drag to turn, right/middle-drag to pan, scroll to zoom; while choosing parts a click
        // picks one and Shift+drag draws a box.
        private class PreviewInput : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler, IPointerClickHandler {
            public NotebookPage page;
            private bool boxing;
            private Vector2 boxStart;

            private RectTransform Rect => (RectTransform)transform;

            private Vector2 Uv(PointerEventData e) {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, e.position, null, out var local);
                var r = Rect.rect;
                return new Vector2((local.x - r.xMin) / Mathf.Max(r.width, 1f), (local.y - r.yMin) / Mathf.Max(r.height, 1f));
            }

            public void OnBeginDrag(PointerEventData e) {
                boxing = page.picking && e.button == PointerEventData.InputButton.Left && Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
                if (boxing) {
                    boxStart = Uv(e);
                    page.box.gameObject.SetActive(true);
                    ShowBox(boxStart, boxStart);
                }
            }

            public void OnDrag(PointerEventData e) {
                if (boxing) {
                    ShowBox(boxStart, Uv(e));
                    return;
                }
                var pixels = Rect.rect.height * Mathf.Max(Rect.lossyScale.y, 0.0001f);   // the picture's height on screen
                if (e.button == PointerEventData.InputButton.Left) page.view.Orbit(e.delta);
                else page.view.Pan(e.delta, pixels);
                page.Moved();
            }

            public void OnEndDrag(PointerEventData e) {
                if (!boxing) {
                    page.MoveEnded();
                    return;
                }
                boxing = false;
                page.box.gameObject.SetActive(false);
                page.PickBox(boxStart, Uv(e));
            }

            public void OnScroll(PointerEventData e) {
                if (Mathf.Abs(e.scrollDelta.y) < 0.01f) return;
                page.view.Zoom(Mathf.Sign(e.scrollDelta.y));
                page.Moved();
                page.MoveEnded();
            }

            public void OnPointerClick(PointerEventData e) {
                if (page.picking && e.button == PointerEventData.InputButton.Left && !e.dragging) page.Pick(Uv(e));
            }

            private void ShowBox(Vector2 a, Vector2 b) {
                var r = Rect.rect;
                var min = Vector2.Min(a, b);
                var max = Vector2.Max(a, b);
                page.box.anchoredPosition = new Vector2(min.x * r.width, min.y * r.height);
                page.box.sizeDelta = new Vector2((max.x - min.x) * r.width, (max.y - min.y) * r.height);
            }
        }

        // ------------------------------------------------------------------ parts and the model

        private void PartsPage(RectTransform content) {
            PageStyle.Heading(content, "Parts list", "Every part in the robot with its count, weight and VEX price, and what to order for it.");
            var parts = FindObjectsByType<SavedObject>(FindObjectsSortMode.None).Where(s => s.gameObject.activeInHierarchy && !s.gameObject.IsDeleted()).ToList();
            var top = Ui.Rect("Top", content);
            Ui.Row(top, 0f, null, TextAnchor.UpperLeft);
            var facts = Ui.Rect("Facts", top);
            Ui.Column(facts, 6f);
            facts.Size(420f, -1f, 0f);
            Ui.Rect("Space", top).Size(-1, -1, 1f);
            PageStyle.Fact(facts, "Parts", parts.Count.ToString(CultureInfo.InvariantCulture));
            PageStyle.Fact(facts, "Kinds", parts.Select(p => p.id).Distinct().Count().ToString(CultureInfo.InvariantCulture));
            var weight = TopBar.Weight;
            if (!string.IsNullOrEmpty(weight)) PageStyle.Fact(facts, "Weight", weight);
            Ui.Rect("Space", content).gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var openList = Ui.Button(bottom, "Open", "Open the parts list", Builds.PartsListWindow.Open, true, 10f, Theme.FontTitle);
            openList.Size(240f, 48f);
        }

        private void ModelPage(RectTransform content) {
            PageStyle.Heading(content, "3D model", "The robot as a 3D file: OBJ with its colors for rendering, or STL for 3D printing and CAD, in inches or millimeters.");
            Ui.Rect("Space", content).gameObject.GetOrAdd<LayoutElement>().flexibleHeight = 1f;
            var bottom = Ui.Rect("Bottom", content);
            Ui.Row(bottom, 10f);
            bottom.Size(-1, 48f);
            Ui.Rect("Space", bottom).Size(-1, -1, 1f);
            var export = Ui.Button(bottom, "Export", "Export…", Builds.ModelExport.Open, true, 10f, Theme.FontTitle);
            export.Size(200f, 48f);
        }
    }
}
