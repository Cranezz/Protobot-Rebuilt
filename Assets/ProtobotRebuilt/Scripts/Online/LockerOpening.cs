using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Protobot.Interface;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Protobot.Online {
    // V2 (build 146): opening a case, full screen over the Multiplayer screen. The server has already rolled the item
    // (Cosmetics.Open): the crate drops in, shakes harder and harder while light leaks out of it, bursts (flash, shock
    // ring, sparks, the lid flying off), then a strip of items spins past a marker and slows onto the item; it lands with
    // its rarity's color (rays, a ring; confetti from Epic up, a shake and a jackpot from Legendary up), and the item is
    // shown big with Wear it / Open another / Done. A click or Space skips ahead (to the landing, then to the end).
    public partial class OnlineScreen {
        private bool revealing;

        private class Spark {
            public RectTransform rect;
            public Graphic graphic;
            public Vector2 velocity;
            public float age, life, drag, gravity, spin;
            public Color color;
        }

        private static readonly Color TrackerOrange = new(1f, 0.6f, 0.15f);   // V2 (build 182): stat trackers' color

        private IEnumerator Reveal(Cosmetics.Case box, Cosmetics.Opened result) {
            revealing = true;
            var item = result.item;
            var rc = Cosmetics.RarityColor(item.rarity);
            var art = box.art;
            var (_, bodyTexture, lidTexture) = CaseArt.Crate(box);

            var root = Ui.Rect("Case Opening", transform).Fill();
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = 75;
            root.gameObject.AddComponent<GraphicRaycaster>();
            var backdrop = Ui.Image(root, "Backdrop", new Color(0.01f, 0.01f, 0.03f, 0f), 0f, true);
            backdrop.rectTransform.Fill();
            var stage = Ui.Rect("Stage", root).Fill();
            var sparks = new List<Spark>();
            var rng = new System.Random();
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            RawImage Raw(RectTransform parent, string name, Texture texture, Vector2 size, Color color) {
                var r = Ui.Rect(name, parent);
                r.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);
                var image = r.gameObject.AddComponent<RawImage>();
                image.texture = texture;
                image.color = color;
                image.raycastTarget = false;
                return image;
            }
            void Burst(Vector2 at, int count, float speedMin, float speedMax, Color[] colors, float size, float life, float gravity, bool confetti = false) {
                for (var i = 0; i < count; i++) {
                    var angle = R(0f, Mathf.PI * 2f);
                    var speed = R(speedMin, speedMax);
                    Graphic g;
                    var s = Ui.Rect(confetti ? "Confetti" : "Spark", stage);
                    var sz = confetti ? new Vector2(R(8f, 14f), R(14f, 24f)) : Vector2.one * R(size * 0.6f, size * 1.4f);
                    s.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), at, sz);
                    if (confetti) g = s.gameObject.AddComponent<Image>();
                    else { var raw = s.gameObject.AddComponent<RawImage>(); raw.texture = CaseFx.Spark; g = raw; }
                    var c = colors[rng.Next(colors.Length)];
                    g.color = c;
                    g.raycastTarget = false;
                    sparks.Add(new Spark { rect = s, graphic = g, velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed + (confetti ? Vector2.up * 500f : Vector2.zero),
                                           life = R(life * 0.6f, life * 1.3f), drag = confetti ? 1.4f : 2.2f, gravity = gravity, spin = confetti ? R(-600f, 600f) : 0f, color = c });
                }
            }
            float Step() {
                var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                for (var i = sparks.Count - 1; i >= 0; i--) {
                    var s = sparks[i];
                    s.age += dt;
                    if (s.age >= s.life || s.rect == null) {
                        if (s.rect != null) Destroy(s.rect.gameObject);
                        sparks.RemoveAt(i);
                        continue;
                    }
                    s.velocity *= Mathf.Exp(-s.drag * dt);
                    s.velocity.y -= s.gravity * dt;
                    s.rect.anchoredPosition += s.velocity * dt;
                    if (s.spin != 0f) s.rect.localRotation = Quaternion.Euler(0f, 0f, s.rect.localEulerAngles.z + s.spin * dt);
                    var k = 1f - s.age / s.life;
                    s.graphic.color = new Color(s.color.r, s.color.g, s.color.b, s.color.a * Mathf.Clamp01(k * 2f));
                }
                return dt;
            }
            bool Pressed() => (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                              || (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame));
            float EaseOutBack(float x) { const float c1 = 1.70158f, c3 = c1 + 1f; return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f); }

            var rays = Raw(stage, "Rays", CaseFx.Rays, new Vector2(1500f, 1500f), new Color(art.r, art.g, art.b, 0f));
            var glow = Raw(stage, "Glow", CaseFx.Glow, new Vector2(800f, 800f), new Color(1f, 1f, 1f, 0f));
            var bodyImage = Raw(stage, "Body", bodyTexture, new Vector2(560f, 560f), Color.white);
            var lidImage = Raw(stage, "Lid", lidTexture, new Vector2(560f, 560f), Color.white);
            var ring = Raw(stage, "Ring", CaseFx.Ring, new Vector2(200f, 200f), new Color(1f, 1f, 1f, 0f));
            var title = Ui.Text(stage, "Case name", box.name.ToUpperInvariant(), 44f, new Color(1f, 1f, 1f, 0f), Theme.Bold, TextAlignmentOptions.Center);
            title.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(900f, 60f));
            title.characterSpacing = 12f;
            var flash = Ui.Image(root, "Flash", new Color(1f, 1f, 1f, 0f));
            flash.rectTransform.Fill();
            var hint = Ui.Text(root, "Hint", "Click to skip", 18f, new Color(1f, 1f, 1f, 0.35f), null, TextAlignmentOptions.Center);
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(400f, 30f));
            var skip = false;
            var raysTurn = 0f;
            var crate = result.items != null && result.items.Count > 1;   // build 148: a crate's items come out as cards
            var skin = Cosmetics.IsSkin(item);

            try {
                // 1. The crate drops in.
                Audio.Sounds.Play(Audio.Sounds.Pickup, 0.4f);
                for (var t = 0f; t < 0.6f; t += Step()) {
                    var k = Mathf.Clamp01(t / 0.6f);
                    var y = Mathf.Lerp(900f, 0f, EaseOutBack(k));
                    bodyImage.rectTransform.anchoredPosition = lidImage.rectTransform.anchoredPosition = new Vector2(0f, y);
                    backdrop.color = new Color(0.01f, 0.01f, 0.03f, 0.96f * k);
                    title.color = new Color(1f, 1f, 1f, k);
                    rays.color = new Color(art.r, art.g, art.b, 0.18f * k);
                    if (Pressed()) skip = true;
                    yield return null;
                }
                bodyImage.rectTransform.anchoredPosition = lidImage.rectTransform.anchoredPosition = Vector2.zero;
                Audio.Sounds.Play(Audio.Sounds.MetalHit, 0.5f);
                Burst(new Vector2(0f, -230f), 18, 150f, 420f, new[] { new Color(1f, 1f, 1f, 0.5f), new Color(art.r, art.g, art.b, 0.6f) }, 18f, 0.7f, -200f);

                // 2. It shakes harder and harder, light leaking out round the lid.
                if (!skip) Audio.Sounds.Play(Audio.Sounds.CaseCharge, 0.6f);
                var nextLeak = 0f;
                for (var t = 0f; t < 1.7f && !skip; t += Step()) {
                    var k = t / 1.7f;
                    var shake = 1.5f + 16f * k * k;
                    var offset = new Vector2(R(-shake, shake), R(-shake, shake) * 0.6f);
                    var turn = Mathf.Sin(t * 55f) * 5f * k * k;
                    bodyImage.rectTransform.anchoredPosition = offset;
                    bodyImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn);
                    lidImage.rectTransform.anchoredPosition = offset + new Vector2(0f, Mathf.Abs(Mathf.Sin(t * 37f)) * 10f * k * k);
                    lidImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turn * 1.3f);
                    var scale = 1f + 0.07f * k;
                    bodyImage.rectTransform.localScale = lidImage.rectTransform.localScale = Vector3.one * scale;
                    glow.color = new Color(1f, 1f, 1f, 0.1f + 0.7f * k * k);
                    glow.rectTransform.sizeDelta = Vector2.one * (600f + 500f * k);
                    raysTurn += (10f + 120f * k) * Time.unscaledDeltaTime;
                    rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                    rays.color = new Color(art.r, art.g, art.b, 0.18f + 0.4f * k);
                    if (t >= nextLeak) {
                        nextLeak = t + Mathf.Lerp(0.2f, 0.04f, k);
                        Burst(new Vector2(R(-220f, 220f), 110f + R(-10f, 10f)), 2, 200f, 500f + 600f * k, new[] { Color.white, art }, 16f, 0.5f, 300f);
                    }
                    if (Pressed()) skip = true;
                    yield return null;
                }

                // 3. It bursts: a white flash, a shock ring, sparks, the lid flies off and the crate falls away.
                Audio.Sounds.Play(Audio.Sounds.CaseBurst, 0.75f);
                Burst(new Vector2(0f, 60f), 90, 500f, 1700f, new[] { Color.white, art, new Color(1f, 0.85f, 0.4f) }, 22f, 1.1f, 500f);
                var lidVelocity = new Vector2(R(-350f, 350f), 1700f);
                var lidSpin = R(-500f, 500f);
                var strip = (RectTransform)null;
                var window = (RectTransform)null;
                var windowGroup = (CanvasGroup)null;
                const float tile = 190f, gap = 14f;
                const int count = 50, target = 44;
                var tiles = new List<RectTransform>();
                for (var t = 0f; t < 0.7f; t += Step()) {
                    var k = t / 0.7f;
                    flash.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - k * 1.6f));
                    ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(200f, 2200f, 1f - Mathf.Pow(1f - k, 3f));
                    ring.color = new Color(1f, 1f, 1f, 1f - k);
                    lidVelocity.y -= 3200f * Time.unscaledDeltaTime;
                    lidImage.rectTransform.anchoredPosition += lidVelocity * Time.unscaledDeltaTime;
                    lidImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, lidImage.rectTransform.localEulerAngles.z + lidSpin * Time.unscaledDeltaTime);
                    lidImage.color = new Color(1f, 1f, 1f, 1f - k);
                    bodyImage.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.07f, 0.55f, k);
                    bodyImage.color = new Color(1f, 1f, 1f, 1f - k * 1.4f);
                    glow.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.8f, 0.15f, k));
                    rays.color = new Color(art.r, art.g, art.b, Mathf.Lerp(0.58f, 0.12f, k));
                    title.color = new Color(1f, 1f, 1f, 1f - k);
                    if (!crate && window == null && t > 0.2f) {
                        // 4. The strip of items (made now, spinning in below).
                        window = Ui.Image(stage, "Window", new Color(0.02f, 0.03f, 0.06f, 0.92f), 16f).rectTransform;
                        window.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1560f, 280f));
                        window.gameObject.AddComponent<RectMask2D>();
                        windowGroup = window.gameObject.AddComponent<CanvasGroup>();
                        strip = Ui.Rect("Strip", window);
                        strip.anchorMin = strip.anchorMax = new Vector2(0f, 0.5f);
                        strip.pivot = new Vector2(0f, 0.5f);
                        var pool = Cosmetics.In(box).ToList();
                        for (var i = 0; i < count; i++) {
                            ItemTile(strip, i == target ? item : CaseArt.Pick(box, pool, rng), tile, false, null);
                            var last = (RectTransform)strip.GetChild(strip.childCount - 1);
                            last.gameObject.AddComponent<CanvasGroup>();
                            tiles.Add(last);
                        }
                        strip.sizeDelta = new Vector2(count * (tile + gap), tile + 20f);
                        var row = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
                        row.spacing = gap;
                        row.childControlWidth = row.childControlHeight = true;
                        row.childForceExpandWidth = row.childForceExpandHeight = false;
                        row.childAlignment = TextAnchor.MiddleLeft;
                        foreach (var side in new[] { 0f, 1f }) {
                            var fade = Raw(window, side == 0f ? "Fade left" : "Fade right", CaseFx.Fade, new Vector2(260f, 280f), new Color(0.02f, 0.03f, 0.06f, 1f));
                            fade.rectTransform.anchorMin = fade.rectTransform.anchorMax = new Vector2(side, 0.5f);
                            fade.rectTransform.pivot = new Vector2(side, 0.5f);
                            fade.rectTransform.anchoredPosition = Vector2.zero;
                            if (side == 1f) fade.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                        }
                        var markerGlow = Raw(window, "Marker glow", CaseFx.Glow, new Vector2(120f, 320f), new Color(1f, 0.85f, 0.4f, 0.5f));
                        var marker = Ui.Image(window, "Marker", new Color(1f, 0.88f, 0.45f), 2f);
                        marker.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 280f));
                        markerGlow.transform.SetAsLastSibling();
                        marker.transform.SetAsLastSibling();
                        windowGroup.alpha = 0f;
                    }
                    if (windowGroup != null) {
                        windowGroup.alpha = Mathf.Clamp01((t - 0.2f) / 0.4f);
                        window.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, windowGroup.alpha);
                    }
                    yield return null;
                }
                Destroy(bodyImage.gameObject);
                Destroy(lidImage.gameObject);
                flash.color = new Color(1f, 1f, 1f, 0f);
                if (windowGroup != null) {
                    windowGroup.alpha = 1f;
                    window.localScale = Vector3.one;
                }
                yield return null;
                if (crate) {
                    // 4b. A crate deals its items out face down, then turns them over one by one, the best last.
                    // the same skin rolled twice is one card with both counts
                    var got = result.items.GroupBy(g => g.item.id)
                                          .Select(same => Cosmetics.IsSkin(same.First().item)
                                              ? new Cosmetics.Opened { item = same.First().item, count = same.Sum(g => g.count), duplicate = same.First().duplicate }
                                              : same.First())
                                          .Concat(result.items.Where(g => !Cosmetics.IsSkin(g.item)).GroupBy(g => g.item.id).SelectMany(same => same.Skip(1)))
                                          .OrderBy(g => g.item.rarity).ToList();
                    backdrop.color = new Color(0.01f, 0.01f, 0.03f, 0.985f);
                    var n = got.Count;
                    var perRow = n <= 4 ? n : (n + 1) / 2;
                    var rowsOf = Mathf.CeilToInt(n / (float)perRow);
                    const float cw = 236f, ch = 300f, cg = 28f;
                    var holders = new List<RectTransform>();
                    var backs = new List<GameObject>();
                    var fronts = new List<GameObject>();
                    var slots = new List<Vector2>();
                    title.text = box.name.ToUpperInvariant() + "  ·  " + result.items.Count + " ITEMS";
                    title.rectTransform.anchoredPosition = new Vector2(0f, rowsOf > 1 ? 450f : 300f);
                    for (var i = 0; i < n; i++) {
                        var row = i / perRow;
                        var col = i % perRow;
                        var inRow = Mathf.Min(perRow, n - row * perRow);
                        slots.Add(new Vector2((col - (inRow - 1) / 2f) * (cw + cg), 40f + ((rowsOf - 1) / 2f - row) * (ch + cg)));
                        var holder = Ui.Rect("Card " + i, stage);
                        holder.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(cw, ch));
                        holder.localScale = Vector3.zero;
                        var back = Ui.Image(holder, "Back", new Color(art.r * 0.55f, art.g * 0.55f, art.b * 0.55f, 1f), 18f);
                        back.rectTransform.Fill();
                        var backEdge = back.gameObject.AddComponent<Outline>();
                        backEdge.effectColor = new Color(art.r, art.g, art.b, 0.9f);
                        backEdge.effectDistance = new Vector2(3f, -3f);
                        var stripe = Ui.Image(back.rectTransform, "Stripe", new Color(1f, 1f, 1f, 0.12f), 0f);
                        stripe.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cw, 70f));
                        Ui.Text(back.rectTransform, "Mark", "?", 110f, new Color(1f, 1f, 1f, 0.85f), Theme.Bold, TextAlignmentOptions.Center).rectTransform.Fill();
                        var front = Ui.Rect("Front", holder).Fill();
                        Ui.Column(front, 6f, new RectOffset(0, 0, 0, 0)).childAlignment = TextAnchor.MiddleCenter;
                        var g = got[i];
                        ItemTile(front, g.item, 214f, true, null);
                        var line = g.tracker != null ? "STAT TRACKER · " + Cosmetics.StatName(g.tracker.stat)   // V2 (build 182)
                                 : Cosmetics.IsSkin(g.item) ? "+" + g.count + (g.count == 1 ? " skin" : " skins")
                                 : g.duplicate ? "+" + g.refund + " Gears back" : "NEW!";
                        var tag = Ui.Text(front, "Got", line, 20f, g.tracker != null ? TrackerOrange : g.duplicate && !Cosmetics.IsSkin(g.item) ? new Color(1f, 0.82f, 0.35f) : Color.white, Theme.Bold, TextAlignmentOptions.Center).Fit(0.6f);
                        tag.Size(-1, 28f);
                        front.gameObject.SetActive(false);
                        holders.Add(holder);
                        backs.Add(back.gameObject);
                        fronts.Add(front.gameObject);
                    }
                    // dealt out
                    title.color = new Color(1f, 1f, 1f, 0f);
                    for (var t = 0f; t < 0.4f + 0.08f * n; t += Step()) {
                        for (var i = 0; i < n; i++) {
                            var k = Mathf.Clamp01((t - 0.08f * i) / 0.4f);
                            holders[i].anchoredPosition = Vector2.Lerp(new Vector2(0f, 40f), slots[i], 1f - Mathf.Pow(1f - k, 3f));
                            holders[i].localScale = Vector3.one * EaseOutBack(k);
                            holders[i].localRotation = Quaternion.Euler(0f, 0f, (1f - k) * (i % 2 == 0 ? 25f : -25f));
                        }
                        title.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.4f));
                        raysTurn += 15f * Time.unscaledDeltaTime;
                        rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                        yield return null;
                    }
                    for (var i = 0; i < n; i++) { holders[i].anchoredPosition = slots[i]; holders[i].localScale = Vector3.one; holders[i].localRotation = Quaternion.identity; }
                    hint.text = "Click to turn the next one over";
                    // turned over one by one
                    for (var i = 0; i < n; i++) {
                        var g = got[i];
                        var gc = Cosmetics.RarityColor(g.item.rarity);
                        var isBig = g.item.rarity >= Cosmetics.Rarity.Legendary;
                        var isFancy = g.item.rarity >= Cosmetics.Rarity.Epic;
                        var last = i == n - 1;
                        // the card about to turn wobbles; the last one longer, glowing in its rarity's color
                        var wait = last ? 1.1f : 0.45f;
                        for (var t = 0f; t < wait; t += Step()) {
                            var k = t / wait;
                            holders[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * (last ? 6f : 3f) * k);
                            holders[i].localScale = Vector3.one * (1f + 0.06f * k);
                            if (last) glow.color = new Color(gc.r, gc.g, gc.b, 0.5f * k);
                            raysTurn += 15f * Time.unscaledDeltaTime;
                            rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                            if (t > 0.1f && Pressed()) break;
                            yield return null;
                        }
                        holders[i].localRotation = Quaternion.identity;
                        Audio.Sounds.Play(Audio.Sounds.Clack, 0.4f);
                        for (var t = 0f; t < 0.24f; t += Step()) {
                            var k = t / 0.24f;
                            var sx = k < 0.5f ? 1f - k * 2f : (k - 0.5f) * 2f;
                            if (k >= 0.5f && backs[i].activeSelf) { backs[i].SetActive(false); fronts[i].SetActive(true); }
                            holders[i].localScale = new Vector3(Mathf.Max(0.02f, sx) * 1.06f, 1.06f, 1f);
                            yield return null;
                        }
                        backs[i].SetActive(false);
                        fronts[i].SetActive(true);
                        Audio.Sounds.Play(isBig ? Audio.Sounds.CaseJackpot : isFancy ? Audio.Sounds.Fanfare : Audio.Sounds.Tick, isFancy ? 0.55f : 0.4f);
                        Burst(slots[i], isFancy ? 50 : 18, 300f, isFancy ? 1100f : 650f, new[] { gc, Color.white }, 18f, 0.8f, 300f);
                        if (isBig) Burst(new Vector2(0f, 320f), 140, 200f, 900f, new[] { gc, Color.white, new Color(1f, 0.85f, 0.3f), new Color(0.3f, 0.8f, 1f) }, 12f, 2.6f, 900f, true);
                        for (var t = 0f; t < 0.3f; t += Step()) {
                            var k = t / 0.3f;
                            holders[i].localScale = Vector3.one * (1f + 0.12f * (1f - k) * EaseOutBack(Mathf.Clamp01(k * 3f)));
                            flash.color = new Color(gc.r, gc.g, gc.b, isFancy ? Mathf.Clamp01(0.35f - k) : 0f);
                            stage.anchoredPosition = isBig ? new Vector2(R(-12f, 12f), R(-8f, 8f)) * (1f - k) : Vector2.zero;
                            yield return null;
                        }
                        holders[i].localScale = Vector3.one;
                        stage.anchoredPosition = Vector2.zero;
                        flash.color = new Color(1f, 1f, 1f, 0f);
                    }
                    // what's next
                    hint.text = "";
                    var crateButtons = Ui.Rect("Buttons", stage);
                    crateButtons.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, rowsOf > 1 ? -400f : -230f), new Vector2(800f, 60f));
                    Ui.Row(crateButtons, 14f).childAlignment = TextAnchor.MiddleCenter;
                    var crateDone = false;
                    void CrateClose(bool again) {
                        crateDone = true;
                        Destroy(root.gameObject);
                        revealing = false;
                        if (again) OpenCase(box);
                        else Rebuild();
                    }
                    var crateAgain = Chunky.Make(crateButtons, "Again", "Open another  " + box.price.ToString("N0"), () => CrateClose(true), Chunky.Green, ButtonSize + 2f, 62f);
                    crateAgain.Size(300f, 62f);
                    crateAgain.interactable = Cosmetics.Gears >= box.price;
                    var crateFinish = Chunky.Make(crateButtons, "Done", "Done", () => CrateClose(false), Chunky.Gray, ButtonSize + 2f, 62f);
                    crateFinish.Size(160f, 62f);
                    var buttonsGroup = crateButtons.gameObject.AddComponent<CanvasGroup>();
                    for (var t = 0f; !crateDone; t += Step()) {
                        buttonsGroup.alpha = Mathf.Clamp01(t / 0.3f);
                        for (var i = 0; i < n; i++) holders[i].anchoredPosition = slots[i] + new Vector2(0f, Mathf.Sin(t * 1.8f + i * 0.9f) * 5f);
                        raysTurn += 12f * Time.unscaledDeltaTime;
                        rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                        if (t > 0.4f && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) CrateClose(false);
                        yield return null;
                    }
                    yield break;
                }

                // 5. The spin: fast, then slowing onto the item (a tick for every tile under the marker).
                var width = window.rect.width;
                var end = -(target * (tile + gap) + tile / 2f) + width / 2f + R(-tile * 0.38f, tile * 0.38f);
                var settle = -(target * (tile + gap) + tile / 2f) + width / 2f;
                var start = width * 0.55f;
                const float seconds = 5.5f;
                var lastUnder = -1;
                RectTransform highlighted = null;
                skip = false;
                for (var t = 0f; t < seconds && !skip; t += Step()) {
                    var k = 1f - Mathf.Pow(1f - t / seconds, 4f);
                    var x = Mathf.Lerp(start, end, k);
                    strip.anchoredPosition = new Vector2(x, 0f);
                    var under = Mathf.Clamp(Mathf.FloorToInt((width / 2f - x + gap / 2f) / (tile + gap)), 0, count - 1);
                    if (under != lastUnder) {
                        lastUnder = under;
                        Audio.Sounds.Play(Audio.Sounds.Tick, 0.3f + 0.2f * k);
                        if (highlighted != null) highlighted.localScale = Vector3.one;
                        highlighted = tiles[under];
                        highlighted.localScale = Vector3.one * 1.08f;
                    }
                    raysTurn += 15f * Time.unscaledDeltaTime;
                    rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                    if (Pressed()) skip = true;
                    yield return null;
                }
                if (highlighted != null) highlighted.localScale = Vector3.one;
                // a small settle onto the middle of the tile
                var from = strip.anchoredPosition.x;
                if (skip) from = end;
                for (var t = 0f; t < 0.25f; t += Step()) {
                    strip.anchoredPosition = new Vector2(Mathf.Lerp(from, settle, Mathf.SmoothStep(0f, 1f, t / 0.25f)), 0f);
                    yield return null;
                }
                strip.anchoredPosition = new Vector2(settle, 0f);

                // 6. The landing, in the item's rarity color.
                var big = item.rarity >= Cosmetics.Rarity.Legendary;
                var fancy = item.rarity >= Cosmetics.Rarity.Epic;
                Audio.Sounds.Play(big ? Audio.Sounds.CaseJackpot : Audio.Sounds.Fanfare, fancy ? 0.65f : 0.4f);
                ring.rectTransform.anchoredPosition = new Vector2(0f, 20f);
                var winner = tiles[target];
                Burst(new Vector2(0f, 20f), fancy ? 70 : 30, 400f, fancy ? 1400f : 900f, new[] { rc, Color.white }, 20f, 0.9f, 400f);
                if (fancy) Burst(new Vector2(0f, 300f), big ? 160 : 90, 200f, 900f, new[] { rc, Color.white, new Color(1f, 0.85f, 0.3f), new Color(0.3f, 0.8f, 1f) }, 12f, 2.6f, 900f, true);
                skip = false;
                for (var t = 0f; t < 0.9f && !skip; t += Step()) {
                    var k = t / 0.9f;
                    foreach (var other in tiles) if (other != winner) other.GetComponent<CanvasGroup>().alpha = Mathf.Lerp(1f, 0.12f, Mathf.Clamp01(k * 3f));
                    winner.localScale = Vector3.one * (1f + 0.22f * EaseOutBack(Mathf.Clamp01(k * 2.5f)));
                    flash.color = new Color(rc.r, rc.g, rc.b, Mathf.Clamp01(0.55f - k * 1.5f));
                    ring.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(150f, 1900f, 1f - Mathf.Pow(1f - k, 3f));
                    ring.color = new Color(rc.r, rc.g, rc.b, 1f - k);
                    rays.color = new Color(rc.r, rc.g, rc.b, Mathf.Lerp(0.15f, 0.5f, Mathf.Clamp01(k * 3f)));
                    glow.color = new Color(rc.r, rc.g, rc.b, Mathf.Lerp(0.15f, 0.55f, Mathf.Clamp01(k * 3f)));
                    raysTurn += 40f * Time.unscaledDeltaTime;
                    rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                    stage.anchoredPosition = big && k < 0.5f ? new Vector2(R(-14f, 14f), R(-10f, 10f)) * (1f - k * 2f) : Vector2.zero;
                    if (Pressed()) skip = true;
                    yield return null;
                }
                stage.anchoredPosition = Vector2.zero;
                flash.color = new Color(1f, 1f, 1f, 0f);

                // 7. The item, big, with what to do next.
                for (var t = 0f; t < 0.3f; t += Step()) {
                    windowGroup.alpha = 1f - t / 0.3f;
                    yield return null;
                }
                Destroy(window.gameObject);
                hint.text = "";
                var card = Ui.Rect("Result", stage);
                card.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(1200f, 700f));
                var drawn = DrawnArt(item);   // V2 (build 177)
                var picture = Raw(card, "Picture", drawn ? null : Icon(item), drawn && item.kind != Cosmetics.Kind.Avatar ? new Vector2(460f, 300f) : new Vector2(340f, 340f), drawn ? Color.clear : Color.white);
                picture.rectTransform.anchoredPosition = new Vector2(0f, 110f);
                if (drawn) {
                    var drawnArt = Ui.Rect("Art", picture.rectTransform).Fill();
                    ItemArt(drawnArt, item);
                    if (item.kind != Cosmetics.Kind.Avatar) {
                        var outline = drawnArt.GetChild(0).gameObject.AddComponent<Outline>();
                        outline.effectColor = new Color(rc.r, rc.g, rc.b, 0.9f);
                        outline.effectDistance = new Vector2(3f, -3f);
                    }
                }
                var kind = Ui.Text(card, "Kind", Cosmetics.KindName(item.kind).ToUpperInvariant(), 20f, new Color(1f, 1f, 1f, 0.55f), Theme.Bold, TextAlignmentOptions.Center);
                kind.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), new Vector2(800f, 28f));
                kind.characterSpacing = 8f;
                var rarity = Ui.Text(card, "Rarity", item.rarity.ToString().ToUpperInvariant(), 34f, rc, Theme.Bold, TextAlignmentOptions.Center);
                rarity.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -124f), new Vector2(800f, 44f));
                rarity.characterSpacing = 14f;
                var words = Ui.Text(card, "Words", item.name, 60f, Color.white, Theme.Bold, TextAlignmentOptions.Center);
                words.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(1100f, 72f));
                var detail = Ui.Text(card, "Detail", result.tracker != null ? "Stat tracker: it counts " + Cosmetics.StatName(result.tracker.stat).ToLowerInvariant() + " while it hangs on your robot."
                                                    : skin ? "+" + result.count + " of this skin  ·  you have " + Cosmetics.CountOf(item.id) + " to put on parts"
                                                    : result.duplicate ? "Already in your Locker:  +" + result.refund + " Gears back" : "New! It's in your Locker.",
                    24f, new Color(1f, 1f, 1f, 0.7f), null, TextAlignmentOptions.Center);
                detail.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -232f), new Vector2(900f, 34f));
                RectTransform stamp = null;
                if (result.tracker != null) {   // V2 (build 182): the rarer find: a stat tracker copy
                    var badge = Ui.Image(card, "Tracker", new Color(0.16f, 0.08f, 0.02f, 0.96f), 12f).rectTransform;
                    badge.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-220f, 250f), new Vector2(280f, 76f));
                    var rim = badge.gameObject.AddComponent<Outline>();
                    rim.effectColor = TrackerOrange;
                    rim.effectDistance = new Vector2(3f, -3f);
                    var top = Ui.Text(badge, "Label", "STAT TRACKER", 26f, TrackerOrange, Theme.Bold, TextAlignmentOptions.Center);
                    top.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(270f, 34f));
                    top.characterSpacing = 6f;
                    var what = Ui.Text(badge, "Stat", Cosmetics.StatName(result.tracker.stat), 18f, new Color(1f, 0.85f, 0.65f), Theme.Medium, TextAlignmentOptions.Center).Fit(0.7f);
                    what.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(260f, 26f));
                    badge.localRotation = Quaternion.Euler(0f, 0f, 10f);
                }
                if (!result.duplicate) {
                    stamp = Ui.Image(card, "New", rc, 10f).rectTransform;
                    stamp.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(200f, 250f), new Vector2(150f, 56f));
                    Ui.Text(stamp, "Label", "NEW!", 30f, Color.white, Theme.Bold, TextAlignmentOptions.Center).rectTransform.Fill();
                    stamp.localRotation = Quaternion.Euler(0f, 0f, -14f);
                }
                var buttons = Ui.Rect("Buttons", card);
                buttons.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -310f), new Vector2(800f, 64f));
                Ui.Row(buttons, 14f).childAlignment = TextAnchor.MiddleCenter;
                var finished = false;
                void Close(bool again) {
                    finished = true;
                    Destroy(root.gameObject);
                    revealing = false;
                    if (again) OpenCase(box);
                    else Rebuild();
                }
                if (!result.duplicate && !skin) {
                    var isTheme = item.kind == Cosmetics.Kind.Theme;   // V2 (build 177): a theme is used, not worn
                    var wear = Chunky.Make(buttons, "Wear", isTheme ? "Use it now" : "Wear it", () => {
                        if (isTheme) {
                            var palette = ThemeCatalog.Find(item.id);
                            if (palette != null) Theme.Use(palette);
                        }
                        else if (Cosmetics.Equipped(item.kind)?.id != item.id) Cosmetics.Toggle(item);
                        Close(false);
                    }, Chunky.Blue, ButtonSize + 2f, 62f);
                    wear.Size(210f, 62f);
                }
                var again = Chunky.Make(buttons, "Again", "Open another  " + box.price.ToString("N0"), () => Close(true), Chunky.Green, ButtonSize + 2f, 62f);
                again.Size(300f, 62f);
                again.interactable = Cosmetics.Gears >= box.price;
                var done = Chunky.Make(buttons, "Done", "Done", () => Close(false), Chunky.Gray, ButtonSize + 2f, 62f);
                done.Size(160f, 62f);
                var group = card.gameObject.AddComponent<CanvasGroup>();

                // it pops in; the rarity word lands hard; the NEW stamp slams on; a duplicate's Gears fly to the counter
                var coins = result.duplicate && !skin ? Mathf.Clamp(result.refund / 10, 4, 16) : 0;
                for (var t = 0f; !finished; t += Step()) {
                    group.alpha = Mathf.Clamp01(t / 0.2f);
                    picture.rectTransform.localScale = Vector3.one * (t < 0.5f ? EaseOutBack(Mathf.Clamp01(t / 0.5f)) : 1f + Mathf.Sin(t * 2f) * 0.025f);
                    picture.rectTransform.anchoredPosition = new Vector2(0f, 110f + Mathf.Sin(t * 1.6f) * 6f);
                    var r = Mathf.Clamp01((t - 0.25f) / 0.25f);
                    rarity.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, r * r);
                    rarity.color = new Color(rc.r, rc.g, rc.b, r);
                    if (stamp != null) {
                        var s = Mathf.Clamp01((t - 0.5f) / 0.18f);
                        stamp.localScale = Vector3.one * Mathf.Lerp(2.5f, 1f, s * s);
                        stamp.gameObject.SetActive(t > 0.5f);
                        if (t - Time.unscaledDeltaTime <= 0.68f && t > 0.68f) Audio.Sounds.Play(Audio.Sounds.Clack, 0.5f);
                    }
                    if (coins > 0 && t > 0.6f) {
                        coins--;
                        var coin = Raw(stage, "Coin", CaseFx.Spark, new Vector2(30f, 30f), new Color(1f, 0.8f, 0.3f));
                        coin.rectTransform.anchoredPosition = new Vector2(R(-60f, 60f), -230f);
                        sparks.Add(new Spark { rect = coin.rectTransform, graphic = coin, velocity = new Vector2(R(700f, 1100f), R(900f, 1300f)), life = 0.8f, drag = 0.4f, gravity = 0f,
                                               color = new Color(1f, 0.8f, 0.3f) });
                        Audio.Sounds.Play(Audio.Sounds.Tick, 0.35f);
                    }
                    raysTurn += 12f * Time.unscaledDeltaTime;
                    rays.rectTransform.localRotation = Quaternion.Euler(0f, 0f, raysTurn);
                    if (t > 0.4f && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close(false);
                    yield return null;
                }
            }
            finally {
                revealing = false;
                if (root != null) Destroy(root.gameObject);
            }
        }
    }

    /// <summary>V2 (build 146): procedural textures for the case opening (white: tinted by the image's color).</summary>
    public static class CaseFx {
        private static Texture2D rays, glow, spark, ring, fade;
        public static Texture2D Rays => rays ??= Make(512, (x, y, r, a) => Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 14f), 5f) * Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f) * Mathf.Clamp01(r * 6f));
        public static Texture2D Glow => glow ??= Make(256, (x, y, r, a) => Mathf.Exp(-r * r * 5f) * Mathf.Clamp01(1f - r));
        public static Texture2D Spark => spark ??= Make(64, (x, y, r, a) => Mathf.Exp(-r * r * 9f) * Mathf.Clamp01(1f - r) + Mathf.Clamp01(1f - r * 4f));
        public static Texture2D Ring => ring ??= Make(512, (x, y, r, a) => Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.05f, 2f)) + 0.25f * Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.12f, 2f)));
        private static Texture2D horizontal, vertical, shine;
        public static Texture2D Horizontal => horizontal ??= Make(128, (x, y, r, a) => Mathf.Pow((1f - x) * 0.5f, 1.4f));
        public static Texture2D Vertical => vertical ??= Make(128, (x, y, r, a) => Mathf.Pow((1f + y) * 0.5f, 1.8f));
        public static Texture2D Shine => shine ??= Make(128, (x, y, r, a) => Mathf.Exp(-x * x * 6f) * Mathf.Clamp01(1f - Mathf.Abs(y)));
        public static Texture2D Fade {
            get {
                if (fade != null) return fade;
                fade = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Case fade" };
                for (var i = 0; i < 64; i++) fade.SetPixel(i, 0, new Color(1f, 1f, 1f, Mathf.SmoothStep(1f, 0f, i / 63f)));
                fade.Apply();
                return fade;
            }
        }

        private static Texture2D Make(int size, System.Func<float, float, float, float, float> alpha) {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, name = "Case fx" };
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
                for (var x = 0; x < size; x++) {
                    var u = (x + 0.5f) / size * 2f - 1f;
                    var v = (y + 0.5f) / size * 2f - 1f;
                    var r = Mathf.Sqrt(u * u + v * v);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(u, v, r, Mathf.Atan2(v, u))));
                }
            t.SetPixels(pixels);
            t.Apply(true);
            return t;
        }
    }

    /// <summary>V2 (build 146): the crates' pictures, rendered once each from a small model (a box in the case's color,
    /// dark corner posts and bands, a lid with the case's word on it, a gold gear on the front): the whole crate, and the
    /// body and lid alone framed the same (the other part drawn invisibly) so the opening can throw the lid off.</summary>
    public static class CaseArt {
        private static readonly Dictionary<string, (Texture2D full, Texture2D body, Texture2D lid)> made = new();
        private static Material invisible;

        public static Texture2D Picture(Cosmetics.Case box) => Crate(box).full;

        public static (Texture2D full, Texture2D body, Texture2D lid) Crate(Cosmetics.Case box) {
            if (made.TryGetValue(box.id, out var have) && have.full != null) return have;
            var stage = new GameObject("Crate " + box.id);
            stage.transform.position = new Vector3(0f, -31000f, 0f);
            var bodyParts = new List<Renderer>();
            var lidParts = new List<Renderer>();
            var main = Cosmetics.Lit(box.art * 0.42f, 0.3f, 0.55f);
            var panel = Cosmetics.Lit(box.art * 0.3f, 0.3f, 0.45f);
            var dark = Cosmetics.Lit(new Color(0.07f, 0.075f, 0.09f), 0.3f, 0.5f);
            var gold = Cosmetics.Lit(new Color(0.55f, 0.4f, 0.12f), 0.35f, 0.75f);
            var seam = Cosmetics.Lit(Color.Lerp(box.art, Color.white, 0.2f), 0f, 0.5f, 1.4f);
            Renderer Box(string name, Vector3 centre, Vector3 size, Material material, List<Renderer> into) {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name = name;
                go.transform.SetParent(stage.transform, false);
                go.transform.localPosition = centre;
                go.transform.localScale = size;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = material;
                into.Add(r);
                return r;
            }
            const float w = 6f, h = 3.6f, d = 4.2f;
            Box("Body", new Vector3(0f, h / 2f, 0f), new Vector3(w, h, d), main, bodyParts);
            // sunk panels on the front and sides
            Box("Front panel", new Vector3(0f, h / 2f + 0.1f, -d / 2f - 0.01f), new Vector3(w - 1.4f, h - 1.3f, 0.04f), panel, bodyParts);
            Box("Side panel", new Vector3(w / 2f + 0.01f, h / 2f + 0.1f, 0f), new Vector3(0.04f, h - 1.3f, d - 1.4f), panel, bodyParts);
            Box("Side panel", new Vector3(-w / 2f - 0.01f, h / 2f + 0.1f, 0f), new Vector3(0.04f, h - 1.3f, d - 1.4f), panel, bodyParts);
            foreach (var sx in new[] { -1f, 1f })
                foreach (var sz in new[] { -1f, 1f }) {
                    Box("Post", new Vector3(sx * (w / 2f - 0.2f), h / 2f, sz * (d / 2f - 0.2f)), new Vector3(0.55f, h + 0.02f, 0.55f), dark, bodyParts);
                    Box("Foot", new Vector3(sx * (w / 2f - 0.2f), 0.18f, sz * (d / 2f - 0.2f)), new Vector3(0.7f, 0.36f, 0.7f), gold, bodyParts);
                    Box("Cap", new Vector3(sx * (w / 2f - 0.2f), h + 1.15f, sz * (d / 2f - 0.2f)), new Vector3(0.75f, 0.32f, 0.75f), gold, lidParts);
                }
            Box("Band", new Vector3(0f, 0.42f, 0f), new Vector3(w + 0.04f, 0.42f, d + 0.04f), dark, bodyParts);
            Box("Seam", new Vector3(0f, h - 0.08f, 0f), new Vector3(w + 0.06f, 0.12f, d + 0.06f), seam, bodyParts);
            Box("Lid", new Vector3(0f, h + 0.6f, 0f), new Vector3(w + 0.3f, 1.0f, d + 0.3f), main, lidParts);
            Box("Lid band", new Vector3(0f, h + 0.6f, -(d + 0.3f) / 2f - 0.02f), new Vector3(w - 0.9f, 0.7f, 0.06f), dark, lidParts);
            Box("Lid top", new Vector3(0f, h + 1.14f, 0f), new Vector3(w - 0.4f, 0.08f, d - 0.4f), panel, lidParts);
            Box("Latch", new Vector3(0f, h + 0.02f, -d / 2f - 0.12f), new Vector3(0.7f, 0.55f, 0.18f), gold, bodyParts);
            // the emblem: a dark round plate with the gold gear (the themed cases: their kind's own thing)
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.SetParent(stage.transform, false);
            plate.transform.localPosition = new Vector3(0f, h * 0.45f, -d / 2f - 0.06f);
            plate.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plate.transform.localScale = new Vector3(1.75f, 0.05f, 1.75f);
            var plateRenderer = plate.GetComponent<Renderer>();
            plateRenderer.sharedMaterial = dark;
            bodyParts.Add(plateRenderer);
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(ring.GetComponent<Collider>());
            ring.transform.SetParent(stage.transform, false);
            ring.transform.localPosition = new Vector3(0f, h * 0.45f, -d / 2f - 0.04f);
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.transform.localScale = new Vector3(1.95f, 0.04f, 1.95f);
            var ringRenderer = ring.GetComponent<Renderer>();
            ringRenderer.sharedMaterial = seam;
            bodyParts.Add(ringRenderer);
            var gear = Cosmetics.MakeHat(Cosmetics.Find("hat.gear"));
            gear.transform.SetParent(stage.transform, false);
            gear.transform.localScale = Vector3.one * 0.36f;
            gear.transform.localPosition = new Vector3(0f, h * 0.45f - 2.6f * 0.36f, -d / 2f - 0.2f);
            bodyParts.AddRange(gear.GetComponentsInChildren<Renderer>());
            // the case's word on the lid's front
            var word = new GameObject("Word");
            word.transform.SetParent(stage.transform, false);
            word.transform.localPosition = new Vector3(0f, h + 0.6f, -(d + 0.3f) / 2f - 0.06f);
            var tmp = word.AddComponent<TextMeshPro>();
            tmp.rectTransform.sizeDelta = new Vector2(w - 1.3f, 0.5f);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 0.1f;
            tmp.fontSizeMax = 100f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 10f;
            tmp.text = string.IsNullOrEmpty(box.tier) ? box.name.Replace(" case", "").ToUpperInvariant() : box.tier;
            tmp.color = Color.Lerp(box.art, Color.white, 0.6f);
            tmp.ForceMeshUpdate();
            lidParts.Add(tmp.GetComponent<Renderer>());
            foreach (var t in stage.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Custom.Thumbnails.PictureLayer;

            var view = Quaternion.Euler(18f, -28f, 0f);
            var full = Custom.Thumbnails.RenderView(stage, view, "Crate " + box.id, 512);
            if (invisible == null) {
                invisible = new Material(Shader.Find("Protobot/Glow") ?? Resources.Load<Material>("Cosmetics/Glow").shader) { name = "Invisible" };
                invisible.SetColor("_Color", Color.black);
                invisible.SetFloat("_Intensity", 0f);
            }
            Texture2D Only(List<Renderer> keep, List<Renderer> hide) {
                var saved = hide.Select(r => r.sharedMaterials).ToList();
                foreach (var r in hide) r.sharedMaterials = Enumerable.Repeat(invisible, r.sharedMaterials.Length).ToArray();
                var tex = Custom.Thumbnails.RenderView(stage, view, "Crate part " + box.id, 512);
                for (var i = 0; i < hide.Count; i++) hide[i].sharedMaterials = saved[i];
                return tex;
            }
            var body = Only(bodyParts, lidParts);
            var lid = Only(lidParts, bodyParts);
            Object.DestroyImmediate(stage);
            made[box.id] = (full, body, lid);
            return made[box.id];
        }

        /// <summary>An item for the strip, by the case's odds (for show: the server rolled the real one).</summary>
        public static Cosmetics.Item Pick(Cosmetics.Case box, List<Cosmetics.Item> pool, System.Random rng) {
            var roll = rng.Next(100);
            for (var r = 0; r < 5; r++) {
                if (roll < box.odds[r]) {
                    var of = pool.Where(i => (int)i.rarity == r).ToList();
                    if (of.Count > 0) return of[rng.Next(of.Count)];
                }
                roll -= box.odds[r];
            }
            return pool[rng.Next(pool.Count)];
        }
    }
}
