#ifndef GRANNY3OSP_NIGHTMARE_FOG_INCLUDED
#define GRANNY3OSP_NIGHTMARE_FOG_INCLUDED

float NightmareHash21(float2 p)
{
    p = frac(p * float2(127.1, 311.7));
    p += dot(p, p + 34.23);
    return frac(p.x * p.y);
}

float NightmareNoise2D(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    float2 u = f * f * (3.0 - 2.0 * f);

    float a = NightmareHash21(i);
    float b = NightmareHash21(i + float2(1.0, 0.0));
    float c = NightmareHash21(i + float2(0.0, 1.0));
    float d = NightmareHash21(i + float2(1.0, 1.0));

    return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
}

float NightmareFbm4(float2 p)
{
    float sum = 0.0;
    float amp = 0.52;

    [unroll]
    for (int i = 0; i < 4; ++i)
    {
        sum += amp * NightmareNoise2D(p);
        p = float2(p.x * 1.64 - p.y * 1.16, p.x * 1.16 + p.y * 1.64) + float2(7.3, 13.7);
        amp *= 0.5;
    }

    return sum;
}

// Clamps dome vertices inside camera far clip so distant walls never slice the sky sphere.
float3 ClampNightmareDomePosition(float3 worldPos, float3 cameraPos, float maxCameraDistance)
{
    float3 offset = worldPos - cameraPos;
    float dist = length(offset);
    if (dist > maxCameraDistance && dist > 0.0001)
    {
        worldPos = cameraPos + (offset / dist) * maxCameraDistance;
    }
    return worldPos;
}

// Raymarches multi-slice volumetric clouds along view ray direction without physical motion.
half4 EvaluateVolumetricNightmareSky(
    TEXTURE2D_PARAM(noiseTex, samplerNoise),
    float3 viewDirWS,
    float timeSec,
    float horizonFlatten,
    float cloudScale,
    float4 driftSpeed,
    float swirlSpeed,
    float swirlStrength,
    half cloudCoverage,
    half densityContrast,
    half selfShadowStrength,
    half3 highlightColor,
    half3 midColor,
    half3 shadowColor,
    half3 horizonTint,
    half horizonGlowStrength,
    half overallOpacity)
{
    float up = max(viewDirWS.y, 0.0);
    float2 skyBaseUV = viewDirWS.xz / (up + max(horizonFlatten, 0.05));

    float2 flowA = driftSpeed.xy * timeSec;
    float2 flowB = driftSpeed.zw * timeSec;
    float warpT = timeSec * swirlSpeed;

    half3 accumColor = half3(0.0h, 0.0h, 0.0h);
    half accumAlpha = 0.0h;
    half transmittance = 1.0h;

    const int SLICE_COUNT = 5;
    [unroll]
    for (int i = 0; i < SLICE_COUNT; ++i)
    {
        float sliceFrac = (float)i / (float)(SLICE_COUNT - 1);
        float sliceScale = cloudScale * (1.0 + sliceFrac * 0.42);
        float2 sliceShift = float2(i * 0.37, i * -0.29);

        float2 p = skyBaseUV * sliceScale + flowA * (1.0 + sliceFrac * 0.35) + sliceShift;

        float2 warp = float2(
            NightmareFbm4(p * 1.15 + float2(warpT * 0.28, -warpT * 0.21)) - 0.5,
            NightmareFbm4(p * 1.15 + float2(-warpT * 0.23, warpT * 0.31) + float2(4.7, 8.9)) - 0.5);
        p += warp * swirlStrength;

        half texN = SAMPLE_TEXTURE2D(noiseTex, samplerNoise, p * 0.55 + flowB * 0.5).r;
        half procN = (half)NightmareFbm4(p * 1.35);
        half rawCloud = saturate(texN * 0.42h + procN * 0.68h);

        // Directional self-shadowing sample offset toward the upper-dark zenith so cloud bellies brood.
        half shadowSample = (half)NightmareFbm4(p * 1.35 + float2(0.18, 0.22));
        half lightMask = saturate((rawCloud - shadowSample * selfShadowStrength) * 1.55h + (1.0h - sliceFrac) * 0.32h);

        half sliceDensity = smoothstep(cloudCoverage, 0.96h, rawCloud);
        sliceDensity = saturate(pow(max(sliceDensity, 0.0001h), densityContrast));

        // Slightly soften near horizon so glowing lower crimson mist stays seamless above walls.
        half sliceAlpha = sliceDensity * lerp(0.28h, 0.44h, (half)(1.0 - sliceFrac));

        half3 sliceLit = lerp(shadowColor, midColor, smoothstep(0.08h, 0.52h, lightMask));
        sliceLit = lerp(sliceLit, highlightColor, smoothstep(0.42h, 0.92h, lightMask));

        accumColor += transmittance * sliceLit * sliceAlpha;
        accumAlpha += transmittance * sliceAlpha;
        transmittance *= (1.0h - sliceAlpha);
    }

    half3 finalCol = (accumAlpha > 0.001h) ? (accumColor / accumAlpha) : midColor;

    // Add deep blood-crimson atmospheric horizon glow just above the brick walls and roofline.
    half horizonBand = pow(1.0h - saturate((half)up * 2.4h), 1.75h);
    finalCol = lerp(finalCol, horizonTint, saturate(horizonBand * horizonGlowStrength));

    // Blend smooth horizon mist alpha with upper volumetric cloud alpha while remaining translucent.
    half finalAlpha = saturate(max(accumAlpha, horizonBand * 0.72h) * overallOpacity);
    return half4(finalCol, finalAlpha);
}

half ComputeNightmareDomeFade(
    float worldPosY,
    float minWorldY,
    float floorFadeRange,
    float3 viewDirWS,
    float eyeDepth,
    float rawSceneDepth,
    float4 zBufferParams,
    half softIntersectionDist)
{
    half airFloorFade = (half)saturate((worldPosY - minWorldY) / max(floorFadeRange, 0.01));
    half belowHorizonFade = smoothstep(-0.14h, 0.03h, (half)viewDirWS.y);
    half baseFade = airFloorFade * belowHorizonFade;

    if (abs(rawSceneDepth - UNITY_RAW_FAR_CLIP_VALUE) < 1e-6)
    {
        return baseFade;
    }

    float sceneEyeDepth = LinearEyeDepth(rawSceneDepth, zBufferParams);
    half depthDelta = (half)(sceneEyeDepth - eyeDepth);
    half softFade = saturate(depthDelta / max(softIntersectionDist, 0.01h));

    return baseFade * softFade;
}

#endif
