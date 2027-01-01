#ifndef GRANNY3OSP_NIGHTMARE_FOG_INCLUDED
#define GRANNY3OSP_NIGHTMARE_FOG_INCLUDED

// Builds a camera-facing vertical Y-billboard from a Unity Plane (-5..+5 local XZ).
float3 ComputeVerticalMistBillboardPos(
    float3 positionOS,
    float3 originWS,
    float3 axisRightWS,
    float3 axisForwardWS,
    float3 cameraPos)
{
    float scaleX = length(axisRightWS);
    float scaleY = length(axisForwardWS);

    float3 toCamXZ = cameraPos - originWS;
    toCamXZ.y = 0.0;
    float distXZ = length(toCamXZ);
    float3 viewForwardXZ = (distXZ > 0.0001) ? (toCamXZ / distXZ) : float3(0.0, 0.0, 1.0);
    float3 billboardRightWS = float3(viewForwardXZ.z, 0.0, -viewForwardXZ.x);

    return originWS
        + billboardRightWS * (positionOS.x * scaleX)
        + float3(0.0, 1.0, 0.0) * (positionOS.z * scaleY);
}

// Fast 2-sample vertical morning mist rising and drifting gently inside the curtain shader.
half2 EvaluateNightmareVerticalMist(
    TEXTURE2D_PARAM(noiseTex, samplerNoise),
    float2 curtainUV,
    float3 originWS,
    float timeSec,
    float2 tileScaleA,
    float2 tileScaleB,
    float4 driftSpeed,
    half coverage,
    half contrast)
{
    // Seed each of the 9 fog curtains uniquely by world origin XZ.
    float2 seed = originWS.xz * 0.037 + float2(originWS.y * 0.053, -originWS.y * 0.041);

    // Negative Y drift makes cloud wisps visibly rise upward along the vertical curtain.
    float2 uvA = curtainUV * tileScaleA + seed + float2(driftSpeed.x, -abs(driftSpeed.y)) * timeSec;
    float2 uvB = curtainUV * tileScaleB - seed * 1.35 + float2(driftSpeed.z, -abs(driftSpeed.w)) * timeSec;

    half texA = SAMPLE_TEXTURE2D(noiseTex, samplerNoise, uvA).r;
    half texB = SAMPLE_TEXTURE2D(noiseTex, samplerNoise, uvB).r;
    half mist = saturate(texA * 0.58h + texB * 0.42h);

    half shaped = smoothstep(coverage, 0.96h, mist);
    half density = pow(max(shaped, 0.0001h), contrast);

    return half2(density, mist);
}

half ComputeVerticalMistFade(
    float2 curtainUV,
    float eyeDepth,
    float rawSceneDepth,
    float4 zBufferParams,
    half softIntersectionDist,
    half nearFadeStart,
    half nearFadeEnd,
    half farFadeStart,
    half farFadeEnd)
{
    half hFade = smoothstep(0.0h, 0.28h, (half)curtainUV.x) * (1.0h - smoothstep(0.72h, 1.0h, (half)curtainUV.x));
    half vBottom = smoothstep(0.02h, 0.34h, (half)curtainUV.y);
    half vTop = 1.0h - smoothstep(0.62h, 1.0h, (half)curtainUV.y);
    half curtainMask = hFade * vBottom * vTop;

    half nearFade = smoothstep(nearFadeStart, max(nearFadeEnd, nearFadeStart + 0.01h), (half)eyeDepth);
    half farFade = 1.0h - smoothstep(farFadeStart, max(farFadeEnd, farFadeStart + 0.1h), (half)eyeDepth);
    half baseFade = curtainMask * nearFade * farFade;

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
