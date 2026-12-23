using System.Collections;
using UnityEngine;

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

    private bool _triggered;
    private Material _runtimeBodyMat;
    private Material _runtimeHairMat;

    private void Start()
    {
        if (Slendrina != null) Slendrina.SetActive(false);
    }

    private void OnDestroy()
    {
        if (_runtimeBodyMat != null) Destroy(_runtimeBodyMat);
        if (_runtimeHairMat != null) Destroy(_runtimeHairMat);
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        if (SlendrinaFades)
        {
            if (_runtimeBodyMat != null)
            {
                Color c = _runtimeBodyMat.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * SpeedFadeSlendrina);
                _runtimeBodyMat.color = c;
            }
            if (_runtimeHairMat != null)
            {
                Color c = _runtimeHairMat.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * SpeedFadeSlendrinaH);
                _runtimeHairMat.color = c;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_triggered) return;
        if (other.gameObject.name.IndexOf("Teddy", System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            _triggered = true;
            if (TeddyObj != null) TeddyObj.SetActive(true);
            other.gameObject.SetActive(false);
            StartCoroutine(SlendrinaTimer());
        }
    }

    private IEnumerator SlendrinaTimer()
    {
        slendrinaActive = true;
        if (Slendrina != null)
        {
            if (slendrinaPos != null) Slendrina.transform.position = slendrinaPos.position;
            Slendrina.SetActive(true);
        }
        if (GlowEffect != null) GlowEffect.SetActive(true);
        if (Smoke != null) Smoke.Play();
        if (SlendrinaAnim != null) SlendrinaAnim.Play();
        if (ShakeAnim != null) ShakeAnim.Play();
        rayPick?.TimedTextInitiate("Slendrina has now vanished");

        yield return new WaitForSeconds(2.5f);
        StartCoroutine(SlendrinaBegoneEnemy());
    }

    private IEnumerator SlendrinaBegoneEnemy()
    {
        PrepareRuntimeFadeMaterials();
        SlendrinaFades = true;
        TeddyFade = true;
        if (_runtimeBodyMat != null) SetMaterialToFadeMode(_runtimeBodyMat);
        if (_runtimeHairMat != null) SetMaterialToFadeMode(_runtimeHairMat);

        yield return new WaitForSeconds(2.5f);
        if (Slendrina != null) Slendrina.SetActive(false);
        if (ItemDropPoint != null) ItemDropPoint.SetActive(true);
        var slenAI = Object.FindFirstObjectByType<AI_Slendrina>();
        if (slenAI != null) slenAI.gameObject.SetActive(false);
    }

    private void PrepareRuntimeFadeMaterials()
    {
        if (Slendrina == null) return;

        // Instantiate runtime material copies on Crib Slendrina so shared project .mat assets are never mutated to alpha 0.
        if (SlendrinaBodyM != null && _runtimeBodyMat == null)
            _runtimeBodyMat = new Material(SlendrinaBodyM);
        if (SlendrinaHairM != null && _runtimeHairMat == null)
            _runtimeHairMat = new Material(SlendrinaHairM);

        foreach (var r in Slendrina.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == SlendrinaBodyM && _runtimeBodyMat != null)
                {
                    mats[i] = _runtimeBodyMat;
                    changed = true;
                }
                else if (mats[i] == SlendrinaHairM && _runtimeHairMat != null)
                {
                    mats[i] = _runtimeHairMat;
                    changed = true;
                }
            }
            if (changed) r.sharedMaterials = mats;
        }
    }

    public void SetMaterialToFadeMode(Material m)
    {
        if (m == null) return;
        m.SetFloat("_Surface", 1f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.renderQueue = 3000;
    }
}
