Shader "ApexFormula/WetAsphaltURP"
{
    Properties
    {
        _BaseMap ("Asphalt Albedo", 2D) = "gray" {}
        _BumpMap ("Asphalt Normal", 2D) = "bump" {}
        _BaseColor ("Road Tint", Color) = (0.85, 0.87, 0.90, 1)
        _BumpScale ("Normal Scale", Range(0, 2)) = 0.85
        _Wetness ("Wetness", Range(0, 1)) = 0.0
        _RainAmount ("Rain Ripples", Range(0, 1)) = 0.0
        _GrooveDark ("Racing Groove Strength", Range(0, 0.5)) = 0.22
        _SkyReflectColor ("Sky Reflection Tint", Color) = (0.45, 0.58, 0.78, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 tangentWS  : TEXCOORD2;
                float3 bitangentWS: TEXCOORD3;
                float2 uv         : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
                float4 shadowCoord: TEXCOORD6;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half4  _SkyReflectColor;
                half   _BumpScale;
                half   _Wetness;
                half   _RainAmount;
                half   _GrooveDark;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Procedural raindrop ring perturbation for puddles
            half2 RainRipple(float2 worldXZ, float time)
            {
                float2 cell = floor(worldXZ * 2.2);
                float2 local = frac(worldXZ * 2.2) - 0.5;
                float rnd = Hash21(cell);
                float t = frac(time * 1.15 + rnd);
                float dist = length(local);
                float ring = sin((dist - t * 0.48) * 38.0) * exp(-dist * 7.0) * (1.0 - t);
                return (dist > 0.001) ? (half2)(normalize(local) * ring * 0.14) : half2(0, 0);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.tangentWS = normInputs.tangentWS;
                OUT.bitangentWS = normInputs.bitangentWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // World-tiled detail UV keeps texel density razor-sharp on any track length
                float2 roadUV = float2(IN.uv.x * _BaseMap_ST.x, IN.uv.y * _BaseMap_ST.y);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, roadUV).rgb * _BaseColor.rgb;

                // Dual rubbered-in tyre tracks near track center-left and center-right
                half uCentered = abs(IN.uv.x - 0.5) * 2.0;
                half groove = exp(-pow((uCentered - 0.22) * 5.0, 2.0)) + exp(-pow((uCentered - 0.0) * 6.0, 2.0)) * 0.45;
                albedo *= (1.0 - saturate(groove) * _GrooveDark);

                // Crisp white track edge lines at u ~ 0.035 and 0.965
                half edgeLine = smoothstep(0.92, 0.945, uCentered) * (1.0 - smoothstep(0.965, 0.985, uCentered));
                albedo = lerp(albedo, half3(0.92, 0.93, 0.95), edgeLine * 0.85);

                // Puddle mask from smooth world-space low-frequency noise
                float puddleNoise = ValueNoise(IN.positionWS.xz * 0.055) * 0.65 + ValueNoise(IN.positionWS.xz * 0.14) * 0.35;
                half puddle = smoothstep(0.46, 0.68, puddleNoise) * _Wetness;
                half damp = saturate(_Wetness * 0.7 + puddle * 0.5);

                // Wet asphalt darkens albedo via internal light scattering
                albedo *= lerp(1.0, 0.42, damp);

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, roadUV), _BumpScale * (1.0 - puddle * 0.85));
                if (_RainAmount > 0.05 && puddle > 0.05)
                {
                    half2 rip = RainRipple(IN.positionWS.xz, _Time.y) * _RainAmount * puddle;
                    normalTS.xy += rip;
                    normalTS = normalize(normalTS);
                }

                float3x3 tbn = float3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS));
                half3 N = normalize(mul(normalTS, tbn));
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight(IN.shadowCoord);
                half3 L = normalize(mainLight.direction);
                half3 H = normalize(L + V);
                half NdotL = saturate(dot(N, L));
                half NdotV = saturate(dot(N, V));
                half NdotH = saturate(dot(N, H));
                half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                // Specular: rough mineral aggregate when dry, mirror-like puddles when wet
                half smooth = lerp(0.24 + groove * 0.14, 0.94, saturate(puddle * 1.15 + _Wetness * 0.35));
                half specPow = exp2(9.0 * smooth + 1.5);
                half fresnel = 0.03 + 0.97 * pow(1.0 - NdotV, 5.0);
                half spec = pow(NdotH, specPow) * (specPow * 0.03) * lerp(0.35, 1.8, damp);

                // Micro-aggregate mineral glint
                half glint = step(0.92, Hash21(floor(IN.positionWS.xz * 18.0))) * 0.12 * NdotL;

                half3 R = reflect(-V, N);
                half3 envRefl = GlossyEnvironmentReflection(R, 1.0 - smooth, 1.0);
                half3 skyMix = lerp(envRefl, _SkyReflectColor.rgb * 1.25, 0.35);

                half3 ambient = SampleSH(N) * albedo;
                half3 direct = (albedo * NdotL + (spec + glint) * mainLight.color) * mainLight.color * shadow;
                half3 reflection = skyMix * fresnel * lerp(0.08, 0.95, saturate(puddle + _Wetness * 0.45));

                half3 col = ambient + direct + reflection;
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
