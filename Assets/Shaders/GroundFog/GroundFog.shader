Shader "Granny3OSP/GroundFog"
{
    Properties
    {
        [Header(Textures)]
        [MainTexture] _MainTex ("Cloud Texture", 2D) = "white" {}
        _DistortTex ("Distortion Noise Texture", 2D) = "white" {}

        [Header(Appearance)]
        [MainColor] _Color ("Highlight Color", Color) = (0.78, 0.82, 0.86, 1)
        _Tint ("Shadow / Base Tint", Color) = (0.58, 0.62, 0.68, 1)
        _Opacity ("Overall Opacity", Range(0, 2)) = 0.42
        _Alpha ("Density Bias", Range(-1, 1)) = 0.02
        _Contrast ("Wisp Contrast", Range(0.25, 3)) = 1.25
        [Toggle] _Invert ("Invert Cloud Texture", Float) = 0

        [Header(World Mapping and Animation)]
        [Toggle] _UseWorldSpace ("Use World XZ Coordinates", Float) = 1
        _WorldScale ("Primary World Scale", Float) = 0.042
        _SecondaryScale ("Secondary Layer Scale", Float) = 0.068
        _SpeedX ("Primary Drift X", Range(-0.5, 0.5)) = 0.022
        _SpeedY ("Primary Drift Y", Range(-0.5, 0.5)) = 0.014
        _Speed2X ("Secondary Drift X", Range(-0.5, 0.5)) = -0.015
        _Speed2Y ("Secondary Drift Y", Range(-0.5, 0.5)) = 0.019
        _DistortSpeed ("Distort Speed", Range(0, 2)) = 0.18
        _DistortRotationSpeed ("Distort Rotation Speed", Range(-2, 2)) = 0.25
        _Magnitude ("Distortion Magnitude", Range(0, 10)) = 2.4
        _Period ("Wave Period", Float) = 2.5
        _Offset ("Wave Offset", Float) = 0.0
        _VertexWaveAmp ("Vertex Wave Amplitude", Range(0, 0.5)) = 0.035
        _VertexWaveSpeed ("Vertex Wave Speed", Range(0, 3)) = 0.65

        [Header(Soft Depth and Camera Fading)]
        _IntersectionThresholdMax ("Soft Intersection Distance", Range(0.05, 4)) = 0.65
        _NearFade ("Camera Near Fade End", Range(0.2, 12)) = 1.9
        _NearFadeStart ("Camera Near Fade Start", Range(0, 3)) = 0.25
        _FogDistance ("Far Fade Distance Multiplier", Range(0.1, 3)) = 1.0
        _FarFadeStart ("Far Fade Start", Range(5, 100)) = 24.0
        _FarFadeEnd ("Far Fade End", Range(10, 160)) = 68.0

        [HideInInspector] _WindPhase ("Wind Phase (Driven by C#)", Vector) = (0, 0, 0, 0)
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
        LOD 200

        Pass
        {
            Name "GroundFogForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Assets/Shaders/GroundFog/GroundFogNoise.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_DistortTex);
            SAMPLER(sampler_DistortTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _DistortTex_ST;
                half4 _Color;
                half4 _Tint;
                half _Opacity;
                half _Alpha;
                half _Contrast;
                half _Invert;
                half _UseWorldSpace;
                float _WorldScale;
                float _SecondaryScale;
                half _SpeedX;
                half _SpeedY;
                half _Speed2X;
                half _Speed2Y;
                half _DistortSpeed;
                half _DistortRotationSpeed;
                half _Magnitude;
                half _Period;
                half _Offset;
                half _VertexWaveAmp;
                half _VertexWaveSpeed;
                half _IntersectionThresholdMax;
                half _NearFade;
                half _NearFadeStart;
                half _FogDistance;
                half _FarFadeStart;
                half _FarFadeEnd;
                float4 _WindPhase;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float eyeDepth : TEXCOORD3;
                float fogFactor : TEXCOORD4;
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

                // Gentle multi-frequency vertical undulation so fog blankets visibly breathe and roll.
                float waveT = _Time.y * _VertexWaveSpeed;
                float ripple = sin(worldPos.x * 0.43 + waveT) * cos(worldPos.z * 0.39 - waveT * 0.82);
                worldPos.y += ripple * _VertexWaveAmp;

                output.positionWS = worldPos;
                output.positionHCS = TransformWorldToHClip(worldPos);
                output.normalWS = (half3)TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);

                float3 viewPos = TransformWorldToView(worldPos);
                output.eyeDepth = -viewPos.z;
                output.fogFactor = ComputeFogFactor(output.positionHCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float t = _Time.y;
                float2 baseCoord = _UseWorldSpace > 0.5h
                    ? (input.positionWS.xz * _WorldScale)
                    : input.uv;
                float2 secCoord = _UseWorldSpace > 0.5h
                    ? (input.positionWS.xz * _SecondaryScale + float2(0.37, 0.71))
                    : (input.uv * 1.45 + float2(0.37, 0.71));

                float2 driftA = float2(_SpeedX, _SpeedY) * t + _WindPhase.xy;
                float2 driftB = float2(_Speed2X, _Speed2Y) * t + _WindPhase.zw;

                half4 densityData = EvaluateGroundFogDensity(
                    TEXTURE2D_ARGS(_MainTex, sampler_MainTex),
                    TEXTURE2D_ARGS(_DistortTex, sampler_DistortTex),
                    baseCoord,
                    secCoord,
                    driftA,
                    driftB,
                    t,
                    _DistortSpeed,
                    _DistortRotationSpeed,
                    _Magnitude,
                    _Period,
                    _Offset,
                    _Contrast);

                if (_Invert > 0.5h)
                {
                    densityData.rgb = 1.0h - densityData.rgb;
                    densityData.a = 1.0h - densityData.a;
                }

                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                float rawDepth = SampleSceneDepth(screenUV);
                half3 viewDirWS = (half3)GetWorldSpaceNormalizeViewDir(input.positionWS);

                half farStart = _FarFadeStart * max(_FogDistance, 0.1h);
                half farEnd = _FarFadeEnd * max(_FogDistance, 0.1h);

                half fade = ComputeGroundFogFade(
                    input.positionWS,
                    input.normalWS,
                    viewDirWS,
                    input.eyeDepth,
                    rawDepth,
                    _ZBufferParams,
                    _IntersectionThresholdMax,
                    _NearFadeStart,
                    _NearFade,
                    farStart,
                    farEnd);

                // Apply bias proportionally inside wisps so clear ground patches remain 100% transparent.
                half patchPresence = smoothstep(0.02h, 0.25h, densityData.a);
                half density = saturate(densityData.a + _Alpha * 0.25h * patchPresence);
                half alpha = saturate(density * _Opacity * fade);

                half3 fogCol = lerp(_Tint.rgb, _Color.rgb * densityData.rgb, saturate(densityData.a * 1.15h));
                fogCol = MixFog(fogCol, input.fogFactor);
                return half4(fogCol, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
