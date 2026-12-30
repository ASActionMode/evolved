#ifndef GRANNY3OSP_GROUND_FOG_NOISE_INCLUDED
#define GRANNY3OSP_GROUND_FOG_NOISE_INCLUDED

// 2D rotation helper around a given pivot point.
float2 RotateUV2D(float2 uv, float2 pivot, float angleRadians)
{
    float s = sin(angleRadians);
    float c = cos(angleRadians);
    float2 centered = uv - pivot;
    return float2(centered.x * c - centered.y * s, centered.x * s + centered.y * c) + pivot;
}

// Fast hash for smooth procedural cloud fallback/detail noise.
float FogHash21(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

// Bilinear smooth 2D value noise in [0, 1].
float FogValueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);

    float a = FogHash21(i);
    float b = FogHash21(i + float2(1.0, 0.0));
    float c = FogHash21(i + float2(0.0, 1.0));
    float d = FogHash21(i + float2(1.0, 1.0));

    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

// 3-octave FBM to enrich billowing wisps and hide plane tiling across large exterior areas.
float FogFBM(float2 p)
{
    float value = 0.0;
    float amp = 0.5;
    float2 shift = float2(37.2, 17.9);
    float2x2 rot = float2x2(0.80, 0.60, -0.60, 0.80);

    [unroll]
    for (int i = 0; i < 3; i++)
    {
        value += amp * FogValueNoise(p);
        p = mul(rot, p) * 2.03 + shift;
        amp *= 0.5;
    }
    return value;
}

// Evaluates animated two-layer domain-warped fog density matching yard & cellar mist.
half4 EvaluateGroundFogDensity(
    TEXTURE2D_PARAM(mainTex, samplerMainTex),
    TEXTURE2D_PARAM(distortTex, samplerDistortTex),
    float2 baseCoord,
    float2 secondaryCoord,
    float2 driftA,
    float2 driftB,
    float timeSeconds,
    half distortSpeed,
    half distortRotSpeed,
    half magnitude,
    half period,
    half waveOffset,
    half contrast)
{
    float2 distCoord = baseCoord * 1.15 + float2(timeSeconds * distortSpeed * 0.22, -timeSeconds * distortSpeed * 0.16);
    distCoord = RotateUV2D(distCoord, float2(0.5, 0.5), timeSeconds * distortRotSpeed * 0.25);

    half2 distSample = SAMPLE_TEXTURE2D(distortTex, samplerDistortTex, distCoord).rg * 2.0h - 1.0h;

    // Gentle sinusoidal wave curl added to texture distortion for continuous organic motion.
    float wavePhase = (baseCoord.x + baseCoord.y) * period + timeSeconds * (0.45 + distortSpeed * 0.8) + waveOffset;
    float2 curl = float2(sin(wavePhase), cos(wavePhase * 0.83)) * 0.035;
    float2 warp = (float2(distSample) * (magnitude * 0.045)) + curl;

    float2 uvA = baseCoord + driftA + warp;
    float2 uvB = secondaryCoord + driftB - warp * 0.65;

    half4 texA = SAMPLE_TEXTURE2D(mainTex, samplerMainTex, uvA);
    half4 texB = SAMPLE_TEXTURE2D(mainTex, samplerMainTex, uvB);

    // Combine sampled cloud layers with low-frequency FBM patch carving so fog forms
    // distinct, soft drifting patches with clear ground pockets in between.
    half texAvg = lerp(texA.r, texB.r, 0.45h);
    half texBillow = sqrt(saturate(texA.r * texB.r));
    half texMix = lerp(texAvg, texBillow, 0.35h);

    half patchField = (half)FogFBM(baseCoord * 1.15 + driftA * 0.45 + float2(timeSeconds * 0.015, -timeSeconds * 0.012));
    half patchMask = smoothstep(0.22h, 0.72h, lerp(patchField, texA.r, 0.35h));

    half procDetail = (half)FogFBM(uvA * 3.8 + float2(timeSeconds * 0.05, -timeSeconds * 0.035));
    half rawDensity = lerp(procDetail, texMix, 0.72h);

    // Shape wisps with clear troughs while keeping patches clearly visible and softly feathered.
    half shaped = saturate(pow(saturate(rawDensity), contrast));
    half wispMask = smoothstep(0.18h, 0.80h, shaped) * lerp(0.22h, 1.0h, patchMask);

    half3 texColor = lerp(texB.rgb, texA.rgb, 0.55h);
    return half4(texColor, wispMask);
}

// Computes soft scene-depth wall/ground intersection fade + camera near/far fade + grazing angle fade.
half ComputeGroundFogFade(
    float3 positionWS,
    half3 normalWS,
    half3 viewDirWS,
    float fragEyeDepth,
    float rawSceneDepth,
    float4 zBufferParams,
    half intersectionDistance,
    half nearFadeStart,
    half nearFadeEnd,
    half farFadeStart,
    half farFadeEnd)
{
    half depthFade = 1.0h;

    // Only apply scene intersection fade against actual geometry (skip sky/far clip plane).
    #if UNITY_REVERSED_Z
        bool hasSceneGeom = rawSceneDepth > 0.0001;
    #else
        bool hasSceneGeom = rawSceneDepth < 0.9999;
    #endif

    if (hasSceneGeom)
    {
        float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, zBufferParams);
        float diff = abs(sceneEyeDepth - fragEyeDepth);
        depthFade = smoothstep(0.0h, max(intersectionDistance, 0.05h), (half)diff);
    }

    half nearFade = smoothstep(nearFadeStart, max(nearFadeEnd, nearFadeStart + 0.05h), (half)fragEyeDepth);
    half farFade = 1.0h - smoothstep(farFadeStart, max(farFadeEnd, farFadeStart + 1.0h), (half)fragEyeDepth);

    // Softly attenuate razor-thin horizontal grazing angles while keeping eye-level ground mist full.
    half ndotv = abs(dot(normalize(normalWS), normalize(viewDirWS)));
    half angleFade = smoothstep(0.015h, 0.16h, ndotv);

    return depthFade * nearFade * farFade * angleFade;
}

#endif
