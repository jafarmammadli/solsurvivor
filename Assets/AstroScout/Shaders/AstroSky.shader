// Procedural sky for RenderSettings.skybox: vertical gradient plus a glow around the sun.
Shader "AstroScout/Sky"
{
    Properties
    {
        _Top ("Top", Color) = (0,0,0,1)
        _Horizon ("Horizon", Color) = (0.1,0.1,0.1,1)
        _Bottom ("Bottom", Color) = (0,0,0,1)
        _SunDir ("Sun Direction", Vector) = (0,0.2,1,0)
        _GlowColor ("Glow Color", Color) = (1,1,1,1)
        _SunGlow ("Glow Strength", Float) = 0.4
        _Exp ("Gradient Exponent", Float) = 0.5
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Top;
                half4 _Horizon;
                half4 _Bottom;
                float4 _SunDir;
                half4 _GlowColor;
                half _SunGlow;
                half _Exp;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                half3 col = y >= 0 ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(y), _Exp))
                                   : lerp(_Horizon.rgb, _Bottom.rgb, saturate(-y * 6.0));
                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                col += _GlowColor.rgb * (pow(s, 5.0) * _SunGlow + pow(s, 60.0) * _SunGlow * 1.5);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
