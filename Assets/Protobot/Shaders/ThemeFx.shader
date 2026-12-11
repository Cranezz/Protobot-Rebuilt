// V2 (build 177): the animated backgrounds of themes from cases (V2 Interface/ThemeFx): drawn on a UI Image (canvas)
// behind the home menu, the Multiplayer screen, the Play page and dialogs, and as a glowing edge under the top bar.
// _Mode: 0 aurora, 1 synthwave grid, 2 stars, 3 embers, 4 circuit, 5 waves, 6 prism (rainbow sheen); build 182: 7 code
// rain, 8 city lights (bokeh), 9 snow, 10 plasma.
// _ColorA/_ColorB/_ColorC are the theme's glow colors; _Aspect = width / height of the rect (so shapes stay round).
Shader "Protobot/ThemeFx"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _ColorA ("Color A", Color) = (0.2, 1, 0.6, 1)
        _ColorB ("Color B", Color) = (0.5, 0.3, 1, 1)
        _ColorC ("Color C", Color) = (0.1, 0.6, 1, 1)
        _Mode ("Mode", Float) = 0
        _Vignette ("Vignette (build 182: only near the edges, this far in)", Float) = 0
        _Strength ("Strength", Range(0, 2)) = 1
        _Speed ("Speed", Float) = 1
        _Aspect ("Aspect", Float) = 1.777

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
            struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 world : TEXCOORD1; };

            sampler2D _MainTex;
            fixed4 _Color, _ColorA, _ColorB, _ColorC;
            float _Mode, _Strength, _Speed, _Aspect, _Vignette;
            float4 _ClipRect;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.world = v.vertex;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            float hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), u.x), lerp(hash(i + float2(0, 1)), hash(i + float2(1, 1)), u.x), u.y);
            }
            float fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 4; k++) { v += a * noise(p); p *= 2.03; a *= 0.5; }
                return v;
            }
            float3 hue(float h)
            {
                h = frac(h) * 6.0;
                return saturate(float3(abs(h - 3.0) - 1.0, 2.0 - abs(h - 2.0), 2.0 - abs(h - 4.0)));
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 uv = i.uv;
                float2 p = float2(uv.x * _Aspect, uv.y);
                float3 col = 0;
                float a = 0;
                int mode = (int)round(_Mode);

                if (mode == 0) {
                    // aurora: soft curtains drifting sideways, strongest in the upper half
                    float n = fbm(float2(p.x * 1.4 + t * 0.05, t * 0.03));
                    float band = exp(-pow((uv.y - 0.62 - (n - 0.5) * 0.5) * 4.0, 2.0));
                    float rays = 0.55 + 0.45 * fbm(float2(p.x * 7.0 + t * 0.2, uv.y * 0.6));
                    float m = fbm(float2(p.x * 0.8 - t * 0.04, 3.1));
                    col = lerp(lerp(_ColorA.rgb, _ColorB.rgb, m), _ColorC.rgb, smoothstep(0.4, 1.0, uv.y));
                    a = band * rays * 0.85;
                    float n2 = fbm(float2(p.x * 1.1 - t * 0.04, 7.0 + t * 0.02));
                    float band2 = exp(-pow((uv.y - 0.38 - (n2 - 0.5) * 0.4) * 5.0, 2.0)) * 0.5;
                    col = lerp(col, _ColorB.rgb, band2 / max(a + band2, 0.001));
                    a = max(a, band2);
                }
                else if (mode == 1) {
                    // synthwave: a glowing horizon, a striped sun and a grid rushing toward you below it
                    float horizon = 0.42;
                    float glow = exp(-abs(uv.y - horizon) * 9.0);
                    col = _ColorB.rgb * glow;
                    a = glow * 0.8;
                    float2 sp = float2((uv.x - 0.5) * _Aspect, uv.y - horizon - 0.17);
                    float sun = smoothstep(0.205, 0.195, length(sp));
                    float stripes = step(0.5, frac((uv.y - horizon) * 26.0 - t * 0.3)) + step(0.3, uv.y - horizon);
                    sun *= saturate(stripes) * step(horizon, uv.y);
                    col = lerp(col, lerp(_ColorA.rgb, _ColorC.rgb, saturate((uv.y - horizon) * 4.0)), sun);
                    a = max(a, sun * 0.9);
                    if (uv.y < horizon) {
                        float d = (horizon - uv.y);
                        float z = 0.18 / max(d, 0.002);
                        float gx = (uv.x - 0.5) * z * 2.2;
                        float gz = z + t * 0.8;
                        float lx = abs(frac(gx) - 0.5) / fwidth(gx);
                        float lz = abs(frac(gz) - 0.5) / fwidth(gz);
                        float gridLine = 1.0 - saturate(min(lx, lz) * 0.6);
                        float fade = saturate(d * 4.0) * (1.0 - saturate(z * 0.02));
                        col = lerp(col, _ColorA.rgb, gridLine * fade);
                        a = max(a, gridLine * fade * 0.9);
                    }
                }
                else if (mode == 2) {
                    // stars: a slow nebula and twinkling points
                    float neb = fbm(p * 2.2 + float2(t * 0.02, -t * 0.015));
                    float neb2 = fbm(p * 3.7 - float2(t * 0.01, 0));
                    col = lerp(_ColorA.rgb, _ColorB.rgb, neb2);
                    a = smoothstep(0.45, 0.85, neb) * 0.55;
                    float2 cell = floor(p * 46.0);
                    float2 f = frac(p * 46.0) - 0.5;
                    float h = hash(cell);
                    if (h > 0.86) {
                        float2 off = float2(hash(cell + 3.1), hash(cell + 7.7)) - 0.5;
                        float d = length(f - off * 0.6);
                        float tw = 0.55 + 0.45 * sin(t * (1.0 + h * 3.0) + h * 40.0);
                        float s = smoothstep(0.12, 0.0, d) * tw;
                        col = lerp(col, lerp(_ColorC.rgb, float3(1, 1, 1), 0.6), s);
                        a = max(a, s);
                    }
                }
                else if (mode == 3) {
                    // embers: sparks rising from the bottom, swaying, fading as they climb
                    float glow = exp(-uv.y * 3.5) * 0.55;
                    col = lerp(_ColorB.rgb, _ColorA.rgb, glow);
                    a = glow;
                    for (int k = 0; k < 3; k++) {
                        float scale = 18.0 + k * 9.0;
                        float2 q = float2(p.x * scale, uv.y * scale * 0.5 - t * (0.9 + k * 0.4));
                        float2 cell = floor(q);
                        float h = hash(cell + k * 13.0);
                        if (h > 0.8) {
                            float2 f = frac(q) - 0.5;
                            f.x += sin(t * 2.0 + h * 30.0) * 0.25;
                            float d = length(f * float2(1.0, 0.6));
                            float s = smoothstep(0.16, 0.0, d) * (1.0 - uv.y) * (0.6 + 0.4 * sin(t * 6.0 + h * 50.0));
                            col = lerp(col, lerp(_ColorA.rgb, _ColorC.rgb, h), s);
                            a = max(a, s);
                        }
                    }
                }
                else if (mode == 4) {
                    // circuit: traces on a grid with pulses running along them
                    float2 q = p * 16.0;
                    float2 cell = floor(q);
                    float2 f = frac(q);
                    float h = hash(cell);
                    float lineH = smoothstep(0.06, 0.0, abs(f.y - 0.5)) * step(0.55, h);
                    float lineV = smoothstep(0.06, 0.0, abs(f.x - 0.5)) * step(h, 0.3);
                    float pad = smoothstep(0.16, 0.1, length(f - 0.5)) * step(0.93, hash(cell + 1.7));
                    float trace = max(max(lineH, lineV), pad);
                    float pulse = frac((cell.x + cell.y * 0.37) * 0.11 - t * 0.35 + h);
                    pulse = smoothstep(0.85, 1.0, pulse);
                    col = lerp(_ColorA.rgb * 0.6, _ColorC.rgb, pulse);
                    a = trace * (0.28 + pulse * 0.72);
                    float vignette = smoothstep(1.3, 0.2, length(uv - 0.5) * 1.6);
                    a *= vignette;
                }
                else if (mode == 5) {
                    // waves: soft bands of color rolling across
                    float w1 = sin(p.x * 3.0 + t * 0.5 + sin(uv.y * 4.0 + t * 0.3)) * 0.5 + 0.5;
                    float w2 = sin(p.x * 2.1 - t * 0.35 + uv.y * 5.0) * 0.5 + 0.5;
                    col = lerp(lerp(_ColorA.rgb, _ColorB.rgb, w1), _ColorC.rgb, w2 * 0.5);
                    a = (0.25 + 0.35 * w1 * w2) * smoothstep(0.0, 0.6, 1.0 - abs(uv.y - 0.5) * 1.6);
                }
                else if (mode == 7) {
                    // build 182, code rain: columns of glyph-like blocks falling, each column at its own speed
                    float cols = 70.0;
                    float cx = floor(p.x * cols);
                    float hc = hash(float2(cx, 1.3));
                    float speed = 0.25 + hc * 0.5;
                    float y = uv.y + t * speed + hc * 10.0;
                    float rows = 40.0;
                    float cy = floor(y * rows);
                    float head = frac(y * 0.35 + hc);
                    float trail = pow(saturate(head), 5.0);
                    float2 f = frac(float2(p.x * cols, y * rows));
                    float glyph = step(0.35, hash(float2(cx, cy + floor(t * 6.0 * hc + hc * 9.0)))) * step(0.12, f.x) * step(f.x, 0.88) * step(0.1, f.y) * step(f.y, 0.9);
                    float lit = glyph * trail * step(0.3, hc);
                    col = lerp(_ColorB.rgb, _ColorA.rgb, trail);
                    col = lerp(col, _ColorC.rgb, step(0.97, head));
                    a = lit * 0.85;
                }
                else if (mode == 8) {
                    // build 182, city lights: soft out-of-focus circles drifting upward
                    col = 0;
                    a = 0;
                    for (int k = 0; k < 3; k++) {
                        float scale = 5.0 + k * 3.0;
                        float2 q = float2(p.x * scale + k * 3.7, uv.y * scale - t * (0.06 + k * 0.03));
                        float2 cell = floor(q);
                        float h = hash(cell + k * 21.0);
                        float2 off = float2(hash(cell + 4.1), hash(cell + 8.3)) - 0.5;
                        float d = length(frac(q) - 0.5 - off * 0.5);
                        float r = 0.18 + h * 0.2;
                        float disc = smoothstep(r, r - 0.06, d) * step(0.45, h) * (0.55 + 0.45 * sin(t * (0.5 + h) + h * 30.0));
                        float3 c = h < 0.65 ? _ColorA.rgb : h < 0.85 ? _ColorB.rgb : _ColorC.rgb;
                        col = lerp(col, c, disc);
                        a = max(a, disc * (0.5 - k * 0.1));
                    }
                }
                else if (mode == 9) {
                    // build 182, snow: flakes of three sizes falling and swaying, a cold glow along the bottom
                    float floorGlow = exp(-uv.y * 5.0) * 0.35;
                    col = _ColorB.rgb;
                    a = floorGlow;
                    for (int k = 0; k < 3; k++) {
                        float scale = 14.0 + k * 10.0;
                        float2 q = float2(p.x * scale + sin(t * 0.4 + uv.y * 3.0 + k) * 0.6, uv.y * scale + t * (1.2 - k * 0.3));
                        float2 cell = floor(q);
                        float h = hash(cell + k * 17.0);
                        if (h > 0.7) {
                            float2 off = float2(hash(cell + 2.3), hash(cell + 6.1)) - 0.5;
                            float d = length(frac(q) - 0.5 - off * 0.6);
                            float s = smoothstep(0.14 - k * 0.03, 0.0, d);
                            col = lerp(col, lerp(_ColorA.rgb, _ColorC.rgb, h), s);
                            a = max(a, s * (0.95 - k * 0.2));
                        }
                    }
                }
                else if (mode == 10) {
                    // build 182, plasma: slow swirling bands of the three colors
                    float v = sin(p.x * 3.0 + t * 0.6) + sin((uv.y * 4.0 + t * 0.4)) + sin((p.x + uv.y) * 3.5 + t * 0.5)
                              + sin(length(p - float2(_Aspect * 0.5, 0.5)) * 6.0 - t * 0.8);
                    float w = v * 0.25 + 0.5;
                    col = lerp(lerp(_ColorA.rgb, _ColorB.rgb, smoothstep(0.0, 0.6, w)), _ColorC.rgb, smoothstep(0.6, 1.0, w));
                    a = 0.32 + 0.3 * pow(abs(sin(v * 1.6)), 3.0);
                }
                else {
                    // prism: a rainbow sheen sweeping diagonally
                    float d = (p.x + uv.y * 0.6) * 0.35 - t * 0.08;
                    col = hue(d);
                    float sweep = pow(0.5 + 0.5 * sin((p.x - uv.y) * 3.0 - t * 0.9), 6.0);
                    a = 0.3 + 0.45 * sweep;
                    col = lerp(col, float3(1, 1, 1), sweep * 0.25);
                }

                if (_Vignette > 0.0) {   // build 182: the build view's frame: only along the screen's edges
                    float2 e = min(uv, 1.0 - uv) * float2(_Aspect, 1.0);
                    a *= smoothstep(_Vignette, 0.0, min(e.x, e.y));
                }
                fixed4 o = fixed4(col, saturate(a * _Strength)) * i.color;
                #ifdef UNITY_UI_CLIP_RECT
                o.a *= UnityGet2DClipping(i.world.xy, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
