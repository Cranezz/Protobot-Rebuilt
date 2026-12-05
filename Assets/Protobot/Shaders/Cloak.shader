// V2 (Phase B, private replays): a private robot is drawn "cloaked": the field behind it seen through it, bent by its
// surface (the camera's opaque copy, sampled at an offset along the surface's normal), with a bright edge where the
// surface turns away and a faint ripple, so what the robot does stays visible but not what it's made of.
// The camera must make an opaque copy (ReplayViewer turns it on for the main camera while a cloaked replay plays).
Shader "Protobot/Cloak"
{
    Properties
    {
        _EdgeColor ("Edge color", Color) = (0.55, 0.85, 1, 1)
        _Tint ("Tint", Color) = (0.75, 0.9, 1, 1)
        _Bend ("Bend", Range(0, 0.1)) = 0.04
        _EdgePower ("Edge power", Range(0.5, 8)) = 2.5
        _EdgeStrength ("Edge strength", Range(0, 2)) = 0.7
        _Ripple ("Ripple", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Cloak"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            ZTest LEqual
            Cull Back
            Blend Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
                half4 _Tint;
                float _Bend;
                float _EdgePower;
                float _EdgeStrength;
                float _Ripple;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(input.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.screen = ComputeScreenPos(p.positionCS);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 n = normalize(input.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(input.positionWS));
                float facing = saturate(dot(n, v));
                // the surface's normal as seen on screen bends the picture behind it, more toward the edges
                float3 nView = mul((float3x3)UNITY_MATRIX_V, n);
                float wave = sin(input.positionWS.y * 1.7 + input.positionWS.x * 0.9 + _Time.y * 2.2)
                           * sin(input.positionWS.z * 1.3 - _Time.y * 1.6);
                float2 uv = input.screen.xy / input.screen.w;
                uv += nView.xy * _Bend * (1.0 - facing * 0.6) + wave * _Bend * 0.25 * _Ripple;
                half3 behind = SampleSceneColor(saturate(uv));
                float edge = pow(1.0 - facing, _EdgePower) * _EdgeStrength;
                float shimmer = (wave * 0.5 + 0.5) * _Ripple * 0.15;
                half3 color = behind * _Tint.rgb + _EdgeColor.rgb * (edge + shimmer * (1.0 - facing));
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
