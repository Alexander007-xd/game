Shader "Anime/GlowEffect"
{
    Properties
    {
        [Header(Glow)]
        _GlowColor ("Glow Color", Color) = (0.8, 0.9, 1, 1)
        _GlowIntensity ("Glow Intensity", Range(0, 10)) = 2.0
        _GlowRadius ("Glow Radius", Range(0, 1)) = 0.5
        _CoreIntensity ("Core Intensity", Range(0, 5)) = 1.0

        [Header(Pulse)]
        _PulseSpeed ("Pulse Speed", Range(0, 5)) = 1.0
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.3
        _PulseEnabled ("Pulse Enabled", Float) = 1.0

        [Header(Texture)]
        _MainTex ("Glow Texture", 2D) = "white" {}
        _NoiseTex ("Noise Texture", 2D) = "black" {}

        [Header(Softness)]
        _SoftEdge ("Soft Edge", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+1" "RenderPipeline" = "UniversalPipeline" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float3 viewDir : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _GlowColor;
            float _GlowIntensity;
            float _GlowRadius;
            float _CoreIntensity;
            float _PulseSpeed;
            float _PulseAmount;
            float _PulseEnabled;
            float _SoftEdge;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                // Billboard effect
                float3 posOS = input.positionOS.xyz;
                float3 center = float3(0, 0, 0);
                float3 dir = posOS - center;

                // Always face camera
                float3 viewOffset = dir.x * GetWorldToObjectMatrix()._m00_m10_m20
                                  + dir.y * GetWorldToObjectMatrix()._m01_m11_m21
                                  + dir.z * GetWorldToObjectMatrix()._m02_m12_m22 * 0; // Flatten Z

                posOS = center + viewOffset;
                output.positionCS = TransformObjectToHClip(posOS);

                output.uv = input.uv;
                output.color = input.color;
                output.viewDir = ObjSpaceViewDir(input.positionOS);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Radial gradient
                float2 center = input.uv - 0.5;
                float dist = length(center);
                float radialGradient = 1.0 - saturate(dist / _GlowRadius);

                // Soft edge
                radialGradient = smoothstep(0, _SoftEdge, radialGradient);

                // Core brightness
                float core = exp(-dist * 8.0) * _CoreIntensity;

                // Pulse animation
                float pulse = 1.0;
                #ifdef _PULSE_ENABLED
                pulse = 1.0 + sin(_Time.y * _PulseSpeed) * _PulseAmount;
                #endif

                // Sample textures
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half noise = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, input.uv * 0.5 + _Time.y * 0.02).r;

                // Combine
                float intensity = radialGradient + core;
                intensity *= pulse;
                intensity += noise * 0.05;

                half4 finalColor = _GlowColor * intensity * _GlowIntensity * input.color;
                finalColor.rgb *= finalColor.a;

                return finalColor;
            }
            ENDHLSL
        }
    }
}
