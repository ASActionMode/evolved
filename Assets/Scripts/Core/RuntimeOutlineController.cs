using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Granny3OSP.Core
{
    /// <summary>
    /// Applies stencil outlines to pickable world items based on <see cref="GameSettingsKeys.Outlines"/> (0 = off, 1..10).
    /// </summary>
    public class RuntimeOutlineController : MonoBehaviour
    {
        private const string MaskMaterialPath = "materials/OutlineMask";
        private const string FillMaterialPath = "materials/OutlineFill";
        private const float RefreshInterval = 0.65f;

        private static readonly int OutlineWidthProp = Shader.PropertyToID("_OutlineWidth");
        private static readonly int OutlineColorProp = Shader.PropertyToID("_OutlineColor");
        private static readonly int ZTestProp = Shader.PropertyToID("_ZTest");

        private readonly Dictionary<Renderer, Material[]> _originalMaterials = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<MeshFilter, Mesh> _originalMeshes = new Dictionary<MeshFilter, Mesh>();
        private readonly Dictionary<Mesh, Mesh> _runtimeSmoothMeshes = new Dictionary<Mesh, Mesh>();
        private readonly List<Renderer> _tempRemoval = new List<Renderer>();
        private readonly HashSet<Transform> _excludedRoots = new HashSet<Transform>();

        private Material _maskMat;
        private Material _fillMat;
        private PickRay _pickRay;
        private int _lastOutlineLevel = -1;
        private float _nextRefreshTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreateOnSceneLoad()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryAttachToCurrentScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryAttachToCurrentScene();
        }

        private static void TryAttachToCurrentScene()
        {
            if (UnityEngine.Object.FindFirstObjectByType<PickRay>() == null) return;
            if (UnityEngine.Object.FindFirstObjectByType<RuntimeOutlineController>() != null) return;

            var go = new GameObject(nameof(RuntimeOutlineController));
            go.AddComponent<RuntimeOutlineController>();
        }

        private void Awake()
        {
            var baseMask = Resources.Load<Material>(MaskMaterialPath);
            var baseFill = Resources.Load<Material>(FillMaterialPath);
            if (baseMask != null && baseFill != null)
            {
                _maskMat = new Material(baseMask);
                _fillMat = new Material(baseFill);
                _maskMat.SetFloat(ZTestProp, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                _fillMat.SetFloat(ZTestProp, (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                _fillMat.SetColor(OutlineColorProp, new Color(1f, 0.96f, 0.72f, 1f));
            }
        }

        private void Start()
        {
            CollectExcludedRoots();
            ApplyOutlineSetting(force: true);
        }

        private void Update()
        {
            if (Time.unscaledTime < _nextRefreshTime) return;
            _nextRefreshTime = Time.unscaledTime + RefreshInterval;
            ApplyOutlineSetting(force: false);
        }

        private void OnDisable()
        {
            ClearAllOutlines();
        }

        private void OnDestroy()
        {
            ClearAllOutlines();
            foreach (var kvp in _runtimeSmoothMeshes)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _runtimeSmoothMeshes.Clear();
            if (_maskMat != null) Destroy(_maskMat);
            if (_fillMat != null) Destroy(_fillMat);
        }

        private void CollectExcludedRoots()
        {
            _excludedRoots.Clear();
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _excludedRoots.Add(player.transform);

            var handHold = UnityEngine.Object.FindFirstObjectByType<FollowHand>();
            if (handHold != null) _excludedRoots.Add(handHold.transform);

            var inv = UnityEngine.Object.FindFirstObjectByType<Inventory>();
            if (inv != null) _excludedRoots.Add(inv.transform);

            var granny = UnityEngine.Object.FindFirstObjectByType<AI_Granny>();
            if (granny != null) _excludedRoots.Add(granny.transform);

            var grandpa = UnityEngine.Object.FindFirstObjectByType<AI_Grandpa>();
            if (grandpa != null) _excludedRoots.Add(grandpa.transform);

            _pickRay = UnityEngine.Object.FindFirstObjectByType<PickRay>();
            if (_pickRay != null)
            {
                if (_pickRay.coconutInPlace != null) _excludedRoots.Add(_pickRay.coconutInPlace.transform);
                if (_pickRay.momInPlace != null) _excludedRoots.Add(_pickRay.momInPlace.transform);
            }
        }

        private void ApplyOutlineSetting(bool force)
        {
            int level = Mathf.Clamp(PlayerPrefs.GetInt(GameSettingsKeys.Outlines, 0), 0, 10);
            if (level != _lastOutlineLevel)
            {
                _lastOutlineLevel = level;
                if (_fillMat != null && level > 0)
                {
                    float width = Mathf.Lerp(1.4f, 6.2f, (level - 1) / 9f);
                    _fillMat.SetFloat(OutlineWidthProp, width);
                }
                if (level <= 0)
                {
                    ClearAllOutlines();
                    return;
                }
                force = true;
            }

            if (level <= 0 || _maskMat == null || _fillMat == null) return;
            if (!force && Time.frameCount % 2 != 0 && _originalMaterials.Count > 0)
            {
                // Still prune destroyed or inactive renderers on every refresh tick.
            }

            PruneStaleRenderers();
            AttachToPickables();
        }

        private void AttachToPickables()
        {
            var meshFilters = UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < meshFilters.Length; i++)
            {
                var mf = meshFilters[i];
                if (mf == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;
                if (_originalMaterials.ContainsKey(mr)) continue;

                GameObject go = mf.gameObject;
                if (!IsOutlineTarget(go)) continue;

                if (mf.sharedMesh != null)
                    AssignRuntimeSmoothMesh(mf);

                ApplyOutlineMaterials(mr);
            }
        }

        private bool IsOutlineTarget(GameObject go)
        {
            if (go == null || !go.activeInHierarchy) return false;
            Transform t = go.transform;
            foreach (var root in _excludedRoots)
            {
                if (root != null && (t == root || t.IsChildOf(root)))
                    return false;
            }

            if (IsExcludedName(go.name))
                return false;

            if (_pickRay == null)
                _pickRay = UnityEngine.Object.FindFirstObjectByType<PickRay>();
            if (_pickRay == null)
                return false;

            if (IsPickableColliderObject(go))
                return true;

            // Support multi-part pickables whose Collider sits on the immediate parent while visuals sit on child meshes.
            if (!go.TryGetComponent<Collider>(out _) && t.parent != null)
            {
                GameObject parentGo = t.parent.gameObject;
                if (!_excludedRoots.Contains(t.parent) && !IsExcludedName(parentGo.name) && IsPickableColliderObject(parentGo))
                    return true;
            }

            return false;
        }

        private bool IsPickableColliderObject(GameObject target)
        {
            if (!target.TryGetComponent<Collider>(out var col) || !col.enabled || col.isTrigger)
                return false;

            return _pickRay.IsWorldPickableItem(target);
        }

        private static bool IsExcludedName(string n)
        {
            if (string.IsNullOrEmpty(n)) return true;
            return n.IndexOf("Trigger", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Collider", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Hand", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Effect", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Smoke", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Noisy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Pipe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Drawer", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Cabinet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Door", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Window", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Wall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Floor", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Frame", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Room", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Preset", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("SpotReposition", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Highlight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Placement", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("InPlace", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   n.IndexOf("Placed", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void ApplyOutlineMaterials(Renderer renderer)
        {
            Material[] current = renderer.sharedMaterials;
            for (int i = 0; i < current.Length; i++)
            {
                if (current[i] == _fillMat || current[i] == _maskMat)
                    return;
            }

            _originalMaterials[renderer] = current;
            var combined = new Material[current.Length + 2];
            Array.Copy(current, combined, current.Length);
            combined[current.Length] = _maskMat;
            combined[current.Length + 1] = _fillMat;
            renderer.sharedMaterials = combined;
        }

        private void PruneStaleRenderers()
        {
            _tempRemoval.Clear();
            foreach (var kvp in _originalMaterials)
            {
                if (kvp.Key == null || !kvp.Key.gameObject.activeInHierarchy || !IsOutlineTarget(kvp.Key.gameObject))
                    _tempRemoval.Add(kvp.Key);
            }

            for (int i = 0; i < _tempRemoval.Count; i++)
            {
                var r = _tempRemoval[i];
                if (r != null)
                {
                    if (_originalMaterials.TryGetValue(r, out var orig))
                        r.sharedMaterials = orig;
                    if (r.TryGetComponent<MeshFilter>(out var mf) && _originalMeshes.TryGetValue(mf, out var origMesh))
                    {
                        mf.sharedMesh = origMesh;
                        _originalMeshes.Remove(mf);
                    }
                }
                _originalMaterials.Remove(r);
            }
        }

        private void ClearAllOutlines()
        {
            foreach (var kvp in _originalMaterials)
            {
                if (kvp.Key != null)
                    kvp.Key.sharedMaterials = kvp.Value;
            }
            _originalMaterials.Clear();

            foreach (var kvp in _originalMeshes)
            {
                if (kvp.Key != null)
                    kvp.Key.sharedMesh = kvp.Value;
            }
            _originalMeshes.Clear();
        }

        private void AssignRuntimeSmoothMesh(MeshFilter mf)
        {
            Mesh source = mf.sharedMesh;
            if (source == null || !source.isReadable) return;
            if (_originalMeshes.ContainsKey(mf)) return;

            if (!_runtimeSmoothMeshes.TryGetValue(source, out Mesh cloned) || cloned == null)
            {
                cloned = CreateSmoothNormalClone(source);
                _runtimeSmoothMeshes[source] = cloned;
            }

            if (cloned != null)
            {
                _originalMeshes[mf] = source;
                mf.sharedMesh = cloned;
            }
        }

        private static Mesh CreateSmoothNormalClone(Mesh source)
        {
            int vertexCount = source.vertexCount;
            if (vertexCount <= 0) return null;

            var vertices = source.vertices;
            var normals = source.normals;
            if (normals == null || normals.Length != vertexCount) return null;

            Mesh clone = Instantiate(source);
            clone.name = source.name + "_RuntimeOutline";
            clone.hideFlags = HideFlags.DontSave;

            var accum = new Dictionary<Vector3, Vector3>(vertexCount);
            for (int i = 0; i < vertexCount; i++)
            {
                Vector3 v = vertices[i];
                accum.TryGetValue(v, out Vector3 sum);
                accum[v] = sum + normals[i];
            }

            var smooth = new Vector3[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                Vector3 n = accum[vertices[i]];
                smooth[i] = n.sqrMagnitude > 1e-6f ? n.normalized : normals[i];
            }
            clone.SetUVs(3, smooth);
            return clone;
        }
    }
}
