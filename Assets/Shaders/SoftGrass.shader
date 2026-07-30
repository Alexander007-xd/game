Shader "Anime/SoftGrass"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Grass Texture", 2D) = "white" {}
        _Color ("Base Color", Color) = (0.3, 0.65, 0.25, 1)
        _TopColor ("Top Color", Color) = (0.5, 0.85, 0.35, 1)
        _BottomColor ("Bottom Color", Color) = (0.2, 0.4, 0.15, 1)

        [Header(Wind)]
        _WindStrength ("Wind Strength", Range(0, 2)) = 0.5
        _WindSpeed ("Wind Speed", Range(0, 2)) = 1.0
        _WindFrequency ("Wind Frequency", Range(0, 5)) = 1.0

        [Header(Interaction)]
        _PlayerPosition ("Player Position", Vector) = (0, 0, 0, 0)
        _InteractionRadius ("Interaction Radius", Float) = 2.0
        _InteractionStrength ("Interaction Strength", Range(0, 2)) = 0.5

        [Header(Alpha)]
        _AlphaCutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
    }

    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" }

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
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 color : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _TopColor;
            float4 _BottomColor;
            float _WindStrength;
            float _WindSpeed;
            float _WindFrequency;
            float4 _PlayerPosition;
            float _InteractionRadius;
            float _InteractionStrength;
            float _AlphaCutoff;
            CBUFFER_END

            // Global wind values from WindController
            float4 _WindDirection;
            float _WindStrength_Global;
            float _WindSpeed_Global;

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 posOS = input.positionOS.xyz;
                float3 normalOS = input.normalOS;

                // Wind displacement (applied in object space)
                float windStrength = _WindStrength + _WindStrength_Global;
                float windSpeed = _WindSpeed + _WindSpeed_Global;

                // Wind uses vertex height for more movement at top
                float heightFactor = posOS.y;
                float windOffset = sin(_Time.y * windSpeed * _WindFrequency * 2.0 + posOS.x * _WindFrequency + posOS.z * _WindFrequency * 0.7) * windStrength * heightFactor;

                posOS.x += _WindDirection.x * windOffset * 0.3;
                posOS.z += _WindDirection.z * windOffset * 0.3;

                // Player interaction push
                float3 worldPos = TransformObjectToWorld(posOS);
                float distToPlayer = distance(worldPos, _PlayerPosition.xyz);
                float pushStrength = saturate(1.0 - distToPlayer / _InteractionRadius) * _InteractionStrength;
                float3 pushDir = normalize(worldPos - _PlayerPosition.xyz);
                posOS += TransformWorldToObjectDir(pushDir) * pushStrength * (1.0 + posOS.y);

                VertexPositionInputs positionInputs = GetVertexPositionInputs(posOS);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;

                VertexNormalInputs normalInputs = GetVertexNormalInputs(normalOS);
                output.normalWS = normalInputs.normalWS;

                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.color = input.color;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);

                // Alpha cutoff
                clip(texColor.a - _AlphaCutoff);

                // Color based on height and vertex color
                float heightBlend = input.uv.y;
                half3 grassColor = lerp(_BottomColor.rgb, _TopColor.rgb, heightBlend);
                grassColor *= _Color.rgb;

                // Simple lighting
                Light mainLight = GetMainLight();
                float3 N = normalize(input.normalWS);
                float3 L = mainLight.direction;
                float diffuse = saturate(dot(N, L)) * 0.5 + 0.5;
                grassColor *= diffuse * mainLight.color;

                // Ambient
                grassColor += unity_AmbientSky.rgb * 0.2;

                return half4(grassColor, 1.0);
            }
            ENDHLSL
        }

        // Shadow pass
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float _AlphaCutoff;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                clip(texColor.a - _AlphaCutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
