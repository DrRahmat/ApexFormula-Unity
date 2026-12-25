Shader "ApexFormula/SpeedVFXURP"
{
    Properties
    {
        [HDR] _Color ("Ribbon Color", Color) = (0.3, 0.85, 1.0, 0.65)
        _ScrollSpeed ("Scroll Speed", Float) = 6.0
        _Intensity ("Intensity", Range(0, 3)) = 1.2
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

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
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _ScrollSpeed;
                half  _Intensity;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float edgeFade = sin(saturate(IN.uv.y) * 3.14159265);
                float tailFade = smoothstep(0.0, 0.25, IN.uv.x) * (1.0 - smoothstep(0.65, 1.0, IN.uv.x));
                float pulse = 0.65 + 0.35 * sin(IN.uv.x * 24.0 - _Time.y * _ScrollSpeed);
                half alpha = saturate(edgeFade * tailFade * pulse * _Color.a * IN.color.a);
                return half4(_Color.rgb * IN.color.rgb * _Intensity * alpha, alpha);
            }
            ENDHLSL
        }
    }
}
