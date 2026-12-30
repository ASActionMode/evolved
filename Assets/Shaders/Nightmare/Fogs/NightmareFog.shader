Shader "Granny3OSP/NightmareFog"
{
    Properties
    {
        [Header(Textures)]
        [MainTexture] _NoiseTex ("Swirling Cloud Texture", 2D) = "white" {}

        [Header(Crimson and Shadow Palette)]
        [MainColor] _Color ("Primary Tint", Color) = (1, 1, 1, 1)
        _HighlightColor ("Crimson Highlight Color", Color) = (0.66, 0.018, 0.018, 1)
        _MidColor ("Deep Blood Midtone", Color) = (0.36, 0.008, 0.008, 1)
        _ShadowColor ("Soot Shadow Color", Color) = (0.055, 0.002, 0.003, 1)
        _HorizonTint ("Horizon Crimson Glow", Color) = (0.68, 0.018, 0.015, 1)
        _HorizonGlowStrength ("Horizon Glow Strength", Range(0, 1.5)) = 0.78

        [Header(Volumetric Density and Transparency)]
        _Opacity ("Overall Opacity", Range(0, 1.5)) = 0.82
        _CloudCoverage ("Cloud Coverage Threshold", Range(0, 0.8)) = 0.24
        _DensityContrast ("Cloud Contrast", Range(0.3, 3)) = 1.15
        _SelfShadowStrength ("Self Shadow Depth", Range(0, 1.5)) = 0.78

        [Header(Internal Shader Drift and Swirl)]
        _HorizonFlatten ("Horizon Curvature Flatten", Range(0.05, 1.2)) = 0.26
        _CloudScale ("Cloud Pattern Scale", Float) = 1.45
        _DriftSpeed ("Cloud Drift (XY Primary, ZW Secondary)", Vector) = (0.022, 0.014, -0.016, 0.019)
        _SwirlSpeed ("Internal Swirl Speed", Range(0, 2)) = 0.20
        _SwirlStrength ("Internal Swirl Distortion", Range(0, 1)) = 0.26

        [Header(Dome Bounds and Soft Fading)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 1
        _MaxCameraDistance ("Max Camera Distance Clamp", Float) = 76.0
        _MinWorldY ("Air Floor Fade Height Y", Float) = -20.0
        _FloorFadeRange ("Air Floor Fade Softness", Range(0.5, 25)) = 5.0
        _SoftIntersectionDist ("Soft Scene Intersection", Range(0.1, 15)) = 4.0
        _SceneFogInfluence ("URP Scene Fog Influence", Range(0, 1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent-30"
            "IgnoreProjector" = "True"
        }
        LOD 200

        Pass
        {
            Name "NightmareVolumetricFogForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/Shaders/Nightmare/Fogs/NightmareFog.hlsl"

            TEXTURE2D(_NoiseTex);
            SAMPLER(sampler_NoiseTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _NoiseTex_ST;
                half4 _Color;
                half4 _HighlightColor;
                half4 _MidColor;
                half4 _ShadowColor;
                half4 _HorizonTint;
                half _HorizonGlowStrength;
                half _Opacity;
                half _CloudCoverage;
                half _DensityContrast;
                half _SelfShadowStrength;
                float _HorizonFlatten;
                float _CloudScale;
                float4 _DriftSpeed;
                float _SwirlSpeed;
                float _SwirlStrength;
                float _MaxCameraDistance;
                float _MinWorldY;
                float _FloorFadeRange;
                half _SoftIntersectionDist;
                half _SceneFogInfluence;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float eyeDepth : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 worldPos = TransformObjectToWorld(input.positionOS.xyz);
                worldPos = ClampNightmareDomePosition(worldPos, _WorldSpaceCameraPos, _MaxCameraDistance);

                output.positionWS = worldPos;
                output.positionHCS = TransformWorldToHClip(worldPos);

                float3 viewPos = TransformWorldToView(worldPos);
                output.eyeDepth = -viewPos.z;
                output.fogFactor = ComputeFogFactor(output.positionHCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float3 viewDirWS = normalize(input.positionWS - _WorldSpaceCameraPos);

                half4 skyCloud = EvaluateVolumetricNightmareSky(
                    TEXTURE2D_ARGS(_NoiseTex, sampler_NoiseTex),
                    viewDirWS,
                    _Time.y,
                    _HorizonFlatten,
                    _CloudScale,
                    _DriftSpeed,
                    _SwirlSpeed,
                    _SwirlStrength,
                    _CloudCoverage,
                    _DensityContrast,
                    _SelfShadowStrength,
                    _HighlightColor.rgb,
                    _MidColor.rgb,
                    _ShadowColor.rgb,
                    _HorizonTint.rgb,
                    _HorizonGlowStrength,
                    _Opacity);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                float rawDepth = SampleSceneDepth(screenUV);
                half fade = ComputeNightmareDomeFade(
                    input.positionWS.y,
                    _MinWorldY,
                    _FloorFadeRange,
                    viewDirWS,
                    input.eyeDepth,
                    rawDepth,
                    _ZBufferParams,
                    _SoftIntersectionDist);

                half3 col = skyCloud.rgb * _Color.rgb;
                half alpha = saturate(skyCloud.a * _Color.a * fade);

                if (_SceneFogInfluence > 0.001h)
                {
                    half3 fogged = MixFog(col, input.fogFactor);
                    col = lerp(col, fogged, _SceneFogInfluence);
                }

                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
