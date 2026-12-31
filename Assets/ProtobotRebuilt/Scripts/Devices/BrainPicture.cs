using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Protobot.Custom;
using Protobot.Interface;
using Protobot.Motion;
using Protobot.RobotCode;
using Protobot.StateSystems;
using SFB;
using TMPro;
using UnityEngine;

namespace Protobot.Devices {
    /// <summary>
    /// V2 (a player's ask, #53): the player's own picture on the V5 Brain's screen, in the build and in renders. Chosen on
    /// the Devices panel's Brain screen card or from the Brain's right-click menu. The file is shrunk to the screen's
    /// 480 x 240 pixels and kept in the part's saved state ("screen:&lt;base64 PNG or JPG&gt;", 30 KB at most), so it goes with the
    /// build file, copies, mirrors and undo; the player's own file isn't needed again. While a robot program draws on the
    /// screen, this shows the program's drawing instead, and the picture again when the program ends.
    /// </summary>
    public class BrainPicture : MonoBehaviour {
        private const string Key = "screen", ChildName = "Screen Picture";
        private const int Width = BrainCanvas.Width, Height = BrainCanvas.Height;
        // The whole panel is 480 x 272 (a real Brain keeps 32 rows for its status bar): the picture is in its middle.
        internal const int PanelHeight = 272;
        private const int Margin = (PanelHeight - Height) / 2;
        private const int ByteLimit = 30 * 1024;
        // The screen's window on the Brain's model (inches, the model's own axes): its top is +Y, and with the power
        // button on the right, as it's read, right is -X and up is -Z.
        private static readonly Vector3 ScreenCenter = new(0.205f, 0.547f, 0f);   // glass at 0.541, the rim round it at 0.556
        private const float ScreenWidth = 3.78f;

        private static readonly List<BrainPicture> all = new();
        /// <summary>The Brains in the build (not one being placed).</summary>
        public static IEnumerable<BrainPicture> InBuild => all.Where(b => b != null && b.TryGetComponent(out SavedObject _) && !b.gameObject.IsDeleted()
                                                                          && b.gameObject.layer != Placement.PLACEMENT_LAYER);

        private MeshRenderer own, body;
        private Material material;
        private Texture2D picture;
        private string seenState, seenToken;

        public static bool Is(string id) => id == "BRAN" || id.StartsWith("BRAN-");

        public bool HasPicture => picture != null;
        /// <summary>What its screen shows now (480 x 272), or null: nothing of the player's on it.</summary>
        public Texture Shown => material != null && picture != null ? material.GetTexture(BaseMap) : null;
        /// <summary>Goes up whenever the picture changes.</summary>
        public int Version { get; private set; }

        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        private void OnEnable() => all.Add(this);

        private void OnDisable() {
            all.Remove(this);
            if (all.Count == 0) ProgramScreen.Release();
        }

        private void OnDestroy() {
            if (picture != null) Destroy(picture);
            if (material != null) Destroy(material);
        }

        private void LateUpdate() {
            Refresh();
            if (!RobotProgram.Active) ProgramScreen.Release();
            if (own == null || picture == null) return;
            // It goes with its Brain: hidden while that's dragged, deleted, or drawn by the simulation's copy.
            if (own.gameObject.layer != gameObject.layer) own.gameObject.layer = gameObject.layer;
            var on = body == null || body.enabled && !body.forceRenderingOff;
            if (own.enabled != on) own.enabled = on;
            // The simulation draws a copy with this same material, so it follows too.
            Texture now = picture;
            if (ProgramDraws()) now = ProgramScreen.Draw(RobotProgram.Current.Brain.screen);
            if (material.GetTexture(BaseMap) != now) material.SetTexture(BaseMap, now);
        }

        // A program is running on this Brain's robot and has put something on its screen.
        private bool ProgramDraws() => RobotProgram.Active && RobotProgram.Current.Brain.screen.Version > 0
                                       && (Sandbox.RobotOf == null || Sandbox.RobotOf(gameObject) == Sandbox.LocalRobot);

        /// <summary>Makes the screen show what the part's saved state holds (nothing to do unless that changed).</summary>
        public void Refresh() {
            if (!TryGetComponent(out SavedObject saved) || ReferenceEquals(saved.state, seenState)) return;
            seenState = saved.state;
            var token = Dynamics.Token(gameObject, Key);
            if (token == seenToken) return;
            seenToken = token;
            Version++;
            if (picture != null) Destroy(picture);
            picture = Read(token);
            var child = transform.Find(ChildName);   // (a copied Brain comes with its original's)
            if (picture == null) {
                if (child != null) {
                    child.gameObject.SetActive(false);   // gone now, not at the frame's end
                    child.name = "Removed";
                    Destroy(child.gameObject);
                }
                own = null;
                return;
            }
            if (child == null) {
                child = new GameObject(ChildName) { layer = gameObject.layer }.transform;
                child.SetParent(transform, false);
                child.gameObject.AddComponent<MeshFilter>();
                child.gameObject.AddComponent<MeshRenderer>();
            }
            if (material == null) material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = ChildName };
            material.SetTexture(BaseMap, picture);
            child.GetComponent<MeshFilter>().sharedMesh = Panel;
            own = child.GetComponent<MeshRenderer>();
            own.sharedMaterial = material;
            own.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            own.receiveShadows = false;
            body = GetComponent<MeshRenderer>();
        }

        /// <summary>V2: true for the picture itself, which isn't part of the Brain's shape (a 3D model file leaves it out).</summary>
        public static bool IsPicture(Renderer renderer) => renderer.name == ChildName && renderer.transform.parent != null
                                                          && renderer.transform.parent.GetComponent<BrainPicture>() != null;

        private static Mesh panel;
        private static Mesh Panel {   // one for every Brain
            get {
                if (panel != null) return panel;
                var w = ScreenWidth / 2f;
                var h = w * PanelHeight / Width;
                panel = new Mesh { name = ChildName };
                panel.SetVertices(new[] { ScreenCenter + new Vector3(w, 0f, h), ScreenCenter + new Vector3(-w, 0f, h),
                                          ScreenCenter + new Vector3(w, 0f, -h), ScreenCenter + new Vector3(-w, 0f, -h) });
                panel.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
                panel.SetNormals(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                panel.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
                panel.RecalculateBounds();
                return panel;
            }
        }

        // The saved picture on the whole panel, or null: none, or not one this app wrote.
        private static Texture2D Read(string token) {
            if (string.IsNullOrEmpty(token) || token.Length > ByteLimit * 2) return null;
            Texture2D small = null;
            try {
                var bytes = Convert.FromBase64String(token);
                // (a PNG says its size at its start: a file made by hand could unpack to gigabytes)
                if (bytes.Length < 24 || bytes[0] == 0x89 && ((bytes[16] | bytes[17] | bytes[20] | bytes[21]) != 0 || bytes[18] > 1 || bytes[22] > 0)) return null;
                small = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!small.LoadImage(bytes) || small.width != Width || small.height != Height) return null;
                var pixels = new Color32[Width * PanelHeight];
                Array.Fill(pixels, new Color32(0, 0, 0, 255));
                Array.Copy(small.GetPixels32(), 0, pixels, Margin * Width, Width * Height);
                var made = new Texture2D(Width, PanelHeight, TextureFormat.RGBA32, true) {
                    name = ChildName, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4,
                };
                made.SetPixels32(pixels);
                made.Apply(true);
                return made;
            }
            catch (FormatException) { return null; }
            finally { if (small != null) Destroy(small); }
        }

        /// <summary>V2: a part's saved state without the picture. Matches with strangers and shared replays don't send the
        /// player's own photos (Build together, joined with a code, does).</summary>
        public static string Without(string partId, string states) {
            if (partId == null || !Is(partId) || string.IsNullOrEmpty(states) || !states.Contains(Key + ":")) return states;
            return string.Concat(states.Split(';').Where(e => e.Length > 0 && !e.StartsWith(Key + ":", StringComparison.Ordinal)).Select(e => e + ";"));
        }

        // ------------------------------------------------------------------ choosing one

        /// <summary>Asks for a picture file and puts it on the screen.</summary>
        public void Choose() {
            if (Simulating()) return;
            var paths = StandaloneFileBrowser.OpenFilePanel("Picture for the Brain's screen", "", new[] { new ExtensionFilter("Pictures", "png", "jpg", "jpeg") }, false);
            InputEvents.TextInput.AfterFileWindow();
            if (paths == null || paths.Length == 0 || string.IsNullOrEmpty(paths[0])) return;
            byte[] bytes;
            try { bytes = File.ReadAllBytes(paths[0]); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
                Refuse("Couldn't open that picture: " + e.Message);
                return;
            }
            var made = Shrink(bytes);
            if (made == null) Refuse("That file isn't a picture Protobot can read: use a PNG or JPG");
            else Set(Convert.ToBase64String(made));
        }

        public void Remove() {
            if (!Simulating()) Set(null);
        }

        private static bool Simulating() {
            if (!Sandbox.Running) return false;
            Refuse("Stop the simulation to change the Brain's picture");
            return true;
        }

        private static void Refuse(string why) {
            Interface.Interface.Say(why, false);
            Audio.Sounds.Play(Audio.Sounds.Error);
        }

        private void Set(string token) {
            var before = new PictureElement(gameObject);
            if (before.Token == token) return;
            Dynamics.SetToken(gameObject, Key, token);
            Refresh();
            StateSystem.AddElement(before);
            StateSystem.AddState(new PictureElement(gameObject));
            Audio.Sounds.Play(Audio.Sounds.Tick);
        }

        /// <summary>A Brain's picture, for undo.</summary>
        private class PictureElement : IElement {
            private readonly GameObject part;
            public readonly string Token;

            public PictureElement(GameObject part) {
                this.part = part;
                Token = Dynamics.Token(part, Key);
            }

            public void Load() {
                if (part != null) Dynamics.SetToken(part, Key, Token);   // (LateUpdate shows it)
            }
        }

        // ------------------------------------------------------------------ to the screen's size

        // The picture as the screen's 480 x 240 pixels, as a PNG or JPG that isn't too big for a build file; null when it
        // can't be read. The whole picture shows, on black; one that's nearly the screen's shape fills it.
        private static byte[] Shrink(byte[] file) {
            if (!(file.Length > 24 && (file[0] == 0x89 && file[1] == 'P' || file[0] == 0xFF && file[1] == 0xD8))) return null;
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            RenderTexture target = null;
            Texture2D copy = null, result = null;
            var active = RenderTexture.active;
            try {
                if (!source.LoadImage(file) || source.width < 1 || source.height < 1) return null;
                var way = Orientation(file);
                var turned = way >= 5;   // on its side in the file, as phones save them
                var shape = turned ? source.height / (float)source.width : source.width / (float)source.height;
                var screen = Width / (float)Height;
                int w = Width, h = Height;
                Vector2 part = Vector2.one;   // the share of the picture that shows
                if (shape > screen * 0.88f && shape < screen / 0.88f)
                    part = shape > screen ? new Vector2(screen / shape, 1f) : new Vector2(1f, shape / screen);
                else if (shape > screen) h = Mathf.Max(1, Mathf.RoundToInt(Width / shape));
                else w = Mathf.Max(1, Mathf.RoundToInt(Height * shape));
                if (turned) part = new Vector2(part.y, part.x);
                int rw = turned ? h : w, rh = turned ? w : h;
                target = RenderTexture.GetTemporary(rw, rh, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(source, target, part, (Vector2.one - part) / 2f);
                RenderTexture.active = target;
                copy = new Texture2D(rw, rh, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, rw, rh), 0, 0);
                var read = copy.GetPixels32();   // bottom row first

                var pixels = new Color32[Width * Height];
                Array.Fill(pixels, new Color32(0, 0, 0, 255));
                int left = (Width - w) / 2, top = (Height - h) / 2;
                for (var y = 0; y < h; y++)
                    for (var x = 0; x < w; x++) {
                        var (sx, sy) = way switch {   // from the top left, as the file's orientation says
                            2 => (rw - 1 - x, y),
                            3 => (rw - 1 - x, rh - 1 - y),
                            4 => (x, rh - 1 - y),
                            5 => (y, x),
                            6 => (y, rh - 1 - x),
                            7 => (rw - 1 - y, rh - 1 - x),
                            8 => (rw - 1 - y, x),
                            _ => (x, y),
                        };
                        var c = read[(rh - 1 - sy) * rw + sx];
                        pixels[(Height - 1 - top - y) * Width + left + x] = new Color32((byte)(c.r * c.a / 255), (byte)(c.g * c.a / 255), (byte)(c.b * c.a / 255), 255);
                    }
                result = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                result.SetPixels32(pixels);
                result.Apply(false);
                var bytes = result.EncodeToPNG();   // sharp, for logos and drawings
                for (var quality = 90; bytes.Length > ByteLimit && quality >= 10; quality -= 10) bytes = result.EncodeToJPG(quality);
                return bytes;
            }
            finally {
                RenderTexture.active = active;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                Destroy(source);
                if (copy != null) Destroy(copy);
                if (result != null) Destroy(result);
            }
        }

        // Which way up a JPG says it is (its EXIF orientation, 1-8): Unity's reader ignores it, and phone photos lay on their side.
        private static int Orientation(byte[] f) {
            if (f[0] != 0xFF) return 1;
            for (var i = 2; i + 4 < f.Length && f[i] == 0xFF;) {
                var marker = f[i + 1];
                var length = f[i + 2] << 8 | f[i + 3];
                if (marker == 0xDA || length < 2) break;   // the picture itself starts
                var tiff = i + 10;
                if (marker == 0xE1 && tiff + 8 < f.Length && f[i + 4] == 'E' && f[i + 5] == 'x' && f[i + 6] == 'i' && f[i + 7] == 'f') {
                    var little = f[tiff] == 'I';
                    int Two(int at) => at < 0 || at + 1 >= f.Length ? 0 : little ? f[at] | f[at + 1] << 8 : f[at] << 8 | f[at + 1];
                    var list = tiff + (little ? Two(tiff + 4) | Two(tiff + 6) << 16 : Two(tiff + 4) << 16 | Two(tiff + 6));
                    var count = Two(list);
                    for (var e = 0; e < count; e++) {
                        var at = list + 2 + e * 12;
                        if (Two(at) != 0x0112) continue;
                        var value = Two(at + 8);
                        return value is >= 1 and <= 8 ? value : 1;
                    }
                    return 1;
                }
                i += 2 + length;
            }
            return 1;
        }

        // ------------------------------------------------------------------ the running program's screen

        /// <summary>The program's screen as a texture (its pixels, and its texts over them as the code window's Brain screen
        /// tab lays them out), drawn far below the build only when it changed, 10 times a second at most.</summary>
        private static class ProgramScreen {
            private static GameObject stage;
            private static Camera camera;
            private static RenderTexture target;
            private static Texture2D pixels;
            private static Material sheet;
            private static readonly List<TextMeshPro> lines = new();
            private static BrainCanvas drawn;
            private static int version;
            private static float next;

            public static Texture Draw(BrainCanvas canvas) {
                if (stage == null) Make();
                if (canvas == drawn && (canvas.Version == version || Time.unscaledTime < next)) return target;
                drawn = canvas;
                version = canvas.Version;
                next = Time.unscaledTime + 0.1f;
                pixels.SetPixels32(canvas.front.pixels);
                pixels.Apply(false);
                var texts = canvas.front.texts;
                for (var i = 0; i < texts.Count; i++) {
                    if (i == lines.Count) lines.Add(Line());
                    var t = texts[i];
                    var line = lines[i];
                    line.gameObject.SetActive(true);
                    line.font = t.mono ? MonoFont.Get : Theme.Regular;
                    line.fontSize = t.size * 0.9f;
                    line.color = t.color;
                    line.text = t.mono ? "<mspace=" + (t.size * 0.5f).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "><noparse>" + t.text + "</noparse>"
                                       : "<noparse>" + t.text + "</noparse>";
                    line.rectTransform.sizeDelta = new Vector2(Mathf.Max(4f, t.width + 4f), t.size + 4f) / 10f;
                    line.transform.localPosition = new Vector3(t.x - Width / 2f, Height / 2f - t.y, 5f);
                    line.ForceMeshUpdate();
                }
                for (var i = texts.Count; i < lines.Count; i++)
                    if (lines[i].gameObject.activeSelf) lines[i].gameObject.SetActive(false);
                camera.Render();
                return target;
            }

            // One unit is one pixel; the camera looks along +Z at the middle of the panel.
            private static void Make() {
                stage = new GameObject("Brain Program Screen");
                stage.transform.position = new Vector3(0f, -9000f, 0f);
                target = new RenderTexture(Width, PanelHeight, 24, RenderTextureFormat.ARGB32) {
                    name = "Brain Program Screen", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4,
                };
                camera = new GameObject("Camera").AddComponent<Camera>();
                camera.enabled = false;   // only when asked
                camera.transform.SetParent(stage.transform, false);
                camera.cullingMask = 1 << Thumbnails.PictureLayer;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.allowHDR = false;
                camera.orthographic = true;
                camera.orthographicSize = PanelHeight / 2f;
                camera.aspect = Width / (float)PanelHeight;
                camera.nearClipPlane = 1f;
                camera.farClipPlane = 20f;
                camera.targetTexture = target;
                pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                sheet = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                sheet.SetTexture(BaseMap, pixels);
                var back = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(back.GetComponent<Collider>());
                back.layer = Thumbnails.PictureLayer;
                back.transform.SetParent(stage.transform, false);
                back.transform.localPosition = new Vector3(0f, 0f, 10f);
                back.transform.localScale = new Vector3(Width, Height, 1f);
                back.GetComponent<MeshRenderer>().sharedMaterial = sheet;
            }

            private static TextMeshPro Line() {
                var go = new GameObject("Line") { layer = Thumbnails.PictureLayer };
                go.transform.SetParent(stage.transform, false);
                go.transform.localScale = Vector3.one * 10f;   // a TextMeshPro's font size is tenths of a unit
                var line = go.AddComponent<TextMeshPro>();
                line.rectTransform.pivot = new Vector2(0f, 1f);
                line.alignment = TextAlignmentOptions.TopLeft;
                line.textWrappingMode = TextWrappingModes.NoWrap;
                line.overflowMode = TextOverflowModes.Overflow;
                line.richText = true;
                return line;
            }

            public static void Release() {
                if (stage == null) return;
                camera.targetTexture = null;
                stage.SetActive(false);
                Destroy(stage);
                target.Release();
                Destroy(target);
                Destroy(pixels);
                Destroy(sheet);
                stage = null;
                drawn = null;
                lines.Clear();
            }
        }
    }
}
