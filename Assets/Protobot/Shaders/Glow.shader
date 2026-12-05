// V2 (Phase C, cosmetics): light added over the scene for auras, trails and underglow (Online/CosmeticRig).
// The mesh's uv says where the light is strongest: _Mode 0 = across (strongest along v = 0.5: rings, trails),
// 1 = from the middle (v = 0 in the middle, 1 at the edge: underglow discs). _Pulse makes it breathe, _Rainbow cycles
// the hue along u and with time.
Shader "Protobot/Glow"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _Intensity ("Intensity", Range(0, 4)) = 1.2
        _Mode ("Mode (0 across, 1 radial)", Float) = 0
        _Pulse ("Pulse speed", Float) = 0
        _Rainbow ("Rainbow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Glow"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _Mode;
                float _Pulse;
                float _Rainbow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                o.color = input.color;
                return o;
            }

            half3 Hue(float h)
            {
                h = frac(h) * 6.0;
                return saturate(half3(abs(h - 3.0) - 1.0, 2.0 - abs(h - 2.0), 2.0 - abs(h - 4.0)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float across = 1.0 - abs(input.uv.y * 2.0 - 1.0);
                float radial = 1.0 - saturate(input.uv.y);
                float shape = _Mode < 0.5 ? across * across : radial * radial;
                float pulse = _Pulse > 0.0 ? 0.7 + 0.3 * sin(_Time.y * _Pulse) : 1.0;
                half3 color = _Rainbow > 0.5 ? Hue(input.uv.x + _Time.y * 0.15) : _Color.rgb;
                // vertex alpha fades a trail's tail
                half3 light = color * shape * pulse * _Intensity * input.color.a;
                // alpha = its brightness: drawn into a see-through picture (the Locker, icons) it doesn't darken what's behind
                return half4(light, saturate(max(light.r, max(light.g, light.b))));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
