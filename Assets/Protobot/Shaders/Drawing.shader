// V2 (#24): a drawing on a plastic piece (Polycarbonate/PieceDrawing), drawn over the piece's own mesh by a child renderer.
// The picture covers _Rect (x, z, width, depth) in the piece's own space and shows on its flat faces: the top, and the
// bottom too when _BothSides is 1 (see-through plastic: a marker on clear polycarbonate shows from below). Pulled toward
// the camera by Offset so it sits on the face. V2 (build 174): mapped by the mesh's uv (the flat piece's x, z), so a
// bent piece's drawing goes round the bend.
Shader "Protobot/Drawing"
{
    Properties
    {
        _MainTex ("Drawing", 2D) = "black" {}
        _Rect ("Rect (x, z, width, depth)", Vector) = (0, 0, 1, 1)
        _BothSides ("Both sides", Float) = 1
        _Filtered ("Mesh is the faces only (a bent piece)", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+20" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Drawing"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest LEqual
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -4

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Rect;
                float _BothSides;
                float _Filtered;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 local : TEXCOORD1; float3 normalOS : TEXCOORD2; float2 flat : TEXCOORD3; };

            Varyings Vert(Attributes input)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.local = input.positionOS.xyz;
                o.normalOS = input.normalOS;
                o.flat = input.uv;   // V2 (#26): the piece's flat x, z (the same as local.xz until it's bent)
                return o;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float ny = input.normalOS.y;
                // only the flat faces (not the cut edges); the bottom only on see-through plastic
                // (a bent piece's drawing mesh is already only its faces: DrawingFollow)
                if (_Filtered < 0.5 && (abs(ny) < 0.5 || (ny < 0 && _BothSides < 0.5))) discard;
                float2 uv = (input.flat - _Rect.xy) / max(_Rect.zw, 1e-4);
                if (any(uv < 0) || any(uv > 1)) discard;
                half4 ink = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                if (ink.a < 0.01) discard;
                Light light = GetMainLight();
                float diffuse = saturate(dot(normalize(input.normalWS), light.direction));
                // the app's colors show about twice their value under its light: ink as picked looks right at ~0.55
                half3 color = ink.rgb * (0.62 + 0.38 * diffuse);
                return half4(color, ink.a * 0.97);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
