using System.Collections;
using UnityEngine;
using Granny3OSP.Input;
using Granny3OSP.UI;

public class Days : MonoBehaviour
{
    public GameObject ShakeCam;
    public GameObject GroundC;
    public GameObject Player;
    public GameObject CamN;
    public Animation CamAnimRise;
    public Transform PositionPlayerBack;
    public bool WakingUp = true;
    public float CurrentDay;
    public bool ExtraDay;
    public float FadeSpeedText = 2.5f;
    public AudioSource DayTextPopup;
    public GameObject UIElements;
    public bool BeganDay;
    public GameObject Day4Blood;
    public GameObject BedBlood;
    public GameObject PauseManager;
    public Renderer[] ShadowsOnObjs;
    public GameObject elevatorVariableEasy;
    public GameObject NormalFeature;
    public GameObject HardPlusFeature;
    public GameObject ImpossibleFeature;
    public GameObject ammoOffExtreme;
    public GameObject ammoOffImpossible;
    public BoxCollider offFlameColliderImpossible;
    public GameObject[] electricSwitches;
    public GameObject padlockLockBalloon;
    public GameObject Texts;
    public BGManager BGManager;
    public ScreenEffects ScreenEffects;
    public PickRay RayPick;
    public AudioSource IGSource;
    public AudioSource OutSource;
    public AudioSource HuntSource;
    public AudioSource enemySee;
    public Material Normal;
    public Material NM;
    public AudioClip HuntDefaultNM;
    public AudioClip bgOutsideNM;
    public AudioClip BGNM;
    public AudioClip enemySeeNM;
    public EnemyController EC;
    public Furniture Furni;
    public RayRemoveTraps RemoveRay;
    public float ValueFade;
    public GameObject[] BCams;
    public Gameovers GOvers;
    public GameObject NMStuff;
    public GameObject NMStuff2;
    public Material crow;
    public Material water;
    public Texture waterNM;
    public Texture crowNM;
    public Texture waterNo;
    public Texture crowNo;
    public Material[] buttons;
    public Color normalColor = Color.white;
    public Color NMColor = Color.red;
    public Material guillotineNM;
    public Renderer guillotineMesh;
    public Material hotAirBalloonMat;
    public Texture2D normalHotAir;
    public Texture2D NMHotAir;
    public Material underwaterSub;
    public Texture2D normalSub;
    public Texture2D NMSub;
    public ParticleSystem underwaterEffects;
    public Color bloodyWaterColor = new Color(0.55f, 0.05f, 0.05f, 1f);
    public Renderer waterSubmarineEntrance;
    public Material newNMMaterialWater;
    public Renderer alligatorWater;
    public Texture2D alligatorNM;
    public Color alligatorRedColor = new Color(0.5f, 0.05f, 0.05f, 1f);
    public Light[] LightsAffected;
    public DoorLogic[] lockPickedDoorsImpossible;
    public GameObject[] AmmoDisableImpossible;
    public ClosetUnhid CUnh1;
    public ClosetUnhid CUnh2;
    public GameObject[] DeactivatedOnStart;
    public RayRemoveTraps RRay;
    public Material slingShot;
    public Texture2D slingNormal;
    public Texture2D slingNM;
    public Texture2D slingIce;
    public Texture2D slingLava;
    public Texture2D slingMagenta;
    public AI_Granny AIGranny;
    public AI_Grandpa AIGrandpa;
    public GameObject LavaPrison_Granny;
    public GameObject IcePrison_Granny;
    public GameObject PowerPrison_Granny;
    public GameObject LavaPrison_Grandpa;
    public GameObject IcePrison_Grandpa;
    public GameObject PowerPrison_Grandpa;
    public GameObject groundFog;
    public Renderer[] fogs;
    public Material NMFog;

    [Header("Openables")]
    public Animated[] AnimatedOnes;
    public DoorLogic[] Doors;

    private Coroutine _dayRoutine;
    private Material _normalGuillotineMat;
    private Material _normalWaterSubMat;
    private Texture _normalAlligatorTex;
    private Color _normalAlligatorColor = Color.white;
    private Color[] _normalLightColors;
    private readonly System.Collections.Generic.List<Renderer> _fogRenderers = new System.Collections.Generic.List<Renderer>();
    private readonly System.Collections.Generic.List<Material> _fogNormalMaterials = new System.Collections.Generic.List<Material>();

    private void Awake()
    {
        if (guillotineMesh != null) _normalGuillotineMat = guillotineMesh.sharedMaterial;
        if (waterSubmarineEntrance != null) _normalWaterSubMat = waterSubmarineEntrance.sharedMaterial;
        if (alligatorWater != null && alligatorWater.sharedMaterial != null)
        {
            _normalAlligatorTex = alligatorWater.sharedMaterial.mainTexture;
            _normalAlligatorColor = alligatorWater.sharedMaterial.color;
        }
        if (LightsAffected != null)
        {
            _normalLightColors = new Color[LightsAffected.Length];
            for (int i = 0; i < LightsAffected.Length; i++)
                _normalLightColors[i] = LightsAffected[i] != null ? LightsAffected[i].color : Color.white;
        }

        if (groundFog == null)
            groundFog = GameObject.Find("GroundFog");
        if (groundFog != null && groundFog.GetComponent<GroundFogController>() == null)
            groundFog.AddComponent<GroundFogController>();

        CacheFogRenderers();
    }

    private void CacheFogRenderers()
    {
        _fogRenderers.Clear();
        _fogNormalMaterials.Clear();

        if (fogs != null)
        {
            foreach (var fg in fogs)
            {
                if (fg == null || _fogRenderers.Contains(fg)) continue;
                _fogRenderers.Add(fg);
                _fogNormalMaterials.Add(fg.sharedMaterial);
            }
        }

        foreach (var rend in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (rend == null || _fogRenderers.Contains(rend)) continue;
            var mat = rend.sharedMaterial;
            if (mat != null && (string.Equals(mat.name, "Fog", System.StringComparison.OrdinalIgnoreCase) ||
                mat.name.IndexOf("FogNormal", System.StringComparison.OrdinalIgnoreCase) >= 0))
            {
                _fogRenderers.Add(rend);
                _fogNormalMaterials.Add(mat);
            }
        }
    }

    private static void SetMaterialTexture(Material mat, Texture tex)
    {
        if (mat == null || tex == null) return;
        mat.mainTexture = tex;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
    }

    private void Start()
    {
        if (DeactivatedOnStart != null)
        {
            foreach (var obj in DeactivatedOnStart)
                if (obj != null) obj.SetActive(false);
        }

        ApplyDifficultyAndModeSettings();
        ApplyNightmareAndSkins();
        GraphicsSettingsManager.ApplyAll(groundFog, null, isImpossibleDifficulty: DifficultyLevel.Current >= 4);
        GameHUDController.Instance?.RefreshGameInfoStats();
        StartNew();
    }

    private void Update()
    {
        if (WakingUp && !Paused.IsPaused && InputAssetManager.Instance.SkipWakeupPressed)
        {
            if (_dayRoutine != null) StopCoroutine(_dayRoutine);
            FinishWakingUpImmediately();
        }
    }

    private void ApplyDifficultyAndModeSettings()
    {
        int diff = DifficultyLevel.Current;

        if (elevatorVariableEasy != null) elevatorVariableEasy.SetActive(diff == 0);
        if (NormalFeature != null) NormalFeature.SetActive(diff >= 1);
        if (HardPlusFeature != null) HardPlusFeature.SetActive(diff >= 2);
        if (ImpossibleFeature != null) ImpossibleFeature.SetActive(diff >= 4);
        if (ammoOffExtreme != null) ammoOffExtreme.SetActive(diff < 3);
        if (ammoOffImpossible != null) ammoOffImpossible.SetActive(diff < 4);
        if (offFlameColliderImpossible != null) offFlameColliderImpossible.enabled = diff < 4;

        if (diff >= 4)
        {
            if (lockPickedDoorsImpossible != null)
            {
                foreach (var d in lockPickedDoorsImpossible)
                    if (d != null) d.Locked = true;
            }
            if (AmmoDisableImpossible != null)
            {
                foreach (var a in AmmoDisableImpossible)
                    if (a != null) a.SetActive(false);
            }
        }
    }

    private void ApplyNightmareAndSkins()
    {
        bool nm = GameSettingsKeys.IsNightmareActive();

        // Update all Texture_Changing materials (including NMStuff / NMStuff2) before toggling objects inactive.
        Texture_Changing.RefreshAll();

        if (NMStuff != null) NMStuff.SetActive(nm);
        if (NMStuff2 != null) NMStuff2.SetActive(nm);
        if (nm && NMStuff != null) NightmareFogController.EnsureNightmareFogs(NMStuff);

        if (nm)
        {
            if (NM != null) RenderSettings.skybox = NM;
            if (HuntSource != null && HuntDefaultNM != null) HuntSource.clip = HuntDefaultNM;
            if (OutSource != null && bgOutsideNM != null) OutSource.clip = bgOutsideNM;
            if (IGSource != null && BGNM != null) IGSource.clip = BGNM;
            if (enemySee != null && enemySeeNM != null) enemySee.clip = enemySeeNM;

            SetMaterialTexture(crow, crowNM);
            SetMaterialTexture(water, waterNM);
            SetMaterialTexture(hotAirBalloonMat, NMHotAir);
            SetMaterialTexture(underwaterSub, NMSub);
            if (guillotineMesh != null && guillotineNM != null) guillotineMesh.sharedMaterial = guillotineNM;
            if (waterSubmarineEntrance != null && newNMMaterialWater != null) waterSubmarineEntrance.sharedMaterial = newNMMaterialWater;
            if (alligatorWater != null)
            {
                if (alligatorNM != null) SetMaterialTexture(alligatorWater.material, alligatorNM);
                alligatorWater.material.color = alligatorRedColor;
            }
            if (NMFog != null)
            {
                for (int i = 0; i < _fogRenderers.Count; i++)
                {
                    if (_fogRenderers[i] != null) _fogRenderers[i].sharedMaterial = NMFog;
                }
            }
            if (buttons != null)
            {
                foreach (var bm in buttons)
                    if (bm != null) bm.color = NMColor;
            }
            if (LightsAffected != null)
            {
                foreach (var l in LightsAffected)
                    if (l != null) l.color = new Color(0.95f, 0.25f, 0.25f);
            }
        }
        else
        {
            if (Normal != null) RenderSettings.skybox = Normal;
            SetMaterialTexture(crow, crowNo);
            SetMaterialTexture(water, waterNo);
            SetMaterialTexture(hotAirBalloonMat, normalHotAir);
            SetMaterialTexture(underwaterSub, normalSub);
            if (guillotineMesh != null && _normalGuillotineMat != null) guillotineMesh.sharedMaterial = _normalGuillotineMat;
            if (waterSubmarineEntrance != null && _normalWaterSubMat != null) waterSubmarineEntrance.sharedMaterial = _normalWaterSubMat;
            if (alligatorWater != null && _normalAlligatorTex != null)
            {
                SetMaterialTexture(alligatorWater.material, _normalAlligatorTex);
                alligatorWater.material.color = _normalAlligatorColor;
            }
            for (int i = 0; i < _fogRenderers.Count; i++)
            {
                if (_fogRenderers[i] != null && _fogNormalMaterials[i] != null)
                    _fogRenderers[i].sharedMaterial = _fogNormalMaterials[i];
            }
            if (buttons != null)
            {
                foreach (var bm in buttons)
                    if (bm != null) bm.color = normalColor;
            }
            if (LightsAffected != null && _normalLightColors != null)
            {
                for (int i = 0; i < LightsAffected.Length && i < _normalLightColors.Length; i++)
                {
                    if (LightsAffected[i] != null) LightsAffected[i].color = _normalLightColors[i];
                }
            }
        }

        DynamicGI.UpdateEnvironment();

        if (slingShot != null)
        {
            string skin = PlayerPrefs.GetString(GameSettingsKeys.ActiveSkin, "Default");
            Texture2D t = skin switch
            {
                "Lava" => slingLava,
                "Ice" => slingIce,
                "Magenta" => slingMagenta,
                _ => nm ? slingNM : slingNormal
            };
            SetMaterialTexture(slingShot, t);
        }

        GameHUDController.Instance?.ApplyNightmareHUDTheme(nm);
    }

    public void StartNew()
    {
        CurrentDay += 1f;
        if (CurrentDay > 5f)
        {
            if (ExtraDay)
            {
                ExtraDay = false;
                CurrentDay = 5f;
            }
            else
            {
                GOvers?.GameOverCall();
                return;
            }
        }

        if (_dayRoutine != null) StopCoroutine(_dayRoutine);
        _dayRoutine = StartCoroutine(StartDays());
    }

    public IEnumerator StartDays()
    {
        WakingUp = true;
        BeganDay = false;

        GameHUDController.Instance?.SetMainHudVisible(false);
        GameHUDController.Instance?.SetBlackStartAlpha(1f);
        FindFirstObjectByType<PlayerStatus>()?.ClearDeathVisuals();

        PlayerBackInTheProperSpot();
        FindFirstObjectByType<TeddyHunt>()?.StopEnding();
        (BGManager ?? FindFirstObjectByType<BGManager>())?.ResetToHouse(true);
        FindFirstObjectByType<AI_Alligator>()?.ResetAlligator();
        DoorsClose();
        NoiseObjectsKilled();
        KillRagdolls();
        DisableCaught();
        CamFOVReset();
        Furni?.CleanUp();
        EC?.EnemyRearrange();

        int dayNum = Mathf.Clamp(Mathf.RoundToInt(CurrentDay), 1, 5);
        bool isDay4Plus = dayNum >= 4;
        if (Day4Blood != null) Day4Blood.SetActive(isDay4Plus);
        if (BedBlood != null) BedBlood.SetActive(isDay4Plus);
        GameHUDController.Instance?.SetDay4BloodVisible(isDay4Plus);

        if (DayTextPopup != null) DayTextPopup.Play();

        float a = 0f;
        while (a < 1f)
        {
            a += Time.deltaTime * FadeSpeedText;
            GameHUDController.Instance?.ShowDayBanner(dayNum, a);
            yield return null;
        }

        yield return new WaitForSeconds(1.2f);

        while (a > 0f)
        {
            a -= Time.deltaTime * FadeSpeedText;
            GameHUDController.Instance?.ShowDayBanner(dayNum, a);
            yield return null;
        }
        GameHUDController.Instance?.ShowDayBanner(dayNum, 0f);

        if (CamAnimRise != null)
        {
            string riseClip = "PlayerRise";
            if (CamAnimRise.GetClip(riseClip) == null)
                riseClip = CamAnimRise.GetClip("PlayerRiseNy") != null ? "PlayerRiseNy" : (CamAnimRise.clip != null ? CamAnimRise.clip.name : null);

            if (!string.IsNullOrEmpty(riseClip) && CamAnimRise.GetClip(riseClip) != null)
            {
                CamAnimRise.clip = CamAnimRise.GetClip(riseClip);
                CamAnimRise.Rewind(riseClip);
                CamAnimRise[riseClip].speed = 1f;
                CamAnimRise.Play(riseClip);
            }
        }

        float black = 1f;
        while (black > 0f)
        {
            black -= Time.deltaTime * 1.15f;
            GameHUDController.Instance?.SetBlackStartAlpha(black);
            yield return null;
        }
        GameHUDController.Instance?.SetBlackStartAlpha(0f);

        // Wait for the wake-up rise animation to complete (skippable with B)
        float safetyTimer = 4.0f;
        while (CamAnimRise != null && CamAnimRise.isPlaying && safetyTimer > 0f)
        {
            safetyTimer -= Time.deltaTime;
            yield return null;
        }

        FinishWakingUpImmediately();
    }

    private void FinishWakingUpImmediately()
    {
        if (CamAnimRise != null && CamAnimRise.isPlaying)
            CamAnimRise.Stop();

        WakingUp = false;
        BeganDay = true;
        GameHUDController.Instance?.ShowDayBanner(0, 0f);
        GameHUDController.Instance?.SetBlackStartAlpha(0f);
        GameHUDController.Instance?.SetMainHudVisible(true);

        if (Player != null)
        {
            var cam = CamN != null ? CamN.GetComponentInChildren<Camera>(true) : null;
        if (cam != null)
        {
            cam.enabled = true;
            if (cam.TryGetComponent<AudioListener>(out var listener))
                listener.enabled = true;
        }

        var fps = Player.GetComponent<MobileFPS>();
            if (fps != null)
            {
                fps.isAllowedToMove = true;
                fps.AbleToMove = true;
                fps.CamK = true;
            }
            var ps = FindFirstObjectByType<PlayerStatus>();
            ps?.ResetDeathState();
        }

        EC?.SpawnGranny();
        EC?.SpawnGrandpa();
        EC?.SlendrinaSpawn();
    }

    public void DoorsClose()
    {
        if (Doors != null)
        {
            foreach (var d in Doors)
                d?.AttemptCloseNewDay();
        }
        if (AnimatedOnes != null)
        {
            foreach (var a in AnimatedOnes)
                a?.AttemptCloseNewDay();
        }
    }

    public void NoiseObjectsKilled()
    {
        EC?.MurderNoise1();
        EC?.MurderNoise2();
    }

    public void KillRagdolls()
    {
        foreach (var r in FindObjectsByType<RagdollPL>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
        foreach (var r in FindObjectsByType<R_Granny>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
        foreach (var r in FindObjectsByType<R_Grandpa>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
        foreach (var r in FindObjectsByType<Freeze_Granny>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
        foreach (var r in FindObjectsByType<Freeze_Grandpa>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
        foreach (var r in FindObjectsByType<Crystal_Granny>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
        foreach (var r in FindObjectsByType<Crystal_Grandpa>(FindObjectsSortMode.None))
            Destroy(r.gameObject);
    }

    public void DisableCaught()
    {
        if (CUnh1 != null) CUnh1.Hid = false;
        if (CUnh2 != null) CUnh2.Hid = false;
        RemoveRay?.StopAllCoroutines();
        if (RemoveRay != null)
        {
            RemoveRay.Trapped = false;
            RemoveRay.ValueClock = 0f;
        }
        GameHUDController.Instance?.SetBearTrapUI(false, 0f);
    }

    private void CamFOVReset()
    {
        if (CamN != null)
        {
            var cam = CamN.GetComponentInChildren<Camera>();
            if (cam != null) cam.fieldOfView = GameSettingsKeys.GetFovDegrees();
        }
    }

    public void PlayerBackInTheProperSpot()
    {
        if (Player == null || PositionPlayerBack == null) return;
        var cc = Player.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        Player.transform.position = PositionPlayerBack.position;
        Player.transform.rotation = PositionPlayerBack.rotation;
        if (cc != null) cc.enabled = true;

        var cam = CamN != null ? CamN.GetComponentInChildren<Camera>(true) : null;
        if (cam != null)
        {
            cam.enabled = true;
            if (cam.TryGetComponent<AudioListener>(out var listener))
                listener.enabled = true;
        }

        var fps = Player.GetComponent<MobileFPS>();
        fps?.ResetRotation();
        var pm = Player.GetComponent<PlayerMovement>();
        pm?.ResetVelocity();
    }
}
