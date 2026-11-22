// Lit pixel-art sprite for 3D scenes (HD-2D look): lit by the URP main light and Forward+ point lights,
// receives and casts real shadows, alpha-clipped so it sorts by depth like any opaque mesh.
// Sprites are camera-facing billboards without mesh normals, so the shading normal is the camera axis and
// lighting wraps around it: a torch behind the character still lights it instead of leaving a black cutout.
Shader "OurLiberty/LitSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Cutoff ("Alpha cutoff", Range(0, 1)) = 0.5
        _WrapLighting ("Wrap lighting (0 = hard, 1 = lit from behind)", Range(0, 1)) = 1
        _FillLight ("Fill light (keeps characters readable in the dark)", Range(0, 1)) = 0.3
        _AmbientBoost ("Ambient boost", Range(0, 3)) = 1.2
        _FlashColor ("Flash color (hit flash, telegraph, highlight)", Color) = (1, 1, 1, 1)
        _FlashAmount ("Flash amount", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_MainTex);
        SAMPLER(sampler_MainTex);

        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _FlashColor;
            half _Cutoff;
            half _WrapLighting;
            half _AmbientBoost;
            half _FillLight;
            half _FlashAmount;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
        };

        half4 SampleSprite(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
            clip(color.a - _Cutoff);
            return color;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // shortcut: no _MAIN_LIGHT_SHADOWS_SCREEN variant, add it if the screen-space shadows feature is ever enabled
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half3 WrappedDiffuse(Light light, half3 normalWS)
            {
                half wrapped = saturate((dot(normalWS, light.direction) + _WrapLighting) / (1.0 + _WrapLighting));
                return light.color * (light.distanceAttenuation * light.shadowAttenuation * wrapped);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 albedo = SampleSprite(input.uv);
                // Third row of the view matrix: the world-space axis pointing from the scene to the camera.
                half3 normalWS = normalize(UNITY_MATRIX_V[2].xyz);

                // Shadow lookup nudged toward the light so the sprite does not shadow itself.
                Light mainLight = GetMainLight();
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS + mainLight.direction * 0.15);
                mainLight = GetMainLight(shadowCoord);

                half3 lighting = _FillLight + SampleSH(normalWS) * _AmbientBoost + WrappedDiffuse(mainLight, normalWS);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light light = GetAdditionalLight(lightIndex, input.positionWS);
                    lighting += WrappedDiffuse(light, normalWS);
                LIGHT_LOOP_END
                #endif

                half3 color = MixFog(albedo.rgb * lighting, input.fogFactor);
                color = lerp(color, _FlashColor.rgb, _FlashAmount);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                float3 lightDirectionWS = _LightDirection;
                #endif
                // No mesh normal: facing the light makes the normal bias zero, depth bias still applies.
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, lightDirectionWS, lightDirectionWS));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                SampleSprite(input.uv);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                SampleSprite(input.uv);
                return input.positionCS.z;
            }
            ENDHLSL
        }
    }
}
