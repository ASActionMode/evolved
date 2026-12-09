using System.Collections;
using UnityEngine;
using Granny3OSP.UI;

public class PlayerStatus : MonoBehaviour
{
    public GameObject Player;
    public PickRay PickRay;
    public Days Days;
    public GameObject TimerUI;
    public float TimerCurrentRun;
    public GameObject UIMain;
    public GameObject TextUI;
    public GameObject RagdollPlayer;
    public Transform SpawnRagdollPos;
    public Transform SpawnRagdollPos2;
    public GameObject BloodSpatterHit;
    public bool CanBloodSpatter = true;
    public ScreenEffects ScreenEffects;
    public bool IsJumpscared;
    public bool Killed;
    public AudioClip SoundHurt;
    public bool lookAtAlligator;
    public bool LookAtGranny;
    public bool LookAtGrandpa;
    public float LookSpeed = 12f;
    public GameObject PauseSet;
    public Transform alligatorPLook;
    public GameObject GrannyPLook;
    public GameObject GrandpaPLook;
    public GameObject Camera;
    public GameObject CameraPivot;
    public Vector3 FinalLookDirection;
    public float MaxFOV = 70f;
    public float SpeedFOVFade = 5f;
    public Camera PlayerCam;

    [Header("HidingSpots")]
    public bool HidingFromMom;
    public bool HidingUnderThings;
    public bool HidingInClosets;
    public bool HidingFromHouseEnemy;
    public GameObject TeddyHand;
    public bool HasTeddy;
    public bool InBed1;
    public bool InBed2;
    public bool InBed3;
    public BedHide BedHide1;
    public BedHide BedHide2;
    public BedHide BedHide3;
    public Transform BedCam1;
    public Transform BedCam2;
    public Transform BedCam3;
    public GameObject Granny;
    public GameObject Grandpa;
    public TeddyHunt TH;
    public EnemyController EC;
    public GameObject E1;
    public GameObject E2;
    public Escapes Escapedo;
    public ClosetUnhid CUnh1;
    public ClosetUnhid CUnh2;
    public ClosetUnhid CUnh3;
    public ClosetUnhid CUnh4;
    public bool TimerStopped;
    public Animation ShakeAnim;
    public Eyes_Granny EyesGranny;
    public Eyes_Grandpa EyesGrandpa;

    private bool _timerVisible;
    private AudioSource _localAudio;

    private void Start()
    {
        _localAudio = GetComponent<AudioSource>();
        if (Player != null)
        {
            var pi = Player.GetComponent<PlayerInteraction>();
            if (pi != null) pi.Initialize(this);
        }
    }

    private void Update()
    {
        if (Paused.IsPaused) return;

        if (!TimerStopped && (Days == null || !Days.WakingUp))
            TimerCurrentRun += Time.deltaTime;

        if (Input.GetKeyDown(KeyCode.L))
        {
            _timerVisible = !_timerVisible;
            GameHUDController.Instance?.SetTimerVisible(_timerVisible);
        }

        if (_timerVisible)
        {
            int mins = Mathf.FloorToInt(TimerCurrentRun / 60f);
            float secs = TimerCurrentRun % 60f;
            GameHUDController.Instance?.SetTimerText($"{mins:00}:{secs:00.000}");
        }

        if (HasTeddy && TH != null && !TH.AlreadyHunted)
        {
            TH.AlreadyHunted = true;
            TH.NeedPlay = true;
        }
    }

    public void PlayerGettingStopped()
    {
        var fps = Player != null ? Player.GetComponent<MobileFPS>() : null;
        if (fps != null)
        {
            fps.AbleToMove = false;
            fps.isAllowedToMove = false;
        }
        var crouch = Player != null ? Player.GetComponent<CrouchHolder>() : null;
        crouch?.CrouchStopJumpscare();
        PickRay?.DeathAction();
    }

    public void DamageFeet()
    {
        if (ScreenEffects != null) ScreenEffects.HurtPlayer();
        if (_localAudio != null && SoundHurt != null) _localAudio.PlayOneShot(SoundHurt);
    }

    public void DamageSpider()
    {
        if (ScreenEffects != null) ScreenEffects.HurtPlayer();
        if (_localAudio != null && SoundHurt != null) _localAudio.PlayOneShot(SoundHurt);
    }

    public void SquidDeath()
    {
        if (Killed) return;
        Killed = true;
        IsJumpscared = true;
        lookAtAlligator = true;
        if (Escapedo != null) Escapedo.DiedOnce = true;
        PlayerGettingStopped();
        GameHUDController.Instance?.SetBitenVisible(true);
        StartCoroutine(SquidDeathCount());
    }

    private IEnumerator SquidDeathCount()
    {
        yield return new WaitForSeconds(2.0f);
        GameHUDController.Instance?.SetBitenVisible(false);
        AdvanceDayOrGameOver();
    }

    public void GrannyCaughtYou()
    {
        if (Killed) return;
        Killed = true;
        IsJumpscared = true;
        LookAtGranny = true;
        if (Escapedo != null) Escapedo.DiedOnce = true;
        PlayerGettingStopped();
        if (CanBloodSpatter && BloodSpatterHit != null && Player != null)
            Instantiate(BloodSpatterHit, Player.transform.position + Vector3.up, Quaternion.identity);
        GameHUDController.Instance?.SetPlayerHitVisible(true);
        StartCoroutine(DeathCount());
    }

    public void GrannyCaughtYouBed()
    {
        if (Killed) return;
        Killed = true;
        IsJumpscared = true;
        if (Escapedo != null) Escapedo.DiedOnce = true;
        PlayerGettingStopped();
        GameHUDController.Instance?.SetPlayerHitVisible(true);
        StartCoroutine(DeathCountBed(2.0f));
    }

    public void GrandpaCaughtYou()
    {
        if (Killed) return;
        Killed = true;
        IsJumpscared = true;
        LookAtGrandpa = true;
        if (Escapedo != null) Escapedo.DiedOnce = true;
        PlayerGettingStopped();
        if (CanBloodSpatter && BloodSpatterHit != null && Player != null)
            Instantiate(BloodSpatterHit, Player.transform.position + Vector3.up, Quaternion.identity);
        GameHUDController.Instance?.SetPlayerHitVisible(true);
        StartCoroutine(DeathCount());
    }

    public void GrandpaCaughtYouBed()
    {
        if (Killed) return;
        Killed = true;
        IsJumpscared = true;
        if (Escapedo != null) Escapedo.DiedOnce = true;
        PlayerGettingStopped();
        GameHUDController.Instance?.SetPlayerHitVisible(true);
        StartCoroutine(DeathCountBed(2.0f));
    }

    public void KnockDeath()
    {
        NormalDeath(false);
    }

    public void NormalDeath(bool electric)
    {
        if (Killed) return;
        Killed = true;
        IsJumpscared = true;
        if (Escapedo != null) Escapedo.DiedOnce = true;
        PlayerGettingStopped();
        SpawnRagdoll(electric);
        StartCoroutine(DeathCount());
    }

    public void SpawnRagdoll() => SpawnRagdoll(false);

    private void SpawnRagdoll(bool electric)
    {
        if (RagdollPlayer == null) return;
        Transform sp = SpawnRagdollPos != null ? SpawnRagdollPos : (Player != null ? Player.transform : transform);
        var rag = Instantiate(RagdollPlayer, sp.position, sp.rotation);
        var rp = rag.GetComponent<RagdollPL>();
        if (rp != null)
        {
            rp.CameraPlayer = Camera;
            rp.ManagerPL = gameObject;
            if (electric && rp.ElectricSparkles != null)
                rp.ElectricSparkles.SetActive(true);
        }
    }

    private IEnumerator DeathCount()
    {
        yield return new WaitForSeconds(2.2f);
        GameHUDController.Instance?.SetPlayerHitVisible(false);
        AdvanceDayOrGameOver();
    }

    private IEnumerator DeathCountBed(float Timer)
    {
        yield return new WaitForSeconds(Timer);
        GameHUDController.Instance?.SetPlayerHitVisible(false);
        ExitAllBeds();
        AdvanceDayOrGameOver();
    }

    private void ExitAllBeds()
    {
        BedHide1?.ForceExitBed();
        BedHide2?.ForceExitBed();
        BedHide3?.ForceExitBed();
        InBed1 = InBed2 = InBed3 = false;
        HidingFromHouseEnemy = false;
    }

    private void AdvanceDayOrGameOver()
    {
        LookAtGranny = LookAtGrandpa = lookAtAlligator = false;
        IsJumpscared = false;
        if (Days != null)
            Days.StartNew();
    }
}
