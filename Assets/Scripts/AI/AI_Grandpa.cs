using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using com.ootii.Actors.BoneControllers;

public class AI_Grandpa : MonoBehaviour
{
    [Header("Allies")]
    public AI_Granny Ally;

    [Header("Animation")]
    public Animation Anim;
    public AnimationClip Idle;
    public AnimationClip WalkAnim;
    public AnimationClip JumpscarePlayer;
    public AnimationClip UnderBed;
    public AnimationClip Stunned;
    public AnimationClip Search;
    public AnimationClip Shoot;

    [Header("Attacks")]
    public AudioSource JumpscareHitNM;
    public AudioSource JumpscareBed;
    public AudioSource HitSound;
    public float DistanceJumpscare = 2.1f;
    public bool IsShooting;
    public float TimerShoot;
    public float TimerMaxShoot = 2.8f;

    [Header("Floats")]
    public float Walk_Speed = 2.9f;
    public float Run_Speed = 4.3f;
    public float Walk_Anim = 1.0f;
    public float Run_Anim = 1.3f;

    [Header("Navigation")]
    public NavMeshAgent Agent;
    public Vector3 CurrentTarget;
    public int CurrentWaypoint;
    public List<Transform> Waypoints = new List<Transform>();
    public int WaypointNumb;
    public Transform Player;
    public BoneController BC;
    public Transform PlayerHead;
    public PlayerStatus PlayerStatus;
    public WindowJumping WJ;
    public Furniture Furni;
    public bool UnSeenPlayer;
    public Eyes_Grandpa EnemyVision;
    public bool IsDying;
    public GameObject Shotgun;
    public bool CaughtPlayer;
    public bool IsOpeningDoor;
    public bool IsSearching;
    public bool IsAngry;
    public bool IsFollowingSound;
    public bool IsChasing;
    public bool IsWalking;
    public bool IsIdle;
    public bool dizzy;
    public float timerDizzy;
    public float timerDizzyMax = 4f;
    public GameObject dizzyEffect;
    public float TimerNearNoise;
    public float TimerMaxNoise = 10f;
    public float TimerMaxNewNav = 2f;
    public float TimerChoosing;
    public float SearchTimer;
    public float MaxSearch = 3.5f;
    public AudioSource GrannyVoiceSource;
    public AudioClip[] VoiceLinesEnemy;
    public float DistanceFromNav;
    public float DistanceFromPlayer;
    public bool PlayerClose;
    public float coneAngle = 60f;
    public int rayCount = 5;
    public float DoorDistance = 2.2f;
    public float TimerDoorOpening;
    public float TimerMaxDoor = 0.7f;
    public bool CanOpenClosets;
    public bool InSecurityRoom;
    public float LockedDoorAttempts;
    public AudioClip LockedDoor;
    public AudioClip UnlockDoorSound;
    public TeddyHunt TH;
    public bool blastOn;
    public GameObject NoiseObj;
    public Transform OpenDoorRay;
    public string NoiseObjectTag = "noiseobject_grandpa";
    public BGManager MusicBG;
    public ScreenEffects ScreenEffects;
    public bool TrapPregnant;
    public float TimerDropTrap;
    public float TimerMaxTrap = 25f;
    public float TimerAfterSearchTrap;
    public float TimerAfterSearchTrapMax = 12f;
    public GameObject BearTrap;
    public GameObject BearTrapNM;
    public Transform PointTrap;
    public float MaxTraps = 2f;
    public GameObject[] traps;
    public bool PlacingTrap;
    public bool NeedsToBirthTrap;
    public float DistanceRayPL = 2.2f;
    public Transform RayCheckP;
    public bool PlayerTouchedRay;
    public LayerMask LayerExP;
    public Transform BedCam1;
    public Transform BedCam2;
    public Transform BedCam3;
    public float TimerBedCaught;
    public float MaxBedCaughtTimer = 1.5f;
    public Vector3 PlayerPos;
    public Transform PlayerSpot;
    public EnemyController EC;
    public Paused Pause;
    public AudioSource FootstepS;
    public LayerMask LayerEx;
    public Transform catchTransform;

    private float _voiceTimer;

    private void Start()
    {
        if (Agent == null) Agent = GetComponent<NavMeshAgent>();
        ApplyDifficultySpeeds();
        ChooseWaypoint();
    }

    private void ApplyDifficultySpeeds()
    {
        int diff = Mathf.Clamp(PlayerPrefs.GetInt(GameSettingsKeys.Difficulty, 1), 0, 4);
        switch (diff)
        {
            case 0: Walk_Speed = 2.0f; Run_Speed = 3.0f; break;
            case 1: Walk_Speed = 2.8f; Run_Speed = 4.0f; break;
            case 2: Walk_Speed = 3.4f; Run_Speed = 4.8f; break;
            case 3: Walk_Speed = 4.1f; Run_Speed = 5.9f; break;
            case 4: Walk_Speed = 4.7f; Run_Speed = 6.6f; break;
        }
    }

    private void FixedUpdate()
    {
        if (Paused.IsPaused || IsDying || CaughtPlayer) return;

        if (dizzy)
        {
            timerDizzy += Time.fixedDeltaTime;
            if (Agent != null) Agent.isStopped = true;
            if (timerDizzy >= timerDizzyMax)
            {
                dizzy = false;
                timerDizzy = 0f;
                if (dizzyEffect != null) dizzyEffect.SetActive(false);
                if (Agent != null) Agent.isStopped = false;
            }
            return;
        }

        if (Player == null || Agent == null || !Agent.enabled || !Agent.isOnNavMesh)
            return;

        DistanceFromPlayer = Vector3.Distance(transform.position, Player.position);
        PlayerClose = DistanceFromPlayer <= DistanceJumpscare;

        _voiceTimer += Time.fixedDeltaTime;
        if (_voiceTimer >= 11f)
        {
            _voiceTimer = 0f;
            SpeakEnemy();
        }

        HandleDoorCheck();

        if (IsChasing && PlayerClose && PlayerStatus != null && !PlayerStatus.Killed)
        {
            if (PlayerStatus.HidingFromHouseEnemy)
            {
                if (PlayerStatus.InBed1 || PlayerStatus.InBed2 || PlayerStatus.InBed3)
                {
                    TimerBedCaught += Time.fixedDeltaTime;
                    if (TimerBedCaught >= MaxBedCaughtTimer)
                    {
                        CaughtPlayer = true;
                        Agent.isStopped = true;
                        PlayClip(UnderBed, 1f);
                        if (JumpscareBed != null) JumpscareBed.Play();
                        PlayerStatus.GrandpaCaughtYouBed();
                    }
                }
            }
            else
            {
                StartCoroutine(SmackTimer());
                return;
            }
        }

        // Shotgun attack when spotting player from medium range
        if (IsChasing && !IsShooting && EnemyVision != null && EnemyVision.Seeing &&
            !PlayerStatus.HidingFromHouseEnemy && DistanceFromPlayer > 3.2f && DistanceFromPlayer < 18f)
        {
            TimerShoot += Time.fixedDeltaTime;
            if (TimerShoot >= TimerMaxShoot)
            {
                TimerShoot = 0f;
                StartCoroutine(ShotgunFinishShot());
            }
        }

        if (IsShooting)
        {
            Agent.isStopped = true;
            LookAtThings(Player.gameObject, 10f);
            return;
        }

        if (IsChasing && !PlayerStatus.HidingFromHouseEnemy)
        {
            Agent.speed = IsAngry ? Run_Speed * 1.15f : Run_Speed;
            Agent.isStopped = false;
            Agent.SetDestination(Player.position);
            PlayClip(WalkAnim, Run_Anim);
        }
        else if (IsFollowingSound)
        {
            TimerNearNoise += Time.fixedDeltaTime;
            Agent.speed = Walk_Speed * 1.1f;
            Agent.isStopped = false;
            Agent.SetDestination(CurrentTarget);
            PlayClip(WalkAnim, Walk_Anim);

            if ((!Agent.pathPending && Agent.remainingDistance <= 1.2f) || TimerNearNoise >= TimerMaxNoise)
            {
                IsFollowingSound = false;
                TimerNearNoise = 0f;
                IsSearching = true;
                SearchTimer = 0f;
            }
        }
        else if (IsSearching)
        {
            Agent.isStopped = true;
            PlayClip(Search, 1f);
            SearchTimer += Time.fixedDeltaTime;
            if (SearchTimer >= MaxSearch)
            {
                IsSearching = false;
                SearchTimer = 0f;
                Agent.isStopped = false;
                ChooseWaypoint();
            }
        }
        else
        {
            Agent.speed = IsAngry ? Run_Speed : Walk_Speed;
            Agent.isStopped = false;
            PlayClip(WalkAnim, Walk_Anim);
            if (!Agent.pathPending && Agent.remainingDistance <= 1.3f)
            {
                TimerChoosing += Time.fixedDeltaTime;
                if (TimerChoosing >= 0.4f)
                {
                    TimerChoosing = 0f;
                    ChooseWaypoint();
                }
            }
        }
    }

    private void HandleDoorCheck()
    {
        Transform rayOrigin = OpenDoorRay != null ? OpenDoorRay : transform;
        if (Physics.Raycast(rayOrigin.position, rayOrigin.forward, out RaycastHit hit, DoorDistance, LayerEx.value != 0 ? LayerEx : ~0))
        {
            var door = hit.collider.GetComponentInParent<DoorLogic>();
            if (door != null && door.Closed)
            {
                if (!door.Locked) door.OpenAction();
                else door.EnemyOpeningFromLockState();
            }
        }
    }

    public void BlastedOffSoul()
    {
        if (EC != null) EC.GrandpaDeathS(0, false);
    }

    public void HitWithStone(bool effectOn)
    {
        if (IsDying) return;
        dizzy = true;
        timerDizzy = 0f;
        if (dizzyEffect != null) dizzyEffect.SetActive(effectOn);
        PlayClip(Stunned, 1f);
    }

    public void DeadDisable()
    {
        IsDying = true;
        IsChasing = false;
        if (Agent != null && Agent.isOnNavMesh) Agent.isStopped = true;
        gameObject.SetActive(false);
    }

    public void StopAI()
    {
        IsChasing = false;
        IsFollowingSound = false;
        IsSearching = false;
        if (Agent != null && Agent.isOnNavMesh) Agent.isStopped = true;
        PlayClip(Idle, 1f);
    }

    public void ResetAIDecision()
    {
        CaughtPlayer = false;
        IsDying = false;
        dizzy = false;
        IsShooting = false;
        IsChasing = false;
        IsFollowingSound = false;
        IsSearching = false;
        if (Agent != null && Agent.isOnNavMesh) Agent.isStopped = false;
        ChooseWaypoint();
    }

    private IEnumerator ShotgunFinishShot()
    {
        IsShooting = true;
        PlayClip(Shoot, 1f);
        yield return new WaitForSeconds(0.45f);
        var sl = GetComponentInChildren<ShootLogic>();
        sl?.Shoot();
        yield return new WaitForSeconds(0.65f);
        IsShooting = false;
        if (Agent != null && Agent.isOnNavMesh && !IsDying) Agent.isStopped = false;
    }

    public void ChaseAction()
    {
        IsChasing = true;
        IsFollowingSound = false;
        IsSearching = false;
    }

    public void StopChase()
    {
        IsChasing = false;
        IsSearching = true;
        SearchTimer = 0f;
    }

    public void LookAtThings(GameObject ThatThing, float RotateSpeed)
    {
        if (ThatThing == null) return;
        Vector3 dir = ThatThing.transform.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * RotateSpeed);
    }

    public void SpeakEnemy()
    {
        if (GrannyVoiceSource == null || VoiceLinesEnemy == null || VoiceLinesEnemy.Length == 0 || GrannyVoiceSource.isPlaying)
            return;
        AudioClip c = VoiceLinesEnemy[Random.Range(0, VoiceLinesEnemy.Length)];
        if (c != null) GrannyVoiceSource.PlayOneShot(c);
    }

    public void MurderNoiseObjs()
    {
        foreach (var go in GameObject.FindGameObjectsWithTag("noiseobject_grandpa"))
            Destroy(go);
    }

    public void ResetCertainTimer()
    {
        TimerNearNoise = 0f;
        SearchTimer = 0f;
    }

    public void ChooseWaypoint()
    {
        if (Waypoints == null || Waypoints.Count == 0 || Agent == null || !Agent.isOnNavMesh) return;
        CurrentWaypoint = Random.Range(0, Waypoints.Count);
        Transform wp = Waypoints[CurrentWaypoint];
        if (wp != null)
        {
            CurrentTarget = wp.position;
            Agent.SetDestination(CurrentTarget);
        }
    }

    private IEnumerator SmackTimer()
    {
        CaughtPlayer = true;
        if (Agent != null && Agent.isOnNavMesh) Agent.isStopped = true;
        LookAtThings(Player.gameObject, 25f);
        PlayClip(JumpscarePlayer, 1f);
        if (JumpscareHitNM != null) JumpscareHitNM.Play();
        if (HitSound != null) HitSound.Play();
        PlayerStatus.GrandpaCaughtYou();
        yield return new WaitForSeconds(2.3f);
    }

    private void OnTriggerStay(Collider other)
    {
        if (IsDying || CaughtPlayer || IsChasing) return;
        if (other.CompareTag("noiseobject_grandpa") || other.CompareTag("Noice"))
        {
            IsFollowingSound = true;
            IsSearching = false;
            CurrentTarget = other.transform.position;
            TimerNearNoise = 0f;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
            TimerBedCaught = 0f;
    }

    public void SetNewBoneControllerStare(Transform t)
    {
        var headLook = GetComponent<HeadLookController>();
        if (headLook != null) headLook.target = t;
    }

    private void PlayClip(AnimationClip clip, float speed)
    {
        if (Anim == null || clip == null) return;
        if (!Anim.IsPlaying(clip.name))
        {
            Anim[clip.name].speed = speed;
            Anim.CrossFade(clip.name, 0.15f);
        }
    }
}
