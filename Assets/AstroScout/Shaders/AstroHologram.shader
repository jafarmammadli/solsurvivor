// Additive hologram: bright rim (fresnel) + moving scan lines. Used for scanner beams and discovery holograms.
Shader "AstroScout/Hologram"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.3,0.9,1,1)
        _Intensity ("Intensity", Float) = 1.5
        _LineDensity ("Line Density", Float) = 18
        _Alpha ("Alpha", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend One One
        ZWrite Off
        Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Intensity;
                half _LineDensity;
                half _Alpha;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 viewDir = normalize(GetCameraPositionWS() - i.positionWS);
                float f = 1.0 - saturate(abs(dot(n, viewDir)));
                f = f * f;
                float scan = 0.65 + 0.35 * sin(i.positionWS.y * _LineDensity - _Time.y * 5.0);
                half3 col = _BaseColor.rgb * _Intensity * (0.22 + f * 1.6) * scan * _Alpha;
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
