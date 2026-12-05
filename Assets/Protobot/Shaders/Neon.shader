// V2 (cosmetics, build 146): neon edges. Drawn over a robot's parts (Online/CosmeticRig overlays: the part's own mesh
// again) as light added where the surface turns away from the camera (a rim), plus a faint wash over the faces.
// _Pulse breathes, _Rainbow cycles the hue round the part, _Flow (plasma) runs bands of colour through it.
Shader "Protobot/Neon"
{
    Properties
    {
        _Color ("Color", Color) = (0.2, 1, 1, 1)
        _Intensity ("Intensity", Range(0, 4)) = 1.6
        _Rim ("Rim power", Range(0.5, 8)) = 2.2
        _Wash ("Face wash", Range(0, 1)) = 0.08
        _Pulse ("Pulse speed", Float) = 0
        _Rainbow ("Rainbow", Float) = 0
        _Flow ("Plasma flow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+5" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Neon"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Back
            Offset -1, -1
            Blend One One

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Intensity;
                float _Rim;
                float _Wash;
                float _Pulse;
                float _Rainbow;
                float _Flow;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 viewWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.viewWS = GetWorldSpaceViewDir(world);
                o.positionWS = world;
                return o;
            }

            half3 Hue(float h)
            {
                h = frac(h) * 6.0;
                return saturate(half3(abs(h - 3.0) - 1.0, 2.0 - abs(h - 2.0), 2.0 - abs(h - 4.0)));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(input.viewWS);
                float facing = saturate(abs(dot(n, v)));
                float rim = pow(1.0 - facing, _Rim);
                float pulse = _Pulse > 0.0 ? 0.65 + 0.35 * sin(_Time.y * _Pulse) : 1.0;
                float3 p = input.positionWS;
                half3 color = _Color.rgb;
                if (_Rainbow > 0.5) color = Hue((p.x + p.y + p.z) * 0.15 + _Time.y * 0.25);
                float bands = 1.0;
                if (_Flow > 0.5) {
                    float s = sin((p.x * 0.35 + p.y * 0.5 + p.z * 0.25) - _Time.y * 3.0);
                    bands = 0.55 + 0.45 * s * s;
                    color = Hue(p.y * 0.03 + p.x * 0.01 - _Time.y * 0.25);
                }
                half3 light = color * (rim + _Wash) * pulse * bands * _Intensity;
                return half4(light, saturate(max(light.r, max(light.g, light.b))));
            }
            ENDHLSL
        }
    }
    Fallback Off
}
