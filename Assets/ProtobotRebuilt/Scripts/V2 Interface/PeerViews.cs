using System.Collections.Generic;
using Protobot.Online;
using UnityEngine;

namespace Protobot.Interface {
    // V2 (polish): while building together, each other person shows where they are: a small camera in their color
    // floating where they look from (turned the way they look, gliding as they move), their name over it, and a dot
    // with their name where their mouse points on the build. Nothing is shown for someone silent for 5 s.
    public class PeerViews : MonoBehaviour {
        private class Shown {
            public GameObject body;
            public Vector3 at, pointer;
            public Quaternion turn;
            public bool placed, pointerPlaced;
        }

        private readonly Dictionary<int, Shown> shown = new();
        private Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Make() {
            if (!Application.isPlaying || Application.isBatchMode) return;
            var go = new GameObject("Peer Views") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            go.AddComponent<PeerViews>();
        }

        private void Update() {   // (Update: the overlay draws what was given before its LateUpdate)
            var people = BuildTogether.People;
            var mine = BuildTogether.MySeat;
            var seen = new HashSet<int>();
            var view = Camera.main;
            foreach (var p in people) {
                if (p.seat == mine || !p.hasCamera || Time.unscaledTime - p.heard > 5f || view == null) continue;
                seen.Add(p.seat);
                if (!shown.TryGetValue(p.seat, out var s)) shown[p.seat] = s = new Shown();
                if (s.body == null) s.body = MakeCamera(p.Color);
                // Glide toward the last pose heard (10 a second) so it moves smoothly.
                var k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 14f);
                s.at = s.placed ? Vector3.Lerp(s.at, p.camera, k) : p.camera;
                s.turn = s.placed ? Quaternion.Slerp(s.turn, p.cameraTurn, k) : p.cameraTurn;
                s.placed = true;
                s.body.transform.SetPositionAndRotation(s.at, s.turn);
                // As big on screen wherever it is (about 3% of the view's height), never inside our own camera.
                var distance = Vector3.Distance(view.transform.position, s.at);
                s.body.transform.localScale = Vector3.one * Mathf.Max(0.5f, distance * 0.04f);
                s.body.SetActive(distance > 1f);
                Overlay.Begin();
                if (Overlay.ToScreen(s.at, out var c)) Overlay.Text(c + new Vector2(0f, 26f), p.name, p.Color);
                if (p.pointing) {
                    s.pointer = s.pointerPlaced ? Vector3.Lerp(s.pointer, p.pointer, k) : p.pointer;
                    s.pointerPlaced = true;
                    if (Overlay.ToScreen(s.pointer, out var dot)) {
                        Overlay.Disc(dot, 6f, p.Color);
                        Overlay.Ring(dot, 9f, Color.white, 1.5f);
                        Overlay.Text(dot + new Vector2(14f, -14f), p.name, p.Color);
                    }
                }
                else s.pointerPlaced = false;
            }
            foreach (var seat in new List<int>(shown.Keys)) {
                if (seen.Contains(seat)) continue;
                if (shown[seat].body != null) Destroy(shown[seat].body);
                shown.Remove(seat);
            }
        }

        // A little camera: a body, a lens toward where it looks (+z), all in the person's color, with no colliders.
        private GameObject MakeCamera(Color color) {
            if (material == null) {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");   // (lit: it reads as a little 3D camera)
                material = new Material(shader);
            }
            var root = new GameObject("Peer Camera");
            var body = Piece(root.transform, PrimitiveType.Cube, new Vector3(0f, 0f, -0.35f), new Vector3(1.1f, 0.8f, 1.1f), color);
            Piece(root.transform, PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.4f), new Vector3(0.6f, 0.25f, 0.6f), color * 0.75f, Quaternion.Euler(90f, 0f, 0f));
            Piece(root.transform, PrimitiveType.Cube, new Vector3(0f, 0.55f, -0.35f), new Vector3(0.5f, 0.3f, 0.6f), color * 0.85f);
            return root;
        }

        private GameObject Piece(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Color color, Quaternion? turn = null) {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            if (turn != null) go.transform.localRotation = turn.Value;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 1f));
            block.SetColor("_Color", new Color(color.r, color.g, color.b, 1f));
            renderer.SetPropertyBlock(block);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        private void OnDestroy() {
            foreach (var s in shown.Values) if (s.body != null) Destroy(s.body);
            if (material != null) Destroy(material);
        }
    }
}
