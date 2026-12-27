using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Granny3OSP.UI;

public class ScreenEffects : MonoBehaviour
{
    public bool Hurt;
    public float Blood;
    public float SpeedFadeUp = 5f;
    public float SpeedFadeDown = 1.5f;
    public VolumeProfile Profile;
    public bool NormalSee;
    public float SpeedGo = 2f;
    public float SpeedAppear = 4f;
    public float Scare1 = 0.1f;
    public float Scare2 = 0.25f;
    public float Max1 = 0.6f;
    public float Max2 = 0.85f;
    public float grainValue;
    public float speedGainGrain = 1.5f;
    public float speedLoseGrain = 1f;
    public AI_Slender SlenderAI;
    public Animation Camera;
    public GameObject Player;

    private ChromaticAberration _ca;
    private Vignette _vignette;
    private DepthOfField _dof;
    private FilmGrain _grain;
    private MotionBlur _mb;
    private ColorAdjustments _colorAdj;
    private Bloom _bloom;

    private float _chaseIntensity;
    private float _lastGrainValue = -1f;
    private bool _cachedMasterEffects = true;
    private bool _cachedChaseEffect = true;
    private float _nextPrefsSyncTime;

    private void Start()
    {
        if (Profile == null)
        {
            var vol = FindFirstObjectByType<Volume>();
            if (vol != null) Profile = vol.profile;
        }

        if (Profile != null)
        {
            Profile.TryGet(out _ca);
            Profile.TryGet(out _vignette);
            Profile.TryGet(out _dof);
            Profile.TryGet(out _grain);
            Profile.TryGet(out _mb);
            Profile.TryGet(out _colorAdj);
            Profile.TryGet(out _bloom);

            bool masterEffects = GameSettingsKeys.GetBool("ImageEffects", true);
            bool cg = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectColorGrading, true);
            bool mb = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectMotionBlur, false);
            bool dof = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectDepthOfField, false);
            bool bloom = masterEffects && GameSettingsKeys.GetBool(GameSettingsKeys.EffectBloom, false);

            if (_colorAdj != null) _colorAdj.active = cg;
            if (_mb != null) _mb.active = mb;
            if (_dof != null) _dof.active = dof;
            if (_bloom != null) _bloom.active = bloom;
        }
    }

    private void OnEnable()
    {
        RefreshCachedEffectPrefs();
    }

    public void RefreshCachedEffectPrefs()
    {
        _cachedMasterEffects = GameSettingsKeys.GetBool("ImageEffects", true);
        _cachedChaseEffect = GameSettingsKeys.GetBool(GameSettingsKeys.EffectChase, true);
        _nextPrefsSyncTime = Time.unscaledTime + 0.5f;
    }

    private void Update()
    {
        if (Hurt)
            Blood = Mathf.MoveTowards(Blood, 1f, Time.deltaTime * SpeedFadeUp);
        else
            Blood = Mathf.MoveTowards(Blood, 0f, Time.deltaTime * SpeedFadeDown);

        GameHUDController.Instance?.SetBloodScreenAlpha(Blood);

        if (Time.unscaledTime >= _nextPrefsSyncTime)
            RefreshCachedEffectPrefs();

        bool chaseEffectOn = _cachedMasterEffects && _cachedChaseEffect;
        float targetChase = (NormalSee && chaseEffectOn) ? 1f : 0f;
        float rate = targetChase > _chaseIntensity ? SpeedAppear : SpeedGo;
        _chaseIntensity = Mathf.MoveTowards(_chaseIntensity, targetChase, Time.deltaTime * Mathf.Max(0.5f, rate));

        if (_ca != null)
        {
            bool caActive = chaseEffectOn && _chaseIntensity > 0.01f;
            if (_ca.active != caActive) _ca.active = caActive;
            if (caActive) _ca.intensity.value = Mathf.Lerp(0f, Max2, _chaseIntensity);
        }
        if (_vignette != null)
        {
            bool vigActive = _cachedMasterEffects && (_chaseIntensity > 0.01f || Blood > 0.01f);
            if (_vignette.active != vigActive) _vignette.active = vigActive;
            if (vigActive) _vignette.intensity.value = Mathf.Max(_chaseIntensity * 0.45f, Blood * 0.4f);
        }
        if (_grain != null)
        {
            float targetGrain = Mathf.Clamp01(0.18f + grainValue);
            bool grainActive = _cachedMasterEffects && targetGrain > 0.001f;
            if (_grain.active != grainActive)
            {
                _grain.active = grainActive;
            }
            if (grainActive && !Mathf.Approximately(_lastGrainValue, targetGrain))
            {
                _grain.intensity.value = targetGrain;
                _lastGrainValue = targetGrain;
            }
        }
    }

    public void ClearBloodImmediate()
    {
        Hurt = false;
        Blood = 0f;
        GameHUDController.Instance?.SetBloodScreenAlpha(0f);
    }

    public void HurtPlayer()
    {
        HurtPlayer(true);
    }

    public void HurtPlayer(bool playCameraAnimation)
    {
        StartCoroutine(HurtPlayerS(playCameraAnimation));
    }

    private IEnumerator HurtPlayerS(bool playCameraAnimation)
    {
        Hurt = true;
        if (playCameraAnimation && Camera != null)
        {
            if (Camera.GetClip("playerHurt") != null)
            {
                Camera.Rewind("playerHurt");
                Camera.Play("playerHurt");
            }
            else if (Camera.clip != null && !string.Equals(Camera.clip.name, "PlayerRise", System.StringComparison.OrdinalIgnoreCase))
            {
                Camera.Play();
            }
        }
        yield return new WaitForSeconds(0.45f);
        Hurt = false;
    }
}
