// Procedural sky for RenderSettings.skybox: vertical gradient plus a glow around the sun,
// plus an optional real star map (NASA SVS Deep Star Maps 2020, equirectangular RA/Dec) on airless worlds.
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
        _GlowExp ("Glow Falloff (higher = tighter)", Float) = 5
        _GlowMix ("Glow Mix (0 add light, 1 tint sky)", Range(0,1)) = 0
        _HazeColor ("Horizon Haze Color", Color) = (1,1,1,1)
        _Haze ("Horizon Haze Strength", Range(0,1)) = 0
        [NoScaleOffset] _StarTex ("Star Map (RA/Dec equirect)", 2D) = "black" {}
        _StarAmt ("Star Map Brightness (0 = off)", Float) = 0
        _StarR0 ("Sky -> celestial row 0", Vector) = (1,0,0,0)
        _StarR1 ("Sky -> celestial row 1", Vector) = (0,1,0,0)
        _StarR2 ("Sky -> celestial row 2", Vector) = (0,0,1,0)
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
                half _GlowExp;
                half _GlowMix;
                half4 _HazeColor;
                half _Haze;
                half _StarAmt;
                float4 _StarR0, _StarR1, _StarR2;
                float4 _StarTex_TexelSize;
            CBUFFER_END
            TEXTURE2D(_StarTex); SAMPLER(sampler_StarTex);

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
                // horizon haze: a dusty atmosphere is brightest in a band along the horizon
                col = lerp(col, _HazeColor.rgb, _Haze * exp(-abs(y) * 9.0));
                // sun glow: _GlowMix 0 adds light (airless/clear), 1 tints the sky toward the glow color
                // (Mars: fine dust scatters blue forward, so the sky near the Sun is blue-grey, not brighter tan)
                float s = saturate(dot(d, normalize(_SunDir.xyz)));
                half broad = saturate(pow(s, _GlowExp) * _SunGlow);
                col = lerp(col, _GlowColor.rgb, broad * _GlowMix);
                col += _GlowColor.rgb * (broad * (1.0 - _GlowMix) + pow(s, 60.0) * _SunGlow * 1.5);
                // real star map: rotate the view direction into celestial axes (y = north pole, RA from x toward z),
                // then RA/Dec -> equirect UV (SVS layout: RA 0h at the centre, RA grows to the left)
                if (_StarAmt > 0)
                {
                    float3 c = float3(dot(_StarR0.xyz, d), dot(_StarR1.xyz, d), dot(_StarR2.xyz, d));
                    float2 uv = float2(0.5 - atan2(c.z, c.x) * (0.5 / PI), asin(clamp(c.y, -1.0, 1.0)) / PI + 0.5);
                    // mip selection without a seam where u wraps from 1 back to 0
                    float2 dx = ddx(uv), dy = ddy(uv);
                    dx.x -= round(dx.x); dy.x -= round(dy.x);
                    half3 st = SAMPLE_TEXTURE2D_GRAD(_StarTex, sampler_StarTex, frac(uv), dx, dy).rgb;
                    // drop the faint unresolved background (map median ~0.0076) so space stays black. Zoomed in (telephoto
                    // shots: one texel covers several pixels) that background shows as a mottled texel grid, so cut more.
                    float mag = 1.0 / max(length(dx * _StarTex_TexelSize.zw) + length(dy * _StarTex_TexelSize.zw), 1e-4);
                    st = max(st - lerp(0.008, 0.035, saturate((mag - 1.0) / 2.0)), 0.0);
                    // stars fade out toward the bright parts of the sky (the sun glow and any daylight)
                    half sky = max(col.r, max(col.g, col.b));
                    col += st * _StarAmt * saturate(1.0 - sky * 4.0);
                }
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
