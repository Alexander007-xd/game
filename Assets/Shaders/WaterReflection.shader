Shader "Anime/WaterReflection"
{
    Properties
    {
        [Header(Colors)]
        _ShallowColor ("Shallow Color", Color) = (0.3, 0.7, 0.9, 0.6)
        _DeepColor ("Deep Color", Color) = (0.1, 0.3, 0.6, 0.8)
        _DepthGradient ("Depth Gradient", Range(0, 1)) = 0.5

        [Header(Waves)]
        _WaveHeight ("Wave Height", Range(0, 0.5)) = 0.08
        _WaveFrequency ("Wave Frequency", Range(0, 5)) = 2.0
        _WaveSpeed ("Wave Speed", Range(0, 2)) = 0.5
        _WaveTime ("Wave Time", Float) = 0

        [Header(Reflection)]
        _ReflectionIntensity ("Reflection Intensity", Range(0, 1)) = 0.3
        _ReflectionSmoothness ("Reflection Smoothness", Range(0, 1)) = 0.7
        _CubeMap ("Reflection Cubemap", Cube) = "" {}

        [Header(Flow)]
        _FlowOffset ("Flow Offset", Vector) = (0, 0, 0, 0)

        [Header(Foam)]
        _FoamColor ("Foam Color", Color) = (1, 1, 1, 0.8)
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.1
        _FoamNoiseScale ("Foam Noise Scale", Range(0, 10)) = 3.0

        [Header(Fresnel)]
        _FresnelPower ("Fresnel Power", Range(0, 5)) = 2.0
        _FresnelIntensity ("Fresnel Intensity", Range(0, 2)) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 uv : TEXCOORD0; // xy = main uv, zw = animated uv
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                float4 screenPos : TEXCOORD4;
            };

            TEXTURE2D(_CameraOpaqueTexture);
            SAMPLER(sampler_CameraOpaqueTexture);

            CBUFFER_START(UnityPerMaterial)
            float4 _ShallowColor;
            float4 _DeepColor;
            float _DepthGradient;
            float _WaveHeight;
            float _WaveFrequency;
            float _WaveSpeed;
            float _WaveTime;
            float _ReflectionIntensity;
            float _ReflectionSmoothness;
            float4 _FlowOffset;
            float4 _FoamColor;
            float _FoamAmount;
            float _FoamNoiseScale;
            float _FresnelPower;
            float _FresnelIntensity;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                // Vertex displacement for waves
                float3 posOS = input.positionOS.xyz;
                float wave = sin(input.uv.x * _WaveFrequency * 10.0 + _WaveTime * _WaveSpeed) * _WaveHeight
                           + cos(input.uv.y * _WaveFrequency * 7.0 + _WaveTime * _WaveSpeed * 1.3) * _WaveHeight * 0.5;
                posOS.y += wave;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(posOS);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.screenPos = positionInputs.positionNDC;

                output.uv.xy = input.uv;
                output.uv.zw = input.uv + _FlowOffset.xy * _WaveTime;

                // Disturbed normals
                float3 normalOS = input.normalOS;
                normalOS.x += wave * 0.3;
                normalOS.z += wave * 0.2;
                normalOS = normalize(normalOS);

                VertexNormalInputs normalInputs = GetVertexNormalInputs(normalOS);
                output.normalWS = normalInputs.normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(output.positionWS);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Normals
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);

                // Animated UVs
                float2 uv1 = input.uv.xy * 2.0 + _FlowOffset.xy * _WaveTime * 0.5;
                float2 uv2 = input.uv.zw * 1.5 + _FlowOffset.xy * _WaveTime * 0.3;

                // Wave normals from flow
                float waveN1 = sin(uv1.x * _WaveFrequency * 5.0 + _WaveTime) * cos(uv1.y * _WaveFrequency * 3.0 + _WaveTime);
                float waveN2 = sin(uv2.x * _WaveFrequency * 4.0 + _WaveTime * 1.2) * cos(uv2.y * _WaveFrequency * 7.0 + _WaveTime * 0.8);
                float3 waveNormal = normalize(float3(waveN1 * _WaveHeight * 5.0, 1.0, waveN2 * _WaveHeight * 5.0));

                // Blend normals
                float3 finalN = normalize(lerp(N, waveNormal, 0.5));

                // Depth-based color
                float depthFactor = saturate(input.positionWS.y * 0.5 + 0.5);
                half4 waterColor = lerp(_DeepColor, _ShallowColor, depthFactor);

                // Fresnel
                float fresnel = pow(1.0 - saturate(dot(V, finalN)), _FresnelPower) * _FresnelIntensity;

                // Reflection (sample opaque texture)
                float2 screenUV = input.screenPos.xy / input.screenPos.w;
                float2 distortion = float2(waveN1, waveN2) * 0.02 * _ReflectionSmoothness;
                half4 reflection = SAMPLE_TEXTURE2D(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, screenUV + distortion);
                reflection *= _ReflectionIntensity;

                // Foam
                float foamNoise = sin(input.uv.x * _FoamNoiseScale * 10.0 + _WaveTime * 2.0)
                                * cos(input.uv.y * _FoamNoiseScale * 8.0 + _WaveTime * 1.5);
                float foam = saturate((foamNoise - (1.0 - _FoamAmount * 2.0)) / 0.5);
                foam *= saturate(1.0 - depthFactor * 2.0);

                // Combine
                half3 finalColor = waterColor.rgb;
                finalColor = lerp(finalColor, reflection.rgb, _ReflectionIntensity);
                finalColor += _FoamColor.rgb * foam * _FoamColor.a;

                // Specular (sun reflection on water)
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(finalN, H)), 256.0) * 0.2;
                finalColor += spec * mainLight.color;

                float alpha = lerp(_DeepColor.a, _ShallowColor.a, depthFactor) + fresnel * 0.3;
                alpha = saturate(alpha + foam * 0.5);

                return half4(finalColor, alpha);
            }
            ENDHLSL
        }
    }
}
