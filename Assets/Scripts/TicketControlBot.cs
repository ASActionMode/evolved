using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class TicketControlBot : MonoBehaviour
{
    [Header("Core")]
    public Transform idlePoint;
    public NavMeshAgent agent;
    public PlayerStatus PS;

    [Header("Patrol Logic / Death / Hunt")]
    public bool travelBack;
    public bool hunting;
    public bool alert;
    public float blowsStruck;
    public bool dead;
    public bool gaveTicket;
    public bool ticketStartedAction;
    public bool ticketTravel;
    public GameObject smokeDeath1;
    public GameObject smokeDeath2;
    public GameObject smokeDeath3;
    public GameObject lampObject;
    public float huntingTimer;
    public float huntTimerMax = 12f;
    public float timerFadeTravel;
    public float timerFadeMaxTravel = 4f;
    public float timerAlert;
    public float timerAlertMax = 3f;
    public Transform player;
    public Transform playerHead;
    public Animation headUnitAnim;
    public GameObject doorActivator;
    public GameObject triggerNoisy;
    public GameObject smokeParticlesFlyOff;

    [Header("Vision")]
    public Transform sight1;
    public Transform sight2;
    public LayerMask layersRay;

    [Header("Helpful")]
    public Transform activatePoint;
    public RegPuzzle actionDoorActivatorTrains;
    public GameObject ticketTrain;

    [Header("SFX")]
    public GameObject patrolSFX;
    public GameObject alarmSFX;
    public GameObject ticketSFX;
    public AudioClip robotDefeat;
    public bool fadingPatrolSFX;
    public bool alarmSoundedOnce;
    public Transform SPNoisy;
    public GameObject noisyGrandpa;
    public GameObject noisyGranny;

    private const int RobotNavMeshAreaMask = 1 << 3;

    private float _alarmTimer;
    private AudioSource _patrolAudio;
    private AudioSource _alarmAudio;
    private NavMeshPath _chasePath;
    private bool _verifiedAreaMask;
    private Transform _robotAreaTransform;

    private void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (agent != null) agent.areaMask = RobotNavMeshAreaMask;
        var areaObj = GameObject.Find("NavMeshAreaRobot");
        if (areaObj != null) _robotAreaTransform = areaObj.transform;
        if (huntTimerMax < 4f) huntTimerMax = 8f;
        EnsureOnNavMesh();
        if (headUnitAnim != null && headUnitAnim.GetClip("RobotHeadSpin") != null)
            headUnitAnim.Play("RobotHeadSpin");
        if (patrolSFX != null)
        {
            _patrolAudio = patrolSFX.GetComponent<AudioSource>();
            if (_patrolAudio != null)
            {
                _patrolAudio.loop = true;
                _patrolAudio.volume = 0f;
            }
        }
        if (alarmSFX != null)
            _alarmAudio = alarmSFX.GetComponent<AudioSource>();
        SetDoorActivatorPickable(false);
    }

    private bool EnsureOnNavMesh()
    {
        if (agent == null || dead) return false;
        if (_chasePath == null) _chasePath = new NavMeshPath();

        if (agent.enabled && agent.isOnNavMesh)
            return true;

        bool found =
            (idlePoint != null && NavMesh.SamplePosition(idlePoint.position, out NavMeshHit hit, 20f, RobotNavMeshAreaMask)) ||
            (idlePoint != null && NavMesh.SamplePosition(idlePoint.position, out hit, 20f, NavMesh.AllAreas)) ||
            NavMesh.SamplePosition(transform.position, out hit, 16f, RobotNavMeshAreaMask) ||
            NavMesh.SamplePosition(transform.position, out hit, 16f, NavMesh.AllAreas);

        if (!found) return false;

        if (hit.mask != 0)
            agent.areaMask = hit.mask;

        transform.position = hit.position;
        if (idlePoint != null) transform.rotation = idlePoint.rotation;
        if (!agent.enabled) agent.enabled = true;
        agent.updatePosition = true;
        agent.updateRotation = true;
        if (agent.speed <= 0.1f) agent.speed = 3.5f;
        if (agent.isOnNavMesh)
        {
            agent.Warp(hit.position);
            agent.isStopped = false;
        }
        return agent.isOnNavMesh;
    }

    private readonly RaycastHit[] _sightHitBuffer = new RaycastHit[16];
    private float _nextChaseRepathTime;
    private Vector3 _lastChaseTargetPos;
    private Vector3 _cachedChaseDest;

    private Vector3 ResolveChaseDestination(Vector3 targetPos)
    {
        if (Time.unscaledTime < _nextChaseRepathTime &&
            (_lastChaseTargetPos - targetPos).sqrMagnitude < 0.16f &&
            _cachedChaseDest != Vector3.zero)
        {
            return _cachedChaseDest;
        }

        if (_chasePath == null) _chasePath = new NavMeshPath();

        if (NavMesh.SamplePosition(targetPos, out NavMeshHit navHit, 25f, agent.areaMask) &&
            NavMesh.CalculatePath(transform.position, navHit.position, agent.areaMask, _chasePath) &&
            _chasePath.status == NavMeshPathStatus.PathComplete)
        {
            _lastChaseTargetPos = targetPos;
            _cachedChaseDest = navHit.position;
            _nextChaseRepathTime = Time.unscaledTime + 0.15f;
            return navHit.position;
        }

        return transform.position;
    }

    private void SetDoorActivatorPickable(bool pickable)
    {
        if (doorActivator == null) return;
        foreach (var col in doorActivator.GetComponentsInChildren<Collider>(true))
            col.enabled = pickable;
    }

    public void GiveTicket()
    {
        if (dead || gaveTicket) return;
        gaveTicket = true;
        hunting = false;
        alert = false;
    }

    private void Update()
    {
        if (Paused.IsPaused || dead) return;
        EnsureOnNavMesh();

        if (PS != null && PS.HasTrainTicket && !gaveTicket && !ticketStartedAction && player != null &&
            Vector3.Distance(transform.position, player.position) <= 2.4f)
        {
            PS.ConsumeTrainTicket();
            GiveTicket();
            return;
        }

        if (gaveTicket && !ticketStartedAction)
        {
            ticketStartedAction = true;
            StartCoroutine(ActivateTicket());
            return;
        }

        if (ticketTravel || ticketStartedAction) return;

        if (PS != null && (PS.Killed || PS.IsJumpscared || PS.HidingFromHouseEnemy))
        {
            hunting = false;
            alert = false;
        }

        bool insideRobotBounds = true;
        if (_robotAreaTransform != null && player != null)
        {
            Vector3 localPlayer = _robotAreaTransform.InverseTransformPoint(player.position);
            insideRobotBounds = Mathf.Abs(localPlayer.x) <= 4.7f &&
                                Mathf.Abs(localPlayer.z) <= 22.5f &&
                                Mathf.Abs(localPlayer.y) <= 2.5f;
        }
        bool playerOnSubwayNavMesh = player != null && agent != null && NavMesh.SamplePosition(player.position, out _, 1.5f, agent.areaMask);
        bool inTrainArea = insideRobotBounds && playerOnSubwayNavMesh && (idlePoint == null || (Mathf.Abs(player.position.y - idlePoint.position.y) <= 1.8f && Vector3.Distance(idlePoint.position, player.position) <= 16f));
        bool seesPlayer = CheckVision();
        bool nearPlayer = player != null && Vector3.Distance(transform.position, player.position) <= 7f;
        if (inTrainArea && (seesPlayer || nearPlayer) && PS != null && !PS.HidingFromHouseEnemy && !PS.Killed && !PS.IsJumpscared)
        {
            hunting = true;
            travelBack = false;
            huntingTimer = huntTimerMax;
        }

        if (hunting && player != null && agent != null && agent.isOnNavMesh)
        {
            if (!inTrainArea)
            {
                hunting = false;
                travelBack = true;
            }
            else
            {
                float distToPlayer = Vector3.Distance(transform.position, player.position);
                if (distToPlayer <= 2.4f)
                {
                    agent.isStopped = true;
                    if (!alarmSoundedOnce)
                    {
                        alarmSoundedOnce = true;
                        StartCoroutine(AlertActivate());
                        StartCoroutine(AlarmSound());
                    }
                }
                else
                {
                    Vector3 chaseDest = ResolveChaseDestination(player.position);
                    agent.isStopped = false;
                    if (!agent.hasPath || (agent.destination - chaseDest).sqrMagnitude > 0.1f)
                        agent.SetDestination(chaseDest);
                }
                if (!seesPlayer && !nearPlayer)
                {
                    huntingTimer -= Time.deltaTime;
                    if (huntingTimer <= 0f)
                    {
                        hunting = false;
                        travelBack = true;
                    }
                }
            }
        }
        else if (travelBack && idlePoint != null && agent != null && agent.isOnNavMesh)
        {
            Vector3 backDest = ResolveChaseDestination(idlePoint.position);
            agent.isStopped = false;
            if (!agent.hasPath || (agent.destination - backDest).sqrMagnitude > 0.1f)
                agent.SetDestination(backDest);
            if (!agent.pathPending && agent.remainingDistance <= 0.6f)
            {
                travelBack = false;
                alarmSoundedOnce = false;
            }
        }

        UpdatePatrolAudio(hunting || travelBack || ticketTravel);

        if (_alarmTimer > 0f)
            _alarmTimer -= Time.deltaTime;
    }

    private void UpdatePatrolAudio(bool moving)
    {
        if (_patrolAudio == null && patrolSFX != null)
            _patrolAudio = patrolSFX.GetComponent<AudioSource>();
        if (_patrolAudio == null) return;

        if (moving)
        {
            if (patrolSFX != null && !patrolSFX.activeSelf) patrolSFX.SetActive(true);
            if (!_patrolAudio.isPlaying) _patrolAudio.Play();
            _patrolAudio.volume = Mathf.MoveTowards(_patrolAudio.volume, 1f, Time.deltaTime * 2.5f);
            fadingPatrolSFX = false;
        }
        else
        {
            _patrolAudio.volume = Mathf.MoveTowards(_patrolAudio.volume, 0f, Time.deltaTime * 1.5f);
            fadingPatrolSFX = _patrolAudio.volume > 0.01f;
            if (_patrolAudio.volume <= 0.01f && _patrolAudio.isPlaying)
                _patrolAudio.Stop();
        }
    }

    private bool CheckVision()
    {
        if (playerHead == null) return false;
        return CheckSingleSight(sight1) || CheckSingleSight(sight2);
    }

    private bool CheckSingleSight(Transform origin)
    {
        if (origin == null || playerHead == null) return false;
        Vector3 dir = playerHead.position - origin.position;
        float dist = dir.magnitude;
        if (dist > 18f || dist < 0.01f) return false;
        if (Vector3.Angle(origin.forward, dir) > 75f) return false;

        int mask = layersRay.value != 0 ? layersRay.value : ~0;
        int hitCount = Physics.RaycastNonAlloc(origin.position, dir / dist, _sightHitBuffer, dist, mask, QueryTriggerInteraction.Ignore);
        if (hitCount == 0) return true;

        float closestDist = float.MaxValue;
        Transform closestTransform = null;
        Collider closestCollider = null;
        for (int i = 0; i < hitCount; i++)
        {
            Transform ht = _sightHitBuffer[i].transform;
            if (ht == null || ht.IsChildOf(transform)) continue;
            if (_sightHitBuffer[i].distance < closestDist)
            {
                closestDist = _sightHitBuffer[i].distance;
                closestTransform = ht;
                closestCollider = _sightHitBuffer[i].collider;
            }
        }
        if (closestTransform == null) return true;
        if (closestTransform == playerHead ||
            (player != null && (closestTransform == player || closestTransform.IsChildOf(player))) ||
            (closestCollider != null && closestCollider.CompareTag("Player")))
            return true;
        return false;
    }

    public void SilentButDeadly()
    {
        StartCoroutine(TicketInsertionRobo());
    }

    public void DeathUponRobot()
    {
        if (dead) return;
        blowsStruck += 1f;
        dead = true;
        hunting = false;
        alert = false;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        if (headUnitAnim != null && headUnitAnim.GetClip("RobotHeadBlow") != null)
            headUnitAnim.Play("RobotHeadBlow");
        if (smokeDeath1 != null) smokeDeath1.SetActive(true);
        if (smokeDeath2 != null) smokeDeath2.SetActive(true);
        if (smokeDeath3 != null) smokeDeath3.SetActive(true);
        if (smokeParticlesFlyOff != null) smokeParticlesFlyOff.SetActive(true);
        if (lampObject != null) lampObject.SetActive(false);
        if (patrolSFX != null) patrolSFX.SetActive(false);
        if (alarmSFX != null) alarmSFX.SetActive(false);
        if (doorActivator != null)
        {
            doorActivator.transform.SetParent(null, true);
            doorActivator.layer = 7; // Item layer so PickRay can detect and pick it up
            doorActivator.SetActive(true);
            SetDoorActivatorPickable(true);

            var outline = doorActivator.GetComponent<OutlineCheck>();
            if (outline != null) outline.enabled = true;

            if (!doorActivator.TryGetComponent<Rigidbody>(out var rb))
                rb = doorActivator.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.constraints = RigidbodyConstraints.None;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
            Vector3 dropDir = (transform.forward + Vector3.up * 0.75f).normalized;
            rb.AddForce(dropDir * 2.2f, ForceMode.VelocityChange);
        }
        if (robotDefeat != null) AudioSource.PlayClipAtPoint(robotDefeat, transform.position);
    }

    private IEnumerator ActivateTicket()
    {
        ticketTravel = true;
        if (ticketSFX != null) ticketSFX.SetActive(true);
        if (agent != null && agent.isOnNavMesh && activatePoint != null)
        {
            Vector3 targetPos = activatePoint.position;
            if (NavMesh.SamplePosition(activatePoint.position, out NavMeshHit hit, 4f, agent.areaMask))
                targetPos = hit.position;
            else if (NavMesh.SamplePosition(activatePoint.position, out hit, 6f, NavMesh.AllAreas))
                targetPos = hit.position;

            agent.isStopped = false;
            agent.speed = Mathf.Max(agent.speed, 3.5f);
            agent.SetDestination(targetPos);

            float timeout = 8f;
            while (timeout > 0f && agent.isOnNavMesh && (agent.pathPending || agent.remainingDistance > 0.75f))
            {
                timeout -= Time.deltaTime;
                yield return null;
            }
            if (agent.isOnNavMesh) agent.isStopped = true;
        }
        yield return StartCoroutine(TicketInsertionRobo());
    }

    private IEnumerator TicketInsertionRobo()
    {
        if (ticketTrain != null)
        {
            ticketTrain.SetActive(true);
            var anim = ticketTrain.GetComponent<Animation>();
            if (anim != null) anim.Play();
        }
        yield return new WaitForSeconds(1.2f);
        if (doorActivator != null)
        {
            SetDoorActivatorPickable(false);
            doorActivator.SetActive(false);
        }
        if (actionDoorActivatorTrains != null && actionDoorActivatorTrains.enabled && !actionDoorActivatorTrains.performedAction)
        {
            actionDoorActivatorTrains.performedAction = true;
            actionDoorActivatorTrains.enabled = false;
            var insertAudio = actionDoorActivatorTrains.GetComponent<AudioSource>();
            if (insertAudio != null) insertAudio.Play();

            if (actionDoorActivatorTrains.isTimed)
                yield return new WaitForSeconds(Mathf.Max(0.1f, actionDoorActivatorTrains.timerEventTimed));
            actionDoorActivatorTrains.timedEvent?.Invoke();
        }
        ticketTravel = false;
        travelBack = true;
    }

    private IEnumerator AlertActivate()
    {
        alert = true;
        if (SPNoisy != null)
        {
            SoundTrigger.SpawnNoise(noisyGranny, SPNoisy.position, Quaternion.identity);
            SoundTrigger.SpawnNoise(noisyGrandpa, SPNoisy.position, Quaternion.identity);
        }
        else if (triggerNoisy != null)
        {
            triggerNoisy.SetActive(true);
        }
        yield return new WaitForSeconds(Mathf.Max(1f, timerAlertMax));
        alert = false;
    }

    private IEnumerator AlarmSound()
    {
        if (_alarmAudio == null && alarmSFX != null)
            _alarmAudio = alarmSFX.GetComponent<AudioSource>();

        if (alarmSFX != null && !alarmSFX.activeSelf)
            alarmSFX.SetActive(true);

        if (_alarmAudio != null)
        {
            _alarmAudio.enabled = true;
            _alarmAudio.volume = 1f;
            _alarmAudio.Play();
        }
        yield return new WaitForSeconds(4f);
        if (_alarmAudio != null && _alarmAudio.isPlaying)
            _alarmAudio.Stop();
    }
}
