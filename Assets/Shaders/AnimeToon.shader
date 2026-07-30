Shader "Anime/ToonCharacter"
{
    Properties
    {
        [Header(Base)]
        _MainTex ("Main Texture", 2D) = "white" {}
        _Color ("Base Color", Color) = (1, 1, 1, 1)

        [Header(Toon Lighting)]
        _RampTex ("Lighting Ramp", 2D) = "white" {}
        _ShadowThreshold ("Shadow Threshold", Range(0, 1)) = 0.5
        _ShadowSmoothness ("Shadow Smoothness", Range(0.001, 0.5)) = 0.1
        _ShadowIntensity ("Shadow Intensity", Range(0, 1)) = 0.5

        [Header(Rim Light)]
        _RimColor ("Rim Color", Color) = (0.8, 0.9, 1, 1)
        _RimPower ("Rim Power", Range(0, 10)) = 3.0
        _RimIntensity ("Rim Intensity", Range(0, 5)) = 1.0

        [Header(Specular)]
        _SpecularColor ("Specular Color", Color) = (1, 1, 1, 1)
        _SpecularSize ("Specular Size", Range(0, 1)) = 0.3
        _SpecularIntensity ("Specular Intensity", Range(0, 5)) = 1.0

        [Header(Outline)]
        _OutlineColor ("Outline Color", Color) = (0.1, 0.1, 0.1, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.05)) = 0.01
        _OutlineEnabled ("Outline Enabled", Float) = 1.0

        [Header(Emissive)]
        _EmissionMap ("Emission Map", 2D) = "black" {}
        _EmissionColor ("Emission Color", Color) = (0, 0, 0, 0)
        _EmissionIntensity ("Emission Intensity", Float) = 1.0

        [Header(Animation)]
        _SwayFrequency ("Sway Frequency", Float) = 0
        _SwayAmplitude ("Sway Amplitude", Float) = 0

        [Header(Highlight)]
        _Highlight ("Highlight", Range(0, 1)) = 0
        _HighlightColor ("Highlight Color", Color) = (0.4, 0.8, 1, 0.3)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        // Main pass (character)
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float3 viewDirWS : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_RampTex);
            SAMPLER(sampler_RampTex);
            TEXTURE2D(_EmissionMap);
            SAMPLER(sampler_EmissionMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _RimColor;
            float4 _SpecularColor;
            float4 _OutlineColor;
            float4 _EmissionColor;
            float4 _HighlightColor;
            float _ShadowThreshold;
            float _ShadowSmoothness;
            float _ShadowIntensity;
            float _RimPower;
            float _RimIntensity;
            float _SpecularSize;
            float _SpecularIntensity;
            float _OutlineWidth;
            float _OutlineEnabled;
            float _EmissionIntensity;
            float _SwayFrequency;
            float _SwayAmplitude;
            float _Highlight;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                // Wind/Sway animation
                float3 positionOS = input.positionOS.xyz;
                #ifdef _SWAY_ON
                float swayAmount = sin(_SwayFrequency * _Time.y + positionOS.y * 2.0) * _SwayAmplitude;
                positionOS.x += swayAmount * (positionOS.y > 0.5 ? 1 : 0);
                #endif

                VertexPositionInputs positionInputs = GetVertexPositionInputs(positionOS);
                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;

                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);
                output.normalWS = normalInputs.normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(output.positionWS);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                // Albedo
                half4 albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * _Color;

                // Normalize vectors
                float3 N = normalize(input.normalWS);
                float3 V = normalize(input.viewDirWS);

                // Main light
                Light mainLight = GetMainLight();
                float3 L = mainLight.direction;
                float NdotL = dot(N, L) * 0.5 + 0.5;

                // Toon ramp lighting
                float rampPos = saturate((NdotL - _ShadowThreshold + _ShadowSmoothness) / (2 * _ShadowSmoothness));
                float toonLight = 1.0 - (1.0 - rampPos) * _ShadowIntensity;

                // Sample ramp texture for softer falloff
                half ramp = SAMPLE_TEXTURE2D(_RampTex, sampler_RampTex, float2(toonLight, 0.5)).r;

                // Shadow attenuation
                float shadow = mainLight.shadowAttenuation;
                float finalLight = ramp * lerp(1, shadow, _ShadowIntensity);

                // Specular (blinn-phong simplified)
                float3 H = normalize(L + V);
                float NdotH = dot(N, H);
                float spec = pow(max(NdotH, 0), _SpecularSize * 128.0);
                float3 specular = _SpecularColor.rgb * spec * _SpecularIntensity * finalLight;

                // Rim light
                float rim = 1.0 - saturate(dot(V, N));
                rim = pow(rim, _RimPower);
                float3 rimLight = _RimColor.rgb * rim * _RimIntensity * finalLight;

                // Combine lighting
                float3 ambient = unity_AmbientSky.rgb * 0.3;
                float3 diffuse = albedo.rgb * (finalLight * mainLight.color + ambient);
                float3 final = diffuse + specular + rimLight;

                // Emission
                half4 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, input.uv);
                final += emission.rgb * _EmissionColor.rgb * _EmissionIntensity;

                // Highlight (for interactable objects)
                #ifdef _HIGHLIGHT_ON
                final = lerp(final, _HighlightColor.rgb, _Highlight * _HighlightColor.a);
                #endif

                return half4(final, albedo.a);
            }
            ENDHLSL
        }

        // Outline pass
        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
            float4 _OutlineColor;
            float _OutlineWidth;
            float _OutlineEnabled;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;

                float3 normalOS = input.normalOS;
                float3 outlineOffset = normalOS * _OutlineWidth * _OutlineEnabled;
                float3 positionOS = input.positionOS.xyz + outlineOffset;

                output.positionCS = TransformObjectToHClip(positionOS);

                // Fix for perspective distortion
                float3 normalVS = TransformWorldToViewNormal(TransformObjectToWorldNormal(normalOS));
                output.positionCS.xy += normalVS.xy * _OutlineWidth * output.positionCS.w * 0.01;

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return _OutlineColor;
            }
            ENDHLSL
        }
    }

    CustomEditor "UnityEditor.Rendering.Universal.ShaderGUI.ToonShaderGUI"
}
