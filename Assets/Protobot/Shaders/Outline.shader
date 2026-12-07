// Paints a coloured edge just outside each silhouette in the outline mask, in that silhouette's colour,
// over the camera image (Protobot.Rendering.OutlineFeature).
Shader "Hidden/Protobot/Outline"
{
    Properties
    {
        _OutlineWidth ("Width (px)", Float) = 2.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Name "Outline"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _OutlineWidth;
            float4 _OutlineTexel;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                // V2 (build 165): the mask's alpha is 1 for a full outline, 0.5 for a thin one: a thin silhouette only
                // reaches the near ring (half the width), a full one both.
                float inside = saturate(SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).a * 2.0);
                float4 around = 0;  // the strongest silhouette nearby, with its colour
                float weight = 0;
                [unroll]
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * (6.2831853 / 12.0);
                    float2 offset = float2(cos(angle), sin(angle)) * _OutlineTexel.xy;
                    float4 far = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + offset * _OutlineWidth);
                    float4 near = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv + offset * _OutlineWidth * 0.5);
                    float farWeight = saturate(far.a * 2.0 - 1.0);
                    float nearWeight = saturate(near.a * 2.0);
                    if (farWeight > weight) { weight = farWeight; around = far; }
                    if (nearWeight > weight) { weight = nearWeight; around = near; }
                }
                float edge = saturate(weight - inside);
                float3 color = around.rgb / max(around.a, 1e-4);  // undo the bilinear fade toward the clear border
                return half4(color, edge);
            }
            ENDHLSL
        }
    }
}
