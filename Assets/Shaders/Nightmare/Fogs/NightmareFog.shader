Shader "Granny3OSP/NightmareFog"
{
    Properties
    {
        [Header(Textures)]
        [MainTexture] _NoiseTex ("Vertical Mist Texture", 2D) = "white" {}

        [Header(Morning Red Mist Palette)]
        [MainColor] _Color ("Mist Highlight Color", Color) = (0.56, 0.15, 0.15, 1)
        _Tint ("Mist Shadow Tint", Color) = (0.32, 0.075, 0.075, 1)
        _Opacity ("Overall Opacity", Range(0, 1)) = 0.26
        _Coverage ("Open Patch Threshold", Range(0, 0.8)) = 0.26
        _Contrast ("Wisp Contrast", Range(0.3, 2.5)) = 1.05

        [Header(Vertical Curtain Tiling and Rise)]
        _TileScaleA ("Primary Curtain Tiling (XY)", Vector) = (1.15, 0.85, 0, 0)
        _TileScaleB ("Secondary Curtain Tiling (XY)", Vector) = (1.85, 1.35, 0, 0)
        _DriftSpeed ("Drift X and Rise Y (XY Primary, ZW Secondary)", Vector) = (0.014, 0.022, -0.010, 0.032)

        [Header(Soft Depth and Distance Fading)]
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull Mode", Float) = 0
        _SoftIntersectionDist ("Soft Geometry Intersection", Range(0.05, 8)) = 2.0
        _NearFadeStart ("Near Fade Start", Range(0, 8)) = 2.2
        _NearFadeEnd ("Near Fade End", Range(0.5, 15)) = 6.0
        _FarFadeStart ("Far Fade Start", Range(5, 80)) = 38.0
        _FarFadeEnd ("Far Fade End", Range(10, 120)) = 78.0
        _SceneFogInfluence ("URP Scene Fog Influence", Range(0, 1)) = 0.30
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }
        LOD 150

        Pass
        {
            Name "NightmareVerticalFogForward"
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
                half4 _Tint;
                half _Opacity;
                half _Coverage;
                half _Contrast;
                float4 _TileScaleA;
                float4 _TileScaleB;
                float4 _DriftSpeed;
                half _SoftIntersectionDist;
                half _NearFadeStart;
                half _NearFadeEnd;
                half _FarFadeStart;
                half _FarFadeEnd;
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
                float2 curtainUV : TEXCOORD0;
                float3 originWS : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 originWS = TransformObjectToWorld(float3(0.0, 0.0, 0.0));
                float3 axisRightWS = TransformObjectToWorld(float3(1.0, 0.0, 0.0)) - originWS;
                float3 axisForwardWS = TransformObjectToWorld(float3(0.0, 0.0, 1.0)) - originWS;

                float3 worldPos = ComputeVerticalMistBillboardPos(
                    input.positionOS.xyz,
                    originWS,
                    axisRightWS,
                    axisForwardWS,
                    _WorldSpaceCameraPos);

                output.originWS = originWS;
                output.curtainUV = input.positionOS.xz * 0.1 + 0.5;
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

                half2 mistData = EvaluateNightmareVerticalMist(
                    TEXTURE2D_ARGS(_NoiseTex, sampler_NoiseTex),
                    input.curtainUV,
                    input.originWS,
                    _Time.y,
                    _TileScaleA.xy,
                    _TileScaleB.xy,
                    _DriftSpeed,
                    _Coverage,
                    _Contrast);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                float rawDepth = SampleSceneDepth(screenUV);
                half fade = ComputeVerticalMistFade(
                    input.curtainUV,
                    input.eyeDepth,
                    rawDepth,
                    _ZBufferParams,
                    _SoftIntersectionDist,
                    _NearFadeStart,
                    _NearFadeEnd,
                    _FarFadeStart,
                    _FarFadeEnd);

                half3 fogCol = lerp(_Tint.rgb, _Color.rgb, mistData.y);
                half alpha = saturate(mistData.x * _Opacity * _Color.a * fade);

                if (_SceneFogInfluence > 0.001h)
                {
                    half3 fogged = MixFog(fogCol, input.fogFactor);
                    fogCol = lerp(fogCol, fogged, _SceneFogInfluence);
                }

                return half4(fogCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
