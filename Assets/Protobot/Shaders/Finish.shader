// V2 (cosmetics, build 146): plastic finishes and name plate backs. Drawn over a part's own mesh (Online/CosmeticRig
// overlays, pulled toward the camera by Offset so it covers the part) or on a plate quad. Patterns are worked out in
// inches from the part's own box (_BoundsMin/_BoundsMax in object space, _Unit = inches per object unit: set per
// renderer), on the plane the face lies most in:
//   0 solid, 1 stripes, 2 fade (A to B along the part), 3 carbon fiber, 4 camo, 5 hex, 6 holographic, 7 galaxy,
//   8 lava (moves), 9 marble, 10 animal stripes; build 166 (the color case's colors and new textures): 11 metal flake,
//   12 pearl / color shift (A face-on, B at a glancing angle), 13 brushed metal, 14 candy, 15 glitter, 16 wood grain,
//   17 diamond plate, 18 two-tone (A then B along the part).
Shader "Protobot/Finish"
{
    Properties
    {
        _ColorA ("Color A", Color) = (1, 1, 1, 1)
        _ColorB ("Color B", Color) = (0, 0, 0, 1)
        _Pattern ("Pattern", Float) = 0
        _Scale ("Pattern size", Float) = 1
        _Shine ("Shine", Range(0, 1)) = 0.3
        _BoundsMin ("Bounds min", Vector) = (-1, -1, -1, 0)
        _BoundsMax ("Bounds max", Vector) = (1, 1, 1, 0)
        _Unit ("Inches per unit", Float) = 1
        _OffsetFactor ("Depth offset factor", Float) = -1
        _OffsetUnits ("Depth offset units", Float) = -2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+20" "RenderType" = "Opaque" }
        Pass
        {
            Name "Finish"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back
            Offset [_OffsetFactor], [_OffsetUnits]   // V2 (build 154): overlays pull forward; name plates (their own mesh) use 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ColorA;
                half4 _ColorB;
                float _Pattern;
                float _Scale;
                float _Shine;
                float4 _BoundsMin;
                float4 _BoundsMax;
                float _Unit;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float3 local : TEXCOORD2; float3 normalOS : TEXCOORD3; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(world);
                o.local = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }
            float Fbm(float2 p)
            {
                float v = 0.0, a = 0.5;
                for (int k = 0; k < 5; k++) { v += a * Noise(p); p = p * 2.03 + 17.0; a *= 0.5; }
                return v;
            }
            half3 Hue(float h)
            {
                h = frac(h) * 6.0;
                return saturate(half3(abs(h - 3.0) - 1.0, 2.0 - abs(h - 2.0), 2.0 - abs(h - 4.0)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 q = (input.local - _BoundsMin.xyz) * _Unit / max(_Scale, 0.01);   // inches from the box's corner
                float3 an = abs(input.normalOS);
                float2 uv = an.x > an.y && an.x > an.z ? q.zy : an.y > an.z ? q.xz : q.xy;
                float3 size = (_BoundsMax.xyz - _BoundsMin.xyz);
                float3 t3 = saturate((input.local - _BoundsMin.xyz) / max(size, 1e-4));
                float along = size.x >= size.y && size.x >= size.z ? t3.x : size.z >= size.y ? t3.z : t3.y;
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewWS);
                half3 a = _ColorA.rgb, b = _ColorB.rgb;
                half3 albedo = a;
                half3 glow = 0;
                float shine = _Shine;
                int pattern = (int)round(_Pattern);
                if (pattern == 1) albedo = frac((uv.x + uv.y) * 0.5) < 0.5 ? a : b;
                else if (pattern == 2) albedo = lerp(a, b, smoothstep(0.0, 1.0, along));
                else if (pattern == 3) {
                    float2 c = uv * 5.0;
                    float2 cell = floor(c);
                    float2 f = frac(c);
                    bool way = fmod(cell.x + cell.y, 2.0) < 1.0;
                    float weave = way ? sin(f.y * 3.14159) : sin(f.x * 3.14159);
                    albedo = lerp(a, b, 0.35 + 0.65 * weave * weave);
                    shine = 0.6;
                }
                else if (pattern == 4) {
                    float m = Fbm(uv * 0.35);
                    float m2 = Fbm(uv * 0.35 + 40.0);
                    albedo = m > 0.55 ? b : m2 > 0.52 ? a * 0.55 + b * 0.2 : a;
                }
                else if (pattern == 5) {
                    float2 r = float2(1.0, 1.732);
                    float2 h = r * 0.5;
                    float2 g = uv * 1.6;
                    float2 p1 = fmod(abs(g), r) - h;
                    float2 p2 = fmod(abs(g - h), r) - h;
                    float2 p = dot(p1, p1) < dot(p2, p2) ? p1 : p2;
                    float edge = max(abs(p.x), dot(abs(p), normalize(float2(1.0, 1.732))));
                    float line_ = smoothstep(0.40, 0.46, edge);
                    albedo = lerp(a, b, line_);
                    glow = b * line_ * 0.6;
                }
                else if (pattern == 6) {
                    float facing = dot(n, v);
                    albedo = lerp(a, Hue(facing * 1.3 + (uv.x + uv.y) * 0.04 + _Time.y * 0.05) * 0.9 + 0.1, 0.75);
                    shine = 0.8;
                }
                else if (pattern == 7) {
                    float neb = Fbm(uv * 0.25 + float2(_Time.y * 0.02, 0));
                    albedo = lerp(a, b, smoothstep(0.35, 0.8, neb));
                    float2 sc = floor(uv * 6.0);
                    float star = Hash(sc);
                    float tw = 0.6 + 0.4 * sin(_Time.y * 3.0 + star * 40.0);
                    glow = star > 0.985 ? half3(1, 1, 1) * tw * 1.2 : 0;
                    glow += b * smoothstep(0.6, 0.9, neb) * 0.35;
                }
                else if (pattern == 8) {
                    float flow = Fbm(uv * 0.4 + float2(0, -_Time.y * 0.25));
                    float crack = 1.0 - smoothstep(0.02, 0.09, abs(flow - 0.5));
                    albedo = a;
                    glow = b * (crack * 1.6 + smoothstep(0.55, 0.75, flow) * 0.35);
                }
                else if (pattern == 9) {
                    float vein = abs(sin((uv.x + uv.y * 0.6) * 0.8 + Fbm(uv * 0.5) * 6.0));
                    albedo = lerp(b, a, smoothstep(0.0, 0.25, vein));
                    shine = 0.55;
                }
                else if (pattern == 10) {
                    // build 155: animal stripes (zebra, tiger): bands across the part's length, wobbled and forked by noise,
                    // thick in the middle and thinning to points
                    float w = Fbm(uv * 0.3) * 3.0 + sin(uv.y * 0.7) * 0.6;
                    float band = sin((uv.x * 1.6 + uv.y * 0.35 + w) * 3.14159);
                    float width = 0.35 + 0.45 * Fbm(uv * 0.15 + 7.0);
                    float stripe = smoothstep(width - 0.08, width + 0.08, band);
                    albedo = lerp(a, b, stripe);
                    shine = 0.25;
                }
                else if (pattern == 11 || pattern == 15) {
                    // build 166: metal flake / glitter: each little cell is a flake turned its own way that catches the light
                    float2 cell = floor(uv * (pattern == 11 ? 22.0 : 14.0));
                    float h1 = Hash(cell), h2 = Hash(cell + 31.7), h3 = Hash(cell + 77.1);
                    float3 tilt = normalize(n + (float3(h1, h2, h3) - 0.5) * 1.4);
                    Light key = GetMainLight();
                    float glint = pow(saturate(dot(tilt, normalize(key.direction + v))), pattern == 11 ? 30.0 : 60.0);
                    albedo = a * (0.85 + 0.25 * h3);
                    half3 flake = pattern == 11 ? b : Hue(h1 + h2);
                    float twinkle = pattern == 15 ? step(0.55, h2) : 1.0;
                    glow = flake * glint * twinkle * (pattern == 11 ? 1.1 : 2.0);
                    shine = 0.75;
                }
                else if (pattern == 12) {
                    float facing = saturate(dot(n, v));
                    albedo = lerp(b, a, smoothstep(0.1, 0.9, facing));
                    glow = b * pow(1.0 - facing, 3.0) * 0.25;
                    shine = 0.8;
                }
                else if (pattern == 13) {
                    float streak = Noise(float2(uv.x * 0.6, uv.y * 70.0)) * 0.6 + Noise(float2(uv.x * 2.0, uv.y * 180.0)) * 0.4;
                    albedo = a * (0.8 + 0.35 * streak);
                    shine = 0.6;
                }
                else if (pattern == 14) {
                    float facing = saturate(dot(n, v));
                    albedo = a * (0.35 + 0.65 * facing);
                    glow = b * pow(1.0 - facing, 2.5) * 0.35;
                    shine = 1.0;
                }
                else if (pattern == 16) {
                    float grain = Fbm(uv * float2(0.15, 1.2)) * 7.0 + uv.y * 2.2;
                    float ring = abs(frac(grain) - 0.5) * 2.0;
                    float fine = Noise(float2(uv.x * 0.8, uv.y * 40.0));
                    albedo = lerp(b, a, smoothstep(0.15, 0.6, ring)) * (0.9 + 0.15 * fine);
                    shine = 0.2;
                }
                else if (pattern == 17) {
                    // raised diamonds in a herringbone, as aluminum tread plate
                    float2 g = uv * 1.3;
                    float2 cell = floor(g);
                    float2 f = frac(g) - 0.5;
                    bool way = fmod(cell.x + cell.y, 2.0) < 1.0;
                    float2 r = way ? float2(f.x + f.y, f.x - f.y) : float2(f.x - f.y, f.x + f.y);
                    float d = abs(r.x) / 0.55 + abs(r.y) / 0.14;
                    float raised = 1.0 - smoothstep(0.8, 1.0, d);
                    albedo = a * (0.82 + 0.3 * raised) + b * raised * 0.15;
                    shine = 0.55 + 0.3 * raised;
                }
                else if (pattern == 18) {
                    albedo = lerp(a, b, smoothstep(0.495, 0.505, along));
                    shine = 0.45;
                }
                // build 182: more skins
                else if (pattern == 19) {
                    // checkered flag: 1/2" squares
                    float2 c = floor(uv * 2.0);
                    albedo = fmod(c.x + c.y, 2.0) < 1.0 ? a : b;
                    shine = 0.35;
                }
                else if (pattern == 20) {
                    // snakeskin: rows of overlapping scales, darker at their edges, a lighter spot in each
                    float2 g = uv * float2(3.0, 4.0);
                    float row = floor(g.y);
                    g.x += fmod(row, 2.0) * 0.5;
                    float2 f = frac(g) - float2(0.5, 0.2);
                    float d = length(f * float2(1.0, 1.4));
                    float edge = smoothstep(0.38, 0.5, d);
                    float h = Hash(floor(g));
                    albedo = lerp(a * (0.8 + 0.35 * h), b, edge);
                    albedo = lerp(albedo, a * 1.35, smoothstep(0.18, 0.0, d) * 0.5);
                    shine = 0.5;
                }
                else if (pattern == 21) {
                    // topographic: contour lines of a hilly map
                    float hgt = Fbm(uv * 0.22) * 12.0;
                    float lineW = abs(frac(hgt) - 0.5);
                    float major = abs(frac(hgt / 5.0) - 0.5);
                    float l = smoothstep(0.08, 0.0, lineW * 0.6) * 0.7 + smoothstep(0.03, 0.0, major * 0.25) * 0.3;
                    albedo = lerp(a, b, saturate(l));
                    glow = b * saturate(l) * 0.15;
                    shine = 0.3;
                }
                else if (pattern == 22) {
                    // circuit board: traces and pads on green, the traces' light running along them
                    float2 q = uv * 4.0;
                    float2 cell = floor(q);
                    float2 f = frac(q);
                    float h = Hash(cell);
                    float lineH = smoothstep(0.08, 0.02, abs(f.y - 0.5)) * step(0.5, h);
                    float lineV = smoothstep(0.08, 0.02, abs(f.x - 0.5)) * step(h, 0.35);
                    float pad = smoothstep(0.2, 0.14, length(f - 0.5)) * step(0.9, Hash(cell + 3.1));
                    float trace = saturate(max(max(lineH, lineV), pad));
                    float run = smoothstep(0.85, 1.0, frac((cell.x + cell.y * 0.37) * 0.13 - _Time.y * 0.4 + h));
                    albedo = lerp(a, lerp(half3(0.8, 0.65, 0.3), b, 0.4), trace);
                    glow = b * trace * run * 1.2;
                    shine = 0.4 + trace * 0.3;
                }
                else if (pattern == 23) {
                    // polka dots
                    float2 g = uv * 1.6;
                    g.x += fmod(floor(g.y), 2.0) * 0.5;
                    float d = length(frac(g) - 0.5);
                    albedo = lerp(b, a, smoothstep(0.24, 0.26, d));
                    shine = 0.4;
                }
                else if (pattern == 24) {
                    // aurora: glowing curtains drifting over the part
                    float n1 = Fbm(float2(uv.x * 0.25 + _Time.y * 0.05, uv.y * 0.12));
                    float band = exp(-pow((frac(uv.y * 0.12 + n1 * 1.5 - _Time.y * 0.03) - 0.5) * 5.0, 2.0));
                    half3 curtain = lerp(b, half3(0.55, 0.3, 1.0), smoothstep(0.3, 0.8, n1));
                    albedo = a + curtain * band * 0.25;
                    glow = curtain * band * 0.8;
                    float2 sc = floor(uv * 5.0);
                    glow += Hash(sc) > 0.988 ? half3(1, 1, 1) * (0.6 + 0.4 * sin(_Time.y * 2.0 + Hash(sc) * 40.0)) : 0;
                    shine = 0.6;
                }
                else if (pattern == 25) {
                    // tie-dye: a spiral of colors (one every 8")
                    float2 f = frac(uv * 0.125) - 0.5;
                    float swirl = atan2(f.y, f.x) / 6.28318 + length(f) * 2.5 + Fbm(uv * 0.2) * 0.3;
                    half3 rainbow = Hue(swirl);
                    albedo = lerp(lerp(a, b, frac(swirl * 2.0)), rainbow, 0.45);
                    shine = 0.25;
                }
                else if (pattern == 26) {
                    // digital camo: square pixels in four shades
                    float2 c = floor(uv * 3.0);
                    float m = Fbm(c * 0.12);
                    float m2 = Hash(c);
                    float level = floor(saturate(m * 1.4 + m2 * 0.25 - 0.2) * 4.0) / 3.0;
                    albedo = lerp(a * 1.25, b, level);
                    shine = 0.2;
                }
                else if (pattern == 27) {
                    // electric: dark with bolts crackling across it
                    float t = floor(_Time.y * 8.0);
                    float glowSum = 0;
                    for (int k = 0; k < 3; k++) {
                        float lane = Fbm(float2(uv.x * 0.6 + t * 0.37 + k * 5.0, k * 3.1)) * 6.0 + k * 2.1;
                        float d = abs(frac(uv.y * 0.18 + lane * 0.15) - 0.5);
                        glowSum += smoothstep(0.03, 0.0, d) * step(0.35, Hash(float2(t, k)));
                    }
                    albedo = a;
                    glow = b * saturate(glowSum) * 1.8 + b * 0.08;
                    shine = 0.5;
                }
                else if (pattern == 28) {
                    // damascus steel: wavy layers folded through the metal
                    float w = uv.y * 2.4 + sin(uv.x * 0.9 + Fbm(uv * 0.25) * 5.0) * 1.2 + Fbm(uv * 0.6) * 1.5;
                    float layer = abs(frac(w) - 0.5) * 2.0;
                    albedo = lerp(b, a, smoothstep(0.2, 0.7, layer));
                    shine = 0.75;
                }
                // build 191: more skins
                else if (pattern == 29) {
                    // plaid: wide and thin bands crossing, darker where they cross
                    float2 g = frac(uv * 0.5);
                    float bx = step(abs(g.x - 0.3), 0.14) + step(abs(g.x - 0.75), 0.03) * 0.6;
                    float by = step(abs(g.y - 0.3), 0.14) + step(abs(g.y - 0.75), 0.03) * 0.6;
                    float twill = step(0.5, frac((uv.x + uv.y) * 8.0)) * 0.08;
                    albedo = lerp(a, b, saturate(bx * 0.55 + by * 0.55)) * (1.0 - twill);
                    shine = 0.15;
                }
                else if (pattern == 30) {
                    // leopard: broken rings round lighter middles
                    float2 g = uv * 1.3;
                    float2 cell = floor(g);
                    float best = 9.0; float2 seed = 0;
                    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
                        float2 c = cell + float2(x, y);
                        float2 o = float2(Hash(c), Hash(c + 7.3)) * 0.7 + 0.15;
                        float d = length(g - c - o);
                        if (d < best) { best = d; seed = c; }
                    }
                    float wob = Fbm(g * 3.0) * 0.12;
                    float ring = smoothstep(0.2, 0.25, best + wob) * smoothstep(0.42, 0.36, best + wob);
                    float gap = step(0.25, frac(atan2(g.y - seed.y, g.x - seed.x) / 6.28318 * 3.0 + Hash(seed)));
                    float inner = smoothstep(0.25, 0.15, best + wob);
                    albedo = lerp(a, a * 0.75, inner);
                    albedo = lerp(albedo, b, ring * gap);
                    shine = 0.2;
                }
                else if (pattern == 31) {
                    // fish scales: overlapping round scales in rows, a shine on each
                    float2 g = uv * float2(2.5, 3.2);
                    float row = floor(g.y);
                    g.x += fmod(row, 2.0) * 0.5;
                    float2 f = frac(g);
                    float d = length(f - float2(0.5, 0.0));
                    float edge = smoothstep(0.48, 0.55, d);
                    float hgt = saturate(1.0 - d / 0.55);
                    albedo = lerp(lerp(b, a, hgt), b * 0.6, edge);
                    glow = a * pow(hgt, 6.0) * 0.25;
                    shine = 0.7;
                }
                else if (pattern == 32) {
                    // low poly: flat triangles, each a shade between the two colors
                    float2 g = uv * 0.9;
                    float2 c = floor(g);
                    float2 f = frac(g);
                    float upper = step(f.x, f.y);
                    float h = Hash(c + upper * 13.7);
                    albedo = lerp(a, b, h) * (0.85 + 0.3 * Hash(c * 1.7 + upper));
                    shine = 0.3;
                }
                else if (pattern == 33) {
                    // ripples: rings spreading over still water
                    float sum = 0;
                    for (int k = 0; k < 3; k++) {
                        float2 cen = float2(Hash(float2(k, 1.0)), Hash(float2(k, 2.0))) * 12.0;
                        float d = length(frac((uv - cen) / 12.0 + 0.5) * 12.0 - 6.0);
                        sum += sin(d * 5.0 - _Time.y * 2.5 - k * 2.0) * exp(-d * 0.25);
                    }
                    albedo = lerp(a, b, saturate(0.5 + sum * 0.35));
                    glow = b * saturate(sum) * 0.15;
                    shine = 0.85;
                }
                else if (pattern == 34) {
                    // rusted paint: paint worn through to rust in patches, with pitting
                    float m = Fbm(uv * 0.35) + Fbm(uv * 2.0) * 0.25;
                    float worn = smoothstep(0.5, 0.56, m);
                    half3 rust = lerp(b, b * 0.55, Fbm(uv * 6.0));
                    albedo = lerp(a * (0.9 + 0.1 * Noise(uv * 9.0)), rust, worn);
                    albedo *= 1.0 - step(0.985, Hash(floor(uv * 20.0))) * 0.4;
                    shine = lerp(0.35, 0.05, worn);
                }
                else if (pattern == 35) {
                    // flames: fire rising over a dark part
                    float2 p = float2(uv.x * 0.6, uv.y * 0.35 - _Time.y * 0.6);
                    float f = Fbm(p + Fbm(p * 1.5) * 0.8);
                    float heat = smoothstep(0.32, 0.72, f);
                    half3 fire = lerp(b, half3(1.0, 0.92, 0.5), smoothstep(0.75, 0.95, f));
                    albedo = lerp(a, fire * 0.6, heat);
                    glow = fire * heat * 1.1;
                    shine = 0.4;
                }
                else if (pattern == 36) {
                    // neon grid: glowing lines on black, a pulse running along them
                    float2 g = frac(uv * 0.5);
                    float l = max(smoothstep(0.04, 0.0, abs(g.x - 0.5)), smoothstep(0.04, 0.0, abs(g.y - 0.5)));
                    float pulse = smoothstep(0.9, 1.0, frac((uv.x + uv.y) * 0.05 - _Time.y * 0.35));
                    albedo = lerp(a, b * 0.6, l);
                    glow = b * l * (0.7 + pulse * 1.5);
                    shine = 0.6;
                }
                else if (pattern == 37) {
                    // cracked ice: pale cells with glowing cracks between them
                    float2 g = uv * 0.8;
                    float2 cell = floor(g);
                    float d1 = 9.0, d2 = 9.0;
                    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) {
                        float2 c = cell + float2(x, y);
                        float2 o = float2(Hash(c), Hash(c + 3.7));
                        float d = length(g - c - o);
                        if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                    }
                    float crack = smoothstep(0.06, 0.0, d2 - d1);
                    albedo = lerp(a * (0.85 + 0.2 * Fbm(uv)), b, crack);
                    glow = b * crack * 0.9;
                    shine = 0.9;
                }
                else if (pattern == 38) {
                    // chevrons: zigzag stripes
                    float z = uv.y * 0.8 + abs(frac(uv.x * 0.4) - 0.5) * 1.6;
                    albedo = frac(z) < 0.5 ? a : b;
                    shine = 0.35;
                }
                Light light = GetMainLight();
                float diffuse = saturate(dot(n, light.direction));
                float3 hv = normalize(light.direction + v);
                float spec = pow(saturate(dot(n, hv)), 40.0) * shine;
                half3 color = albedo * (0.72 + 0.6 * diffuse) + spec * 0.6 + glow;
                return half4(color, 1);
            }
            ENDHLSL
        }
        // build 148: as a part's own material (skins) it casts shadows and writes depth like the parts round it
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
    }
    Fallback Off
}
