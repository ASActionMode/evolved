using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using Granny3OSP.UI;

public class CribTrigger : MonoBehaviour
{
    public Material TeddyM;
    public Material SlendrinaBodyM;
    public Material SlendrinaHairM;
    public Color StartSlendrinaBody = Color.white;
    public Color StartSlendrinaHair = Color.white;
    public Color StartTeddy = Color.white;
    public Transform slendrinaPos;
    public GameObject Slendrina;
    public GameObject GlowEffect;
    public bool TeddyFade;
    public float SpeedFadeSlendrina = 0.5f;
    public float SpeedFadeSlendrinaH = 0.5f;
    public float maxHair = 1f;
    public bool slendrinaActive;
    public bool SlendrinaFades;
    public ParticleSystem Smoke;
    public GameObject TeddyObj;
    public Transform PlayerP;
    public Animation SlendrinaAnim;
    public GameObject ItemDropPoint;
    public Animation ShakeAnim;
    public PickRay rayPick;

    public bool HasVanished => _triggered;

    private bool _triggered;
    private Material _runtimeBodyMat;
    private Material _runtimeHairMat;
    private Material _runtimeTeddyMat;
    private GameObject _activeTeddyVisual;
    private bool _fadingIn;
    private float _targetBodyAlpha = 1f;
    private float _targetHairAlpha = 0.388f;

    private void Awake()
    {
        slendrinaActive = false;
        SlendrinaFades = false;
        TeddyFade = false;
        _triggered = false;
    }

    private void Start()
    {
        if (Slendrina != null) Slendrina.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_runtimeBodyMat != null) Destroy(_runtimeBodyMat);
        if (_runtimeHairMat != null) Destroy(_runtimeHairMat);
        if (_runtimeTeddyMat != null) Destroy(_runtimeTeddyMat);
    }

    private void LateUpdate()
    {
        if (Paused.IsPaused) return;
        if (slendrinaActive && Slendrina != null && Slendrina.activeSelf && PlayerP != null)
        {
            Vector3 toPlayer = PlayerP.position - Slendrina.transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                Slendrina.transform.rotation = Quaternion.Slerp(Slendrina.transform.rotation, targetRot, Time.deltaTime * 6f);
            }
        }
    }

    private void Update()
    {
        if (Paused.IsPaused) return;

        if (_fadingIn)
        {
            StepMaterialAlpha(_runtimeBodyMat, StartSlendrinaBody, _targetBodyAlpha, SpeedFadeSlendrina);
            StepMaterialAlpha(_runtimeHairMat, StartSlendrinaHair, _targetHairAlpha, SpeedFadeSlendrinaH);
        }
        else if (SlendrinaFades)
        {
            float bodyFadeOutSpeed = Mathf.Min(SpeedFadeSlendrina > 0f ? SpeedFadeSlendrina : 0.35f, 0.32f);
            float hairFadeOutSpeed = Mathf.Min(SpeedFadeSlendrinaH > 0f ? SpeedFadeSlendrinaH : 0.16f, 0.14f);
            StepMaterialAlpha(_runtimeBodyMat, StartSlendrinaBody, 0f, bodyFadeOutSpeed);
            StepMaterialAlpha(_runtimeHairMat, StartSlendrinaHair, 0f, hairFadeOutSpeed);
            if (TeddyFade)
                StepMaterialAlpha(_runtimeTeddyMat, StartTeddy.a > 0.05f ? StartTeddy : Color.clear, 0f, bodyFadeOutSpeed);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_triggered || other == null) return;
        if (other.gameObject.name.IndexOf("Teddy", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            _triggered = true;

            if (TeddyObj != null)
            {
                TeddyObj.SetActive(true);
                other.gameObject.SetActive(false);
                _activeTeddyVisual = TeddyObj;
            }
            else
            {
                _activeTeddyVisual = other.gameObject;
            }

            MakeCribTeddyUnpickable(_activeTeddyVisual);

            Object.FindFirstObjectByType<TeddyHunt>()?.ScheduleCalmDown(3.0f);
            StartCoroutine(SlendrinaTimer());
        }
    }

    private IEnumerator SlendrinaTimer()
    {
        slendrinaActive = true;
        SlendrinaFades = false;
        TeddyFade = false;

        _targetBodyAlpha = StartSlendrinaBody.a > 0.01f ? StartSlendrinaBody.a : 1f;
        _targetHairAlpha = maxHair > 0.01f ? maxHair : (StartSlendrinaHair.a > 0.01f ? StartSlendrinaHair.a : 0.388f);

        PrepareRuntimeFadeMaterials();
        SetMaterialAlpha(_runtimeBodyMat, StartSlendrinaBody, 0f);
        SetMaterialAlpha(_runtimeHairMat, StartSlendrinaHair, 0f);

        if (Slendrina != null)
        {
            DisarmSlendrinaAI(Slendrina);
            if (slendrinaPos != null)
            {
                Slendrina.transform.position = slendrinaPos.position;
                Slendrina.transform.rotation = slendrinaPos.rotation;
            }
            Slendrina.SetActive(true);
            foreach (var r in Slendrina.GetComponentsInChildren<Renderer>(true))
                if (r != null) r.enabled = true;
        }

        if (GlowEffect != null) GlowEffect.SetActive(true);

        AudioSource musicSource = null;
        if (Smoke != null)
        {
            Smoke.gameObject.SetActive(true);
            Smoke.Play(true);
            musicSource = Smoke.GetComponent<AudioSource>();
            if (musicSource != null && !musicSource.isPlaying)
                musicSource.Play();
        }

        if (SlendrinaAnim != null)
        {
            SlendrinaAnim.cullingType = AnimationCullingType.AlwaysAnimate;
            SlendrinaAnim.Rewind();
            SlendrinaAnim.Play();
        }
        if (ShakeAnim != null) ShakeAnim.Play();

        // Fade in cleanly while crib music plays
        _fadingIn = true;
        float fadeInDur = Mathf.Clamp(_targetBodyAlpha / Mathf.Max(0.15f, SpeedFadeSlendrina), 1.0f, 2.5f);
        yield return new WaitForSeconds(fadeInDur);
        _fadingIn = false;
        SetMaterialAlpha(_runtimeBodyMat, StartSlendrinaBody, _targetBodyAlpha);
        SetMaterialAlpha(_runtimeHairMat, StartSlendrinaHair, _targetHairAlpha);

        // Wait until Slendrina crib music is nearly finished before fading out slowly
        float bodyFadeOutSpeed = Mathf.Min(SpeedFadeSlendrina > 0f ? SpeedFadeSlendrina : 0.35f, 0.32f);
        float fadeOutDuration = Mathf.Max(_targetBodyAlpha / Mathf.Max(0.1f, bodyFadeOutSpeed), 3.0f);
        if (musicSource != null && musicSource.clip != null)
        {
            float elapsed = 0f;
            float maxWait = Mathf.Max(2f, musicSource.clip.length + 0.5f);
            while (musicSource.isPlaying && elapsed < maxWait)
            {
                float remaining = musicSource.clip.length - musicSource.time;
                if (remaining <= fadeOutDuration)
                    break;
                elapsed += Time.deltaTime;
                yield return null;
            }
        }
        else
        {
            yield return new WaitForSeconds(2.5f);
        }

        yield return StartCoroutine(SlendrinaBegoneEnemy(fadeOutDuration));
    }

    private IEnumerator SlendrinaBegoneEnemy(float fadeOutDuration)
    {
        _fadingIn = false;
        SlendrinaFades = true;
        TeddyFade = true;

        float elapsed = 0f;
        float maxDur = Mathf.Max(fadeOutDuration, 3.4f);
        while (elapsed < maxDur)
        {
            elapsed += Time.deltaTime;
            float bodyA = _runtimeBodyMat != null ? GetMaterialAlpha(_runtimeBodyMat) : 0f;
            float hairA = _runtimeHairMat != null ? GetMaterialAlpha(_runtimeHairMat) : 0f;
            if (bodyA <= 0.002f && hairA <= 0.002f)
                break;
            yield return null;
        }

        SetMaterialAlpha(_runtimeBodyMat, StartSlendrinaBody, 0f);
        SetMaterialAlpha(_runtimeHairMat, StartSlendrinaHair, 0f);
        SetMaterialAlpha(_runtimeTeddyMat, StartTeddy.a > 0.05f ? StartTeddy : Color.clear, 0f);

        SlendrinaFades = false;
        TeddyFade = false;
        slendrinaActive = false;

        if (Slendrina != null) Slendrina.SetActive(false);
        if (_activeTeddyVisual != null) _activeTeddyVisual.SetActive(false);
        if (GlowEffect != null) GlowEffect.SetActive(false);
        ShakeAnim?.Stop();
        ShakeAnim?.GetComponent<ShakeReset>()?.ResetLogic();

        // Summon and drop whatever item Slendrina held
        if (ItemDropPoint != null) ItemDropPoint.SetActive(true);
        var digestContainer = Object.FindFirstObjectByType<ContainSlendrinaItem>();
        digestContainer?.ReleaseHeldItem(ItemDropPoint != null ? ItemDropPoint.transform : null);

        rayPick?.TimedTextInitiate("Slendrina is gone now");
    }

    private static void DisarmSlendrinaAI(GameObject slendrinaObj)
    {
        if (slendrinaObj == null) return;
        if (slendrinaObj.TryGetComponent<AI_Slendrina>(out var slenAI))
        {
            slenAI.canAttack = false;
            slenAI.BorderBloodValue = 0f;
            if (slenAI.SawSource != null && slenAI.SawSource.isPlaying)
                slenAI.SawSource.Stop();
            slenAI.StopAllCoroutines();
            slenAI.enabled = false;
        }
        if (slendrinaObj.TryGetComponent<NavMeshAgent>(out var agent))
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }
        GameHUDController.Instance?.SetSlendrinaBloodAlpha(0f);
    }

    private void PrepareRuntimeFadeMaterials()
    {
        if (Slendrina != null)
        {
            if (SlendrinaBodyM != null && _runtimeBodyMat == null)
                _runtimeBodyMat = new Material(SlendrinaBodyM);
            if (SlendrinaHairM != null && _runtimeHairMat == null)
                _runtimeHairMat = new Material(SlendrinaHairM);

            SetMaterialToFadeMode(_runtimeBodyMat);
            SetMaterialToFadeMode(_runtimeHairMat);

            foreach (var r in Slendrina.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (MatchesSourceMaterial(mats[i], SlendrinaBodyM) && _runtimeBodyMat != null)
                    {
                        mats[i] = _runtimeBodyMat;
                        changed = true;
                    }
                    else if (MatchesSourceMaterial(mats[i], SlendrinaHairM) && _runtimeHairMat != null)
                    {
                        mats[i] = _runtimeHairMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        if (_activeTeddyVisual != null && TeddyM != null)
        {
            if (_runtimeTeddyMat == null)
                _runtimeTeddyMat = new Material(TeddyM);
            SetMaterialToFadeMode(_runtimeTeddyMat);

            foreach (var r in _activeTeddyVisual.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (MatchesSourceMaterial(mats[i], TeddyM))
                    {
                        mats[i] = _runtimeTeddyMat;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }
    }

    private static bool MatchesSourceMaterial(Material mat, Material source)
    {
        if (mat == null || source == null) return false;
        if (mat == source) return true;
        return mat.name.StartsWith(source.name, System.StringComparison.Ordinal);
    }

    private static void MakeCribTeddyUnpickable(GameObject teddyObj)
    {
        if (teddyObj == null) return;
        foreach (Transform t in teddyObj.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = 2; // Ignore Raycast

        if (teddyObj.TryGetComponent<Rigidbody>(out var rb))
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.useGravity = false;
            rb.isKinematic = true;
        }
        foreach (var col in teddyObj.GetComponentsInChildren<Collider>(true))
            if (col != null) col.enabled = false;
        foreach (var seed in teddyObj.GetComponentsInChildren<ItemSeedData>(true))
            if (seed != null) seed.enabled = false;
        foreach (var st in teddyObj.GetComponentsInChildren<SoundTrigger>(true))
            if (st != null) st.enabled = false;
    }

    private static float GetMaterialAlpha(Material m)
    {
        if (m == null) return 0f;
        return m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").a : m.color.a;
    }

    private static void SetMaterialAlpha(Material m, Color rgbSource, float alpha)
    {
        if (m == null) return;
        Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
        if (rgbSource.a > 0.01f)
        {
            c.r = rgbSource.r;
            c.g = rgbSource.g;
            c.b = rgbSource.b;
        }
        c.a = Mathf.Clamp01(alpha);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    private static void StepMaterialAlpha(Material m, Color rgbSource, float targetAlpha, float speed)
    {
        if (m == null) return;
        float cur = GetMaterialAlpha(m);
        float next = Mathf.MoveTowards(cur, targetAlpha, Time.deltaTime * Mathf.Max(0.05f, speed));
        SetMaterialAlpha(m, rgbSource, next);
    }

    public void SetMaterialToFadeMode(Material m)
    {
        if (m == null) return;
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHATEST_ON");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
    }
}
