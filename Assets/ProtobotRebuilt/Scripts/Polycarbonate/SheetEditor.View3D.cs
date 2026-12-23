using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Protobot.Interface;
using UnityEngine.UI;

namespace Protobot.Polycarb {
    // V2 (build 203, #44): the parts shown with the sketch, as whole models with the plastic see-through round them.
    // On the flat sheet they're on a small stage of their own far below the build (the picture layer, its own camera and
    // lights), drawn behind the sketch's lines only when something changed; the view can be turned in 3D (right drag) and
    // the sketch turns with it. Sketching on the robot they stand in the build itself.
    public partial class SheetEditor {
        private static readonly Vector3 StagePlace = new(0f, -7000f, 0f);
        private static readonly Color StageBack = new(0.1f, 0.11f, 0.13f, 1f);   // the drawing area's own color

        // The view of the flat sheet: 90 = from straight above.
        private float pitch = 90f, yaw;
        private bool orbiting;
        private bool Turned => !inPlace && stage == Stage.Sketch && (pitch < 89.9f || Mathf.Abs(yaw) > 0.01f);

        private Transform stageRoot;
        private Camera stageCamera;
        private RawImage stageImage;
        private RenderTexture stageTexture;
        private readonly List<Light> stageLights = new();
        private MeshFilter slab;
        private Material slabMaterial;
        private int slabKey;
        private string stageKey;
        private readonly Dictionary<int, MeshRenderer> guideObjects = new();

        private bool GuidesShown => showGuides && stage == Stage.Sketch && sketch.guides.Count > 0;

        // The turned view: which way right, up and into the screen are, in the sheet's space (x, height, y).
        private void ViewAxes(out Vector3 right, out Vector3 up, out Vector3 forward) {
            float p = pitch * Mathf.Deg2Rad, y = yaw * Mathf.Deg2Rad;
            right = new Vector3(Mathf.Cos(y), 0f, -Mathf.Sin(y));
            up = new Vector3(Mathf.Sin(y) * Mathf.Sin(p), Mathf.Cos(p), Mathf.Cos(y) * Mathf.Sin(p));
            forward = Vector3.Cross(right, up);
        }

        private Vector2 TurnedToCanvas(Vector2 inches, float height) {
            ViewAxes(out var right, out var up, out _);
            var c = ViewCenter;
            var q = new Vector3(inches.x - c.x, height, inches.y - c.y);
            return canvasRect.rect.center + new Vector2(Vector3.Dot(q, right), Vector3.Dot(q, up)) * zoom;
        }

        private Vector2 CanvasToTurned(Vector2 canvas) {
            var flat = (canvas - canvasRect.rect.center) / zoom;
            float s = Mathf.Sin(yaw * Mathf.Deg2Rad), c = Mathf.Cos(yaw * Mathf.Deg2Rad);
            var y = flat.y / Mathf.Max(0.05f, Mathf.Sin(pitch * Mathf.Deg2Rad));
            return ViewCenter + new Vector2(flat.x * c + y * s, y * c - flat.x * s);
        }

        private void Orbit(Vector2 delta) {
            yaw = Mathf.Repeat(yaw + delta.x * 0.35f + 180f, 360f) - 180f;
            pitch = Mathf.Clamp(pitch + -delta.y * 0.35f, 12f, 90f);
        }

        private void SetTurned(bool on) {
            var middle = ViewCenter;
            pitch = on ? 38f : 90f;
            yaw = on ? 28f : 0f;
            pan = canvasRect.rect.size / 2f - middle * zoom;
            BuildSide();
        }

        // ------------------------------------------------------------------ the stage

        private void UpdateStage() {
            var on = GuidesShown;
            if (stageImage != null) stageImage.enabled = on && !inPlace;
            HideOldPiece(on && inPlace && slab != null && slab.gameObject.activeSelf);
            if (!on) {
                if (stageRoot != null) stageRoot.gameObject.SetActive(false);
                return;
            }
            if (stageRoot == null) MakeStage();
            stageRoot.gameObject.SetActive(true);
            if (inPlace) stageRoot.SetPositionAndRotation(FramePlane.origin, FramePlane.Rotation);
            else stageRoot.SetPositionAndRotation(StagePlace, Quaternion.identity);
            ShowGuideObjects();
            ShowSlab();
            if (!inPlace) RenderStage();
        }

        // Editing a piece on the robot: the sheet as it's drawn now stands in for it (its old shape would fill new holes).
        private readonly List<Renderer> oldPieceOff = new();

        private void HideOldPiece(bool hide) {
            if (hide == oldPieceOff.Count > 0) return;
            foreach (var r in oldPieceOff)
                if (r != null) r.enabled = true;
            oldPieceOff.Clear();
            if (!hide || placedPiece == null) return;
            foreach (var r in placedPiece.GetComponentsInChildren<Renderer>())
                if (r.enabled) {
                    r.enabled = false;
                    oldPieceOff.Add(r);
                }
        }

        private void MakeStage() {
            stageRoot = new GameObject("Plastic Editor Stage").transform;
            slab = new GameObject("Plastic").AddComponent<MeshFilter>();
            slab.transform.SetParent(stageRoot, false);
            slab.gameObject.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            stageCamera = new GameObject("Camera").AddComponent<Camera>();
            stageCamera.transform.SetParent(stageRoot, false);
            stageCamera.enabled = false;   // rendered by hand
            stageCamera.cullingMask = 1 << Custom.Thumbnails.PictureLayer;
            stageCamera.clearFlags = CameraClearFlags.SolidColor;
            stageCamera.backgroundColor = StageBack;
            stageCamera.orthographic = true;
            stageCamera.allowHDR = false;
            foreach (var (angles, strength) in new[] { (new Vector3(55f, -25f, 0f), 1.25f), (new Vector3(30f, 150f, 0f), 0.35f) }) {
                var light = new GameObject("Light").AddComponent<Light>();
                light.transform.SetParent(stageRoot, false);
                light.transform.localRotation = Quaternion.Euler(angles);
                light.type = LightType.Directional;
                light.cullingMask = 1 << Custom.Thumbnails.PictureLayer;
                light.intensity = strength;
                light.shadows = LightShadows.None;
                light.enabled = false;   // only while its picture is taken
                stageLights.Add(light);
            }
        }

        // Each part where its place says; one still standing in the build right there isn't drawn twice.
        private void ShowGuideObjects() {
            var layer = inPlace ? 0 : Custom.Thumbnails.PictureLayer;
            foreach (var id in guideObjects.Keys.Where(id => sketch.guides.All(g => g.id != id)).ToList()) {
                if (guideObjects[id] != null) {
                    guideObjects[id].gameObject.SetActive(false);   // (gone from the picture taken now, not only next frame)
                    Destroy(guideObjects[id].gameObject);
                }
                guideObjects.Remove(id);
            }
            foreach (var guide in sketch.guides) {
                var model = ModelOf(guide);
                if (model == null) continue;
                if (!guideObjects.TryGetValue(guide.id, out var shown) || shown == null) {
                    shown = new GameObject("Shown " + guide.name).AddComponent<MeshRenderer>();
                    shown.transform.SetParent(stageRoot, false);
                    shown.gameObject.AddComponent<MeshFilter>();
                    guideObjects[guide.id] = shown;
                }
                shown.GetComponent<MeshFilter>().sharedMesh = model.mesh;
                shown.sharedMaterials = model.materials;
                shown.gameObject.layer = layer;
                shown.transform.localPosition = guide.position;
                shown.transform.localRotation = guide.rotation;
                shown.enabled = !(inPlace && StandsInBuild(guide, shown.transform));
            }
        }

        private bool StandsInBuild(GuidePart guide, Transform at) =>
            guideSources.TryGetValue(guide.id, out var source) && source != null && source.activeInHierarchy && !FeaturePicker.Hidden.Contains(source)
            && (source.transform.position - at.position).sqrMagnitude < 1e-5f && Quaternion.Angle(source.transform.rotation, at.rotation) < 0.1f;

        // The plastic: the piece's areas at their thickness, or the whole sheet while nothing's drawn.
        private void ShowSlab() {
            var areas = PieceAreas();
            var key = version * 31 + Mathf.RoundToInt(thickness * 10000f) + (inPlace ? 7 : 0) + sketch.chosen.Count * 977 + (regions == null ? 0 : regions.faces.Count * 131);
            slab.gameObject.layer = inPlace ? 0 : Custom.Thumbnails.PictureLayer;
            slab.gameObject.SetActive(areas.Count > 0 || !inPlace);
            if (key != slabKey || slab.sharedMesh == null) {
                slabKey = key;
                var size = SheetSize;
                var loops = areas.Count > 0 ? regions.Outline(areas) : new List<List<Vector2>> { new() { Vector2.zero, new Vector2(size.x, 0f), size, new Vector2(0f, size.y) } };
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                foreach (var outer in loops.Where(l => Regions.SignedArea(l) > 0f)) {
                    var holes = loops.Where(l => Regions.SignedArea(l) <= 0f && Geometry.MeshSlicer.Contains(outer, l[0])).ToList();
                    PolyPart.Cap(outer, holes, thickness / 2f, true, vertices, triangles);
                    PolyPart.Cap(outer, holes, -thickness / 2f, false, vertices, triangles);
                    PolyPart.Walls(outer, thickness / 2f, vertices, triangles);
                    foreach (var hole in holes) PolyPart.Walls(hole, thickness / 2f, vertices, triangles);
                }
                if (slab.sharedMesh != null) Destroy(slab.sharedMesh);
                var mesh = new Mesh { name = "Plastic", indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                slab.sharedMesh = mesh;
                stageKey = null;
            }
            slab.transform.localPosition = new Vector3(0f, thickness / 2f, 0f);
            if (slabMaterial == null) {
                slabMaterial = new Material(Interface.Interface.Instance.polycarbMaterial) { name = "Plastic Editor Sheet" };
                slab.GetComponent<MeshRenderer>().sharedMaterial = slabMaterial;
            }
            // See-through whatever it's cut from, so the part shows in it and under it.
            var color = PlasticMaterials.Find(finish).color;
            color.a = Mathf.Clamp(color.a, 0.3f, 0.5f);
            if (slabMaterial.color != color) {
                slabMaterial.color = color;
                if (slabMaterial.HasProperty("_BaseColor")) slabMaterial.SetColor("_BaseColor", color);
                stageKey = null;
            }
        }

        private void RenderStage() {
            var rect = canvasRect.rect;
            var scale = canvasRect.lossyScale.x;
            var width = Mathf.Clamp(Mathf.RoundToInt(rect.width * scale), 16, 3840);
            var height = Mathf.Clamp(Mathf.RoundToInt(rect.height * scale), 16, 2160);
            var key = string.Join("|", width, height, zoom, pan.x, pan.y, pitch, yaw, version, thickness, string.Join(";", sketch.guides.Select(g => g.id + g.position.ToString("F4") + g.rotation.ToString("F4"))));
            if (key == stageKey && stageTexture != null && stageTexture.IsCreated()) return;
            stageKey = key;
            if (stageTexture == null || stageTexture.width != width || stageTexture.height != height) {
                if (stageTexture != null) {
                    stageCamera.targetTexture = null;
                    stageTexture.Release();
                    Destroy(stageTexture);
                }
                stageTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { name = "Plastic Editor", antiAliasing = 4 };
                stageCamera.targetTexture = stageTexture;
                stageImage.texture = stageTexture;
            }
            ViewAxes(out var right, out var up, out var forward);
            var c = ViewCenter;
            stageCamera.orthographicSize = rect.height / 2f / zoom;
            stageCamera.aspect = (float)width / height;
            stageCamera.nearClipPlane = 1f;
            stageCamera.farClipPlane = 400f;
            stageCamera.transform.localPosition = new Vector3(c.x, thickness, c.y) - forward * 200f;
            stageCamera.transform.localRotation = Quaternion.LookRotation(forward, up);
            var ambient = RenderSettings.ambientLight;
            foreach (var light in stageLights) light.enabled = true;
            RenderSettings.ambientLight = ambient * 0.7f;
            try { stageCamera.Render(); }
            finally {
                RenderSettings.ambientLight = ambient;
                foreach (var light in stageLights) light.enabled = false;
            }
        }

        private void MakeStageImage() {
            stageImage = Ui.Rect("Parts", canvasRect).Fill().gameObject.AddComponent<RawImage>();
            stageImage.raycastTarget = false;
            stageImage.enabled = false;
        }

        private void FreeStage() {
            HideOldPiece(false);
            foreach (var model in guideModels.Values) model?.Free();
            guideModels.Clear();
            guideObjects.Clear();
            if (slab != null && slab.sharedMesh != null) Destroy(slab.sharedMesh);
            if (slabMaterial != null) Destroy(slabMaterial);
            if (stageCamera != null) stageCamera.targetTexture = null;
            if (stageTexture != null) {
                stageTexture.Release();
                Destroy(stageTexture);
            }
            if (stageRoot != null) Destroy(stageRoot.gameObject);
        }
    }
}
