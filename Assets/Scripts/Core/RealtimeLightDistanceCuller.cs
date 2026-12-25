using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Smoothly fades and disables distant runtime WindowLight / LightSubway proxies based on
/// active camera distance so only nearby interior lights consume GPU cluster & shader time.
/// </summary>
public class RealtimeLightDistanceCuller : MonoBehaviour
{
    public struct ManagedLightEntry
    {
        public Light Light;
        public Vector3 Position;
        public float TargetIntensity;
        public bool ActiveInHierarchy;
    }

    private static RealtimeLightDistanceCuller _instance;

    private readonly List<ManagedLightEntry> _entries = new List<ManagedLightEntry>(64);
    private Camera[] _camBuffer = new Camera[16];
    private float _cullDistance = 30f;
    private float _fadeDistance = 24f;
    private float _nextUpdateTime;
    private Vector3 _lastCamPos = new Vector3(99999f, 99999f, 99999f);
    private bool _active;

    public static void Configure(List<ManagedLightEntry> entries, bool enabled, float cullDistance)
    {
        if (!enabled || entries == null || entries.Count == 0)
        {
            if (_instance != null)
            {
                _instance._entries.Clear();
                _instance._active = false;
                _instance.enabled = false;
            }
            return;
        }

        if (_instance == null)
        {
            var go = new GameObject(nameof(RealtimeLightDistanceCuller));
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RealtimeLightDistanceCuller>();
        }

        _instance._entries.Clear();
        _instance._entries.AddRange(entries);
        _instance._cullDistance = Mathf.Max(16f, cullDistance);
        _instance._fadeDistance = Mathf.Max(10f, _instance._cullDistance - 6f);
        _instance._active = true;
        _instance._lastCamPos = new Vector3(99999f, 99999f, 99999f);
        _instance._nextUpdateTime = 0f;
        _instance.enabled = true;
        _instance.EvaluateNow(force: true);
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private void Update()
    {
        if (!_active || Time.unscaledTime < _nextUpdateTime)
            return;

        _nextUpdateTime = Time.unscaledTime + 0.2f;
        EvaluateNow(force: false);
    }

    private void EvaluateNow(bool force)
    {
        if (!TryGetActiveCameraPosition(out Vector3 camPos))
            return;

        if (!force && (camPos - _lastCamPos).sqrMagnitude < 0.25f)
            return;

        _lastCamPos = camPos;
        float cullSqr = _cullDistance * _cullDistance;
        float fadeSqr = _fadeDistance * _fadeDistance;
        float invFadeSpan = 1f / Mathf.Max(1f, _cullDistance - _fadeDistance);

        for (int i = 0; i < _entries.Count; i++)
        {
            ManagedLightEntry entry = _entries[i];
            if (entry.Light == null) continue;

            if (!entry.ActiveInHierarchy)
            {
                if (entry.Light.enabled) entry.Light.enabled = false;
                continue;
            }

            float sqrDist = (camPos - entry.Position).sqrMagnitude;
            if (sqrDist >= cullSqr)
            {
                if (entry.Light.enabled)
                    entry.Light.enabled = false;
            }
            else if (sqrDist <= fadeSqr)
            {
                if (!entry.Light.enabled)
                    entry.Light.enabled = true;
                entry.Light.intensity = entry.TargetIntensity;
            }
            else
            {
                float dist = Mathf.Sqrt(sqrDist);
                float t = Mathf.Clamp01((_cullDistance - dist) * invFadeSpan);
                if (!entry.Light.enabled)
                    entry.Light.enabled = true;
                entry.Light.intensity = entry.TargetIntensity * t;
            }
        }
    }

    private bool TryGetActiveCameraPosition(out Vector3 pos)
    {
        int count = Camera.allCamerasCount;
        if (count > _camBuffer.Length)
            _camBuffer = new Camera[count];

        int filled = Camera.GetAllCameras(_camBuffer);
        Camera bestCam = null;
        float bestDepth = float.MinValue;

        for (int i = 0; i < filled; i++)
        {
            Camera c = _camBuffer[i];
            if (c != null && c.isActiveAndEnabled && c.targetTexture == null && c.depth >= bestDepth)
            {
                bestDepth = c.depth;
                bestCam = c;
            }
        }

        if (bestCam == null)
            bestCam = Camera.main;

        if (bestCam != null)
        {
            pos = bestCam.transform.position;
            return true;
        }

        pos = Vector3.zero;
        return false;
    }
}

