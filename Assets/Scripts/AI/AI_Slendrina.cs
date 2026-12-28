using UnityEngine;
using UnityEngine.AI;
using Granny3OSP.UI;

public class AI_Slendrina : MonoBehaviour
{
    [Header("Main Components")]
    public NavMeshAgent Agent;
    public Transform SlendrinaTransform;
    public Renderer SlendrinaMesh;
    public Camera CameraPlayer;
    public PlayerStatus PS;
    public float NearDis = 4f;
    public float FarDis = 16f;
    public int Attemps = 10;
    public int NavMeshAreaMask = NavMesh.AllAreas;
    public Vector3 normalExtent = new Vector3(0.5f, 1f, 0.5f);
    public Vector3 easierExtent = new Vector3(0.3f, 0.8f, 0.3f);
    public Vector3 normalCenter;
    public Vector3 easierCenter;

    [Header("Wandering")]
    public float WanderSpeed = 1.6f;
    public float DistanceFromPlayerSpawn = 8f;
    public bool PathingToPlayer;
    public Transform SPPlayerBack;

    [Header("Positioning")]
    public Vector3 StartPosV;
    public Transform StartPos;
    public Transform LookAtPoint;
    public Transform LookRayCast;
    public Transform LookRayCast2;
    public Transform LookRayCast3;
    public GameObject CamPivot;
    public Transform PlayerTransform;
    public MobileFPS FPS;
    public Transform HeadPL;

    [Header("Values")]
    public float Health = 100f;
    public float DamageSpeed = 28f;
    public bool PlayerCaughtAttention;
    public bool IsRenderingSlendrina;
    public bool SlendrinaTouchesPlayer;
    public LayerMask LayersRay;
    public bool Travel;
    public float TimerTeleport;
    public float TimerMaxTeleport = 18f;
    public float TimerIdle;
    public float TimerMaxIdle = 25f;
    public bool canAttack = true;
    public float lookAtSpeed = 6f;

    [Header("Audio")]
    public AudioSource SawSource;
    public AudioSource SlendrinaHunts;
    public AudioClip StareFar;
    public AudioClip StareNear;
    public float CloseDistance = 5.5f;
    public float TeleportAwayDistance = 2.2f;

    [Header("UI")]
    public float BorderBloodValue;
    public float SpeedBorderFade = 0.5f;
    public float SpeedLookingFade = 1.15f;
    public float SpeedBorderFadeGo = 0.35f;
    public float SpeedLookingFadeGo = 0.75f;

    [Header("Others")]
    public EnemyController EC;
    public FallingHolder Fall;
    public Animation ShakeAnim;
    public DoorLogic prisonerDoor;
    public Days Days;
    public BGManager BGM;

    public static float CurrentBloodAlpha { get; private set; }

    private bool _staredKilled;
    private float _lookAwayTimer;
    private float _caughtDistance;
    private ShakeReset _shakeReset;
    private CribTrigger _cribTrigger;

    private void Awake()
    {
        if (ShakeAnim != null)
            _shakeReset = ShakeAnim.GetComponent<ShakeReset>();
        _cribTrigger = FindFirstObjectByType<CribTrigger>();
    }

    private void Start()
    {
        if (StartPos != null)
            StartPosV = StartPos.position;
        else
            StartPosV = transform.position;

        if (!GameSettingsKeys.GetBool(GameSettingsKeys.SlendrinaEnabled, true))
        {
            gameObject.SetActive(false);
            return;
        }

        if (Agent != null)
        {
            Agent.speed = WanderSpeed;
            Agent.areaMask = NavMeshAreaMask != 0 ? NavMeshAreaMask : NavMesh.AllAreas;
        }
        EnsureRenderersVisible();
        Health = 100f;
    }

    private void EnsureRenderersVisible()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r == null) continue;
            r.enabled = true;
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null) continue;
                Color c = m.color;
                if (c.a < 0.1f)
                {
                    c.a = m.name.IndexOf("Hair", System.StringComparison.OrdinalIgnoreCase) >= 0 ? 0.37f : 1f;
                    m.color = c;
                }
            }
        }
    }

    private void Update()
    {
        if (Paused.IsPaused || _staredKilled) return;

        if (_cribTrigger != null && (_cribTrigger.slendrinaActive || _cribTrigger.HasVanished))
        {
            canAttack = false;
            if (SawSource != null && SawSource.isPlaying) SawSource.Stop();
            StopLookShake();
            BorderBloodValue = 0f;
            PushBloodAlpha();
            enabled = false;
            return;
        }

        if (!GameSettingsKeys.GetBool(GameSettingsKeys.SlendrinaEnabled, true))
        {
            DisappearLogic(true);
            return;
        }

        if (Days != null && Days.WakingUp)
        {
            DisappearLogic(true);
            return;
        }

        if (PS != null && (PS.Killed || PS.IsJumpscared))
        {
            DisappearLogic(true);
            return;
        }

        if (PS != null && PS.HidingFromHouseEnemy)
        {
            FadeBloodOut();
            DisappearLogic(false);
            return;
        }

        if (PlayerTransform == null || CameraPlayer == null || SlendrinaMesh == null) return;

        float dist = Vector3.Distance(transform.position, PlayerTransform.position);
        float effectiveFarDis = Mathf.Min(FarDis > 0f ? FarDis : 20f, 22f);
        bool inFrustum = dist <= effectiveFarDis && IsInFrontOfCamera() && CameraRenderSlendrina(SlendrinaMesh, CameraPlayer);
        bool lineOfSight = false;

        if (inFrustum && HeadPL != null)
        {
            lineOfSight = HasClearRay(LookRayCast) || HasClearRay(LookRayCast2) || HasClearRay(LookRayCast3);
        }

        IsRenderingSlendrina = inFrustum && lineOfSight;

        Vector3 flatLook = PlayerTransform.position - transform.position;
        flatLook.y = 0f;
        if (flatLook.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatLook), Time.deltaTime * 5f);

        if (IsRenderingSlendrina)
        {
            if (!PlayerCaughtAttention)
            {
                PlayerCaughtAttention = true;
                _caughtDistance = dist;
            }
            _lookAwayTimer = 0f;

            // If player actively backed/moved away after triggering her jumpscare, banish her cleanly
            if (dist >= _caughtDistance + 3.0f || dist > CloseDistance + 3.0f)
            {
                DisappearLogic(false);
                return;
            }

            if (Agent != null && Agent.isOnNavMesh) Agent.isStopped = true;

            float dmg = dist <= CloseDistance ? DamageSpeed * 1.4f : DamageSpeed;
            Health -= Time.deltaTime * dmg;
            BorderBloodValue = Mathf.MoveTowards(BorderBloodValue, 1f, Time.deltaTime * SpeedLookingFade);

            if (SawSource != null && !SawSource.isPlaying)
            {
                SawSource.clip = dist <= CloseDistance ? StareNear : StareFar;
                if (SawSource.clip != null) SawSource.Play();
            }

            PlayLookShake();

            if (Health <= 0f && canAttack && PS != null && DamageSpeed > 0f)
            {
                _staredKilled = true;
                StopLookShake();
                if (SlendrinaHunts != null) SlendrinaHunts.Play();
                PS.NormalDeath(false);
            }
        }
        else
        {
            if (SawSource != null && SawSource.isPlaying) SawSource.Stop();
            StopLookShake();
            Health = Mathf.MoveTowards(Health, 100f, Time.deltaTime * 25f);
            FadeBloodOut();

            if (PlayerCaughtAttention)
            {
                _lookAwayTimer += Time.deltaTime;
                if (_lookAwayTimer >= 0.25f || dist >= _caughtDistance + 2.5f)
                {
                    DisappearLogic(false);
                    return;
                }
            }
            else
            {
                TimerTeleport += Time.deltaTime;
                if (TimerTeleport >= TimerMaxTeleport)
                {
                    TimerTeleport = 0f;
                    Teleport();
                }
                else if (Travel && Agent != null && Agent.isOnNavMesh)
                {
                    Agent.isStopped = false;
                    if (!Agent.pathPending && Agent.remainingDistance <= 0.6f)
                        KeepDistanceManual(DistanceFromPlayerSpawn);
                }
            }
        }

        if (PS != null && dist <= TeleportAwayDistance && !IsRenderingSlendrina)
            DisappearLogic(false);

        PushBloodAlpha();
    }

    private void PlayLookShake()
    {
        if (ShakeAnim == null) return;
        if (ShakeAnim.GetClip("LookAtSlendrina") != null)
        {
            if (!ShakeAnim.IsPlaying("LookAtSlendrina"))
                ShakeAnim.Play("LookAtSlendrina");
        }
        else if (!ShakeAnim.isPlaying)
        {
            ShakeAnim.Play();
        }
    }

    private void StopLookShake()
    {
        if (ShakeAnim != null && ShakeAnim.IsPlaying("LookAtSlendrina"))
        {
            ShakeAnim.Stop("LookAtSlendrina");
            if (_shakeReset == null) _shakeReset = ShakeAnim.GetComponent<ShakeReset>();
            _shakeReset?.ResetLogic();
        }
    }

    private void FadeBloodOut()
    {
        float fadeSpeed = SpeedBorderFadeGo > 0f ? Mathf.Max(SpeedBorderFadeGo, 0.5f) : 0.5f;
        BorderBloodValue = Mathf.MoveTowards(BorderBloodValue, 0f, Time.deltaTime * fadeSpeed);
    }

    private void PushBloodAlpha()
    {
        CurrentBloodAlpha = Mathf.Clamp01(BorderBloodValue);
        GameHUDController.Instance?.SetSlendrinaBloodAlpha(Mathf.Max(CurrentBloodAlpha, AI_Slender.CurrentBloodAlpha));
    }

    private bool IsInFrontOfCamera()
    {
        if (CameraPlayer == null) return false;
        Vector3 targetPos = LookAtPoint != null ? LookAtPoint.position : transform.position + Vector3.up * 1.2f;
        Vector3 toTarget = (targetPos - CameraPlayer.transform.position).normalized;
        return Vector3.Dot(CameraPlayer.transform.forward, toTarget) > 0.15f;
    }

    private bool HasClearRay(Transform origin)
    {
        if (origin == null || HeadPL == null) return false;
        Vector3 dir = HeadPL.position - origin.position;
        if (Physics.Raycast(origin.position, dir.normalized, out RaycastHit hit, dir.magnitude, LayersRay, QueryTriggerInteraction.Ignore))
            return hit.transform == PlayerTransform || (PlayerTransform != null && hit.transform.IsChildOf(PlayerTransform));
        return true;
    }

    private readonly Plane[] _frustumPlanes = new Plane[6];

    private bool CameraRenderSlendrina(Renderer MeshE, Camera Player)
    {
        if (MeshE == null || Player == null) return false;
        GeometryUtility.CalculateFrustumPlanes(Player, _frustumPlanes);
        return GeometryUtility.TestPlanesAABB(_frustumPlanes, MeshE.bounds);
    }

    public void EnemySpawn()
    {
        _staredKilled = false;
        Health = 100f;
        canAttack = true;
        Teleport();
    }

    public void ReturnIdle()
    {
        DisappearLogic();
    }

    public void DisappearLogic() => DisappearLogic(true);

    private void DisappearLogic(bool resetBlood)
    {
        _staredKilled = false;
        PlayerCaughtAttention = false;
        IsRenderingSlendrina = false;
        _lookAwayTimer = 0f;
        TimerTeleport = 0f;
        Health = 100f;
        if (SawSource != null && SawSource.isPlaying) SawSource.Stop();
        StopLookShake();
        if (resetBlood) BorderBloodValue = 0f;
        PushBloodAlpha();
        if (Agent != null && Agent.isOnNavMesh)
        {
            Agent.ResetPath();
            Agent.Warp(StartPos != null ? StartPos.position : StartPosV);
        }
        else
        {
            transform.position = StartPos != null ? StartPos.position : StartPosV;
        }
    }

    private void OnDisable()
    {
        StopLookShake();
        CurrentBloodAlpha = 0f;
    }

    public void KeepDistanceManual(float desiredDistance)
    {
        if (PlayerTransform == null || Agent == null || !Agent.isOnNavMesh) return;
        for (int i = 0; i < Attemps; i++)
        {
            Vector3 dir = Random.insideUnitSphere;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) continue;
            Vector3 candidate = PlayerTransform.position + dir.normalized * desiredDistance;
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 4f, NavMeshAreaMask != 0 ? NavMeshAreaMask : NavMesh.AllAreas))
            {
                Agent.SetDestination(hit.position);
                return;
            }
        }
    }

    public void Teleport()
    {
        if (PlayerTransform == null)
        {
            transform.position = StartPos != null ? StartPos.position : StartPosV;
            return;
        }

        float spawnRadius = Mathf.Clamp(DistanceFromPlayerSpawn, 7f, 16f);
        for (int i = 0; i < Mathf.Max(8, Attemps); i++)
        {
            Vector2 ring = Random.insideUnitCircle.normalized * Random.Range(7f, spawnRadius);
            Vector3 target = PlayerTransform.position + new Vector3(ring.x, 0f, ring.y);
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 5f, NavMesh.AllAreas))
            {
                if (Vector3.Distance(hit.position, PlayerTransform.position) < 6f) continue;
                if (Mathf.Abs(hit.position.y - PlayerTransform.position.y) > 3f) continue;

                WarpTo(hit.position);
                Health = 100f;
                PlayerCaughtAttention = false;
                _lookAwayTimer = 0f;
                TimerTeleport = 0f;
                return;
            }
        }

        transform.position = StartPos != null ? StartPos.position : StartPosV;
    }

    private void WarpTo(Vector3 pos)
    {
        if (Agent != null && Agent.isOnNavMesh)
            Agent.Warp(pos);
        else
            transform.position = pos;
    }
}
