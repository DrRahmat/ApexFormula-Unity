Shader "ApexFormula/SkyDomeURP"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.08, 0.24, 0.56, 1)
        _HorizonColor ("Horizon Color", Color) = (0.58, 0.76, 0.95, 1)
        _GroundColor ("Ground Haze", Color) = (0.14, 0.18, 0.24, 1)
        _SunColor ("Sun Color", Color) = (1.0, 0.93, 0.80, 1)
        _SunDir ("Sun Direction", Vector) = (0.4, 0.5, 0.7, 0)
        _CloudTint ("Cloud Tint", Color) = (0.96, 0.97, 1.0, 1)
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.45
        _NightFactor ("Night Factor", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4  _ZenithColor;
                half4  _HorizonColor;
                half4  _GroundColor;
                half4  _SunColor;
                float4 _SunDir;
                half4  _CloudTint;
                half   _CloudCoverage;
                half   _NightFactor;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                    lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x),
                    f.y
                );
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += a * Noise2D(p);
                    p = p * 2.04 + float2(17.1, 31.7);
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float y = d.y;

                // Rayleigh / horizon gradient
                half tUp = pow(saturate(y), 0.48);
                half3 sky = lerp(_HorizonColor.rgb, _ZenithColor.rgb, tUp);
                sky = lerp(_GroundColor.rgb, sky, smoothstep(-0.18, 0.03, y));

                // Sun disc & Mie scattering halo
                float3 sunDir = normalize(_SunDir.xyz);
                float sunDot = max(0.0, dot(d, sunDir));
                half mieHalo = pow(sunDot, 12.0) * 0.45 + pow(sunDot, 96.0) * 0.9;
                half sunDisc = smoothstep(0.9982, 0.9994, sunDot) * 2.4;
                sky += _SunColor.rgb * (mieHalo + sunDisc) * (1.0 - _NightFactor * 0.85);

                // Procedural animated volumetric-style cloud deck above horizon
                if (y > 0.02)
                {
                    float2 cloudUV = d.xz / (y + 0.16) * 1.15 + float2(_Time.y * 0.008, _Time.y * 0.003);
                    float c = Fbm(cloudUV);
                    float thresh = lerp(0.74, 0.34, _CloudCoverage);
                    half cloudMask = smoothstep(thresh, thresh + 0.24, c) * smoothstep(0.02, 0.22, y);
                    half cloudSun = pow(sunDot, 4.0) * 0.45 + 0.55;
                    half3 cCol = _CloudTint.rgb * cloudSun * lerp(1.0, 0.22, _NightFactor);
                    sky = lerp(sky, cCol, cloudMask * 0.78);
                }

                // Crisp twinkling stars at night
                if (_NightFactor > 0.15 && y > 0.06)
                {
                    float2 starUV = floor(d.xz / (y + 0.35) * 140.0);
                    float star = Hash21(starUV);
                    float twinkle = 0.65 + 0.35 * sin(_Time.y * 3.0 + star * 60.0);
                    half sMask = step(0.9955, star) * twinkle * _NightFactor * smoothstep(0.06, 0.35, y);
                    sky += half3(0.85, 0.92, 1.0) * sMask * 1.8;
                }

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
