Shader "ApexFormula/CarPaintURP"
{
    Properties
    {
        _BaseMap ("Paint Albedo", 2D) = "white" {}
        _BaseColor ("Base Tint", Color) = (1,1,1,1)
        _BumpMap ("Detail Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2)) = 0.35
        _Metallic ("Metallic", Range(0, 1)) = 0.55
        _Smoothness ("Base Smoothness", Range(0, 1)) = 0.86
        _ClearCoat ("Clear Coat Strength", Range(0, 1)) = 0.92
        _ClearCoatSmooth ("Clear Coat Gloss", Range(0, 1)) = 0.97
        _FlakeStrength ("Metallic Flake", Range(0, 0.5)) = 0.14
        _FresnelColor ("Fresnel Rim Tint", Color) = (1, 1, 1, 1)
        _Damage ("Damage Scuff", Range(0, 1)) = 0.0
        _Wetness ("Wetness", Range(0, 1)) = 0.0
        [HDR] _EmissionColor ("Emission Color", Color) = (0,0,0,1)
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
                half4  _FresnelColor;
                half4  _EmissionColor;
                half   _BumpScale;
                half   _Metallic;
                half   _Smoothness;
                half   _ClearCoat;
                half   _ClearCoatSmooth;
                half   _FlakeStrength;
                half   _Damage;
                half   _Wetness;
            CBUFFER_END

            half Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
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
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texCol = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
                half3 albedo = texCol.rgb;

                // Subtle damage scuffing & carbon exposure near nose/edges
                half scuffNoise = Hash21(floor(IN.uv * 48.0));
                half scuffMask = saturate(_Damage * 1.4 - scuffNoise * 0.65);
                albedo = lerp(albedo, half3(0.09, 0.095, 0.11), scuffMask * 0.72);

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv * 4.0), _BumpScale);
                float3x3 tbn = float3x3(normalize(IN.tangentWS), normalize(IN.bitangentWS), normalize(IN.normalWS));
                half3 N = normalize(mul(normalTS, tbn));
                half3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                Light mainLight = GetMainLight(IN.shadowCoord);
                half3 L = normalize(mainLight.direction);
                half3 H = normalize(L + V);
                half NdotL = saturate(dot(N, L));
                half NdotV = saturate(dot(N, V));
                half NdotH = saturate(dot(N, H));
                half VdotH = saturate(dot(V, H));

                half shadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;

                // Metallic flake sparkle in sunlight
                half flake = Hash21(floor(IN.positionWS.xz * 260.0 + IN.positionWS.y * 180.0));
                half sparkle = step(0.84, flake) * _FlakeStrength * (1.0 - scuffMask);

                // Base PBR lobe
                half smooth = saturate(lerp(_Smoothness, 0.96, _Wetness) - scuffMask * 0.45);
                half rough = max(0.04, 1.0 - smooth);
                half metal = _Metallic * (1.0 - scuffMask * 0.5);
                half3 F0 = lerp(half3(0.04, 0.04, 0.04), albedo, metal);
                half3 F = F0 + (1.0 - F0) * pow(1.0 - VdotH, 5.0);

                half specPow = exp2(10.0 * smooth + 1.0);
                half3 spec = F * pow(NdotH, specPow) * (specPow + 8.0) * 0.04;

                // Dual-layer automotive clearcoat lobe
                half coatSmooth = saturate(lerp(_ClearCoatSmooth, 0.99, _Wetness));
                half coatPow = exp2(11.0 * coatSmooth + 2.0);
                half coatFresnel = 0.04 + 0.96 * pow(1.0 - NdotV, 5.0);
                half coatSpec = pow(NdotH, coatPow) * (coatPow * 0.025) * _ClearCoat * (1.0 - scuffMask * 0.8);

                half3 diffuse = albedo * (1.0 - metal * 0.85) * NdotL;
                half3 direct = (diffuse + spec + coatSpec + sparkle * NdotL) * mainLight.color * shadow;

                // Environment reflection & ambient hemisphere
                half3 R = reflect(-V, N);
                half3 envSpec = GlossyEnvironmentReflection(R, rough * 0.65, 1.0);
                half3 coatEnv = GlossyEnvironmentReflection(R, (1.0 - coatSmooth) * 0.35, 1.0);
                half3 ambient = SampleSH(N) * albedo * (1.0 - metal * 0.5);

                half3 fresnelRim = _FresnelColor.rgb * coatFresnel * (0.28 + 0.35 * _Wetness);
                half3 col = ambient + direct + envSpec * F * 0.85 + coatEnv * coatFresnel * _ClearCoat * 0.65 + fresnelRim * 0.25 + _EmissionColor.rgb;

                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct ShadowAttr
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct ShadowVary
            {
                float4 positionCS : SV_POSITION;
            };

            ShadowVary ShadowVert(ShadowAttr IN)
            {
                ShadowVary OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                float3 nrmWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, nrmWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }

            half4 ShadowFrag(ShadowVary IN) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
