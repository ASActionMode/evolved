using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Throttles auxiliary security/CCTV RenderTexture cameras (e.g. CameraViewGate/Facility/Submarine)
/// by disabling continuous per-frame rendering and rendering them staggered at ~10 Hz.
/// </summary>
public class SecurityCameraThrottler : MonoBehaviour
{
    private const float RenderIntervalSeconds = 0.1f;

    private static SecurityCameraThrottler _instance;

    private readonly List<Camera> _cameras = new List<Camera>(4);
    private readonly List<float> _nextRenderTimes = new List<float>(4);
    private int _roundRobinIndex;

    public static void RegisterCameras(IList<Camera> securityCameras)
    {
        if (securityCameras == null || securityCameras.Count == 0)
            return;

        if (_instance == null)
        {
            var go = new GameObject(nameof(SecurityCameraThrottler));
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SecurityCameraThrottler>();
        }

        _instance.SetCameras(securityCameras);
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private void SetCameras(IList<Camera> securityCameras)
    {
        _cameras.Clear();
        _nextRenderTimes.Clear();
        _roundRobinIndex = 0;

        float now = Time.unscaledTime;
        float stagger = RenderIntervalSeconds / Mathf.Max(1, securityCameras.Count);
        for (int i = 0; i < securityCameras.Count; i++)
        {
            Camera cam = securityCameras[i];
            if (cam == null) continue;
            cam.enabled = false;
            _cameras.Add(cam);
            _nextRenderTimes.Add(now + i * stagger);
        }
    }

    private void LateUpdate()
    {
        int count = _cameras.Count;
        if (count == 0) return;

        float now = Time.unscaledTime;
        // Render at most one security camera per frame in round-robin to spread GPU work evenly.
        for (int step = 0; step < count; step++)
        {
            int idx = (_roundRobinIndex + step) % count;
            Camera cam = _cameras[idx];
            if (cam == null) continue;
            if (!cam.gameObject.activeInHierarchy || cam.targetTexture == null) continue;

            if (now >= _nextRenderTimes[idx])
            {
                _nextRenderTimes[idx] = now + RenderIntervalSeconds;
                _roundRobinIndex = (idx + 1) % count;
                cam.Render();
                break;
            }
        }
    }
}

