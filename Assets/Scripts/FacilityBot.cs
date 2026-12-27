using UnityEngine;
using UnityEngine.AI;

public class FacilityBot : MonoBehaviour
{
    [Header("Core")]
    public Transform idlePoint;
    public NavMeshAgent agent;
    public PlayerStatus PS;

    [Header("Patrol Logic / Death / Hunt")]
    public bool travelBack;
    public bool hunting;
    public bool dead;
    public GameObject lampObject;
    public float huntingTimer;
    public float huntTimerMax = 10f;
    public float timerFadeTravel;
    public float timerFadeMaxTravel = 3f;
    public float distanceElectricCharge = 3.2f;
    public Transform player;
    public Transform playerHead;
    public Animation headUnitAnim;
    public Rigidbody[] partsDoor;
    public GameObject explosionDoor;
    public Renderer lightObjDoor;
    public Animation handsAnim;
    public GameObject deathTrigger;
    public ParticleSystem[] electricDischarge;

    [Header("Vision")]
    public Transform sight1;
    public Transform sight2;
    public LayerMask layersRay;

    [Header("SFX")]
    public GameObject patrolSFX;
    public AudioSource electricitySFX;
    public AudioClip robotDefeat;
    public bool fadingPatrolSFX;

    private AudioSource _patrolAudio;
    private NavMeshPath _chasePath;
    private bool _verifiedAreaMask;

    private void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (huntTimerMax < 4f) huntTimerMax = 8f;
        EnsureOnNavMesh();
        PlayHead("FacilityBotSpin");
        PlayHands("RobotArmsIdle");
        if (patrolSFX != null)
        {
            _patrolAudio = patrolSFX.GetComponent<AudioSource>();
            if (_patrolAudio != null)
            {
                _patrolAudio.loop = true;
                _patrolAudio.volume = 0f;
            }
        }
    }

    private bool EnsureOnNavMesh()
    {
        if (agent == null || dead) return false;
        if (_chasePath == null) _chasePath = new NavMeshPath();

        if (agent.enabled && agent.isOnNavMesh)
        {
            if (!_verifiedAreaMask)
            {
                _verifiedAreaMask = true;
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit curHit, 2f, NavMesh.AllAreas) &&
                    curHit.mask != 0 && (agent.areaMask & curHit.mask) == 0)
                {
                    agent.areaMask |= curHit.mask;
                }
            }
            return true;
        }

        int preferredMask = agent.areaMask != 0 ? agent.areaMask : NavMesh.AllAreas;
        bool found =
            (idlePoint != null && NavMesh.SamplePosition(idlePoint.position, out NavMeshHit hit, 20f, preferredMask)) ||
            (idlePoint != null && NavMesh.SamplePosition(idlePoint.position, out hit, 20f, NavMesh.AllAreas)) ||
            NavMesh.SamplePosition(transform.position, out hit, 8f, preferredMask) ||
            NavMesh.SamplePosition(transform.position, out hit, 16f, NavMesh.AllAreas);

        if (!found) return false;

        if (hit.mask != 0 && (agent.areaMask & hit.mask) == 0)
            agent.areaMask |= hit.mask;

        transform.position = hit.position;
        if (idlePoint != null) transform.rotation = idlePoint.rotation;
        if (!agent.enabled) agent.enabled = true;
        agent.updatePosition = true;
        agent.updateRotation = true;
        if (agent.speed <= 0.1f) agent.speed = 2.2f;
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

        int expandedMask = agent.areaMask | 1;
        if (NavMesh.SamplePosition(targetPos, out navHit, 25f, expandedMask) &&
            NavMesh.CalculatePath(transform.position, navHit.position, expandedMask, _chasePath) &&
            _chasePath.status != NavMeshPathStatus.PathInvalid)
        {
            agent.areaMask = expandedMask;
            _lastChaseTargetPos = targetPos;
            _cachedChaseDest = navHit.position;
            _nextChaseRepathTime = Time.unscaledTime + 0.15f;
            return navHit.position;
        }

        return NavMesh.SamplePosition(targetPos, out navHit, 25f, agent.areaMask) ? navHit.position : targetPos;
    }

    private void Update()
    {
        if (Paused.IsPaused || dead) return;
        EnsureOnNavMesh();

        if (PS != null && (PS.Killed || PS.IsJumpscared || PS.HidingFromHouseEnemy))
        {
            hunting = false;
            travelBack = true;
        }

        bool sees = CheckVision();
        if (sees && PS != null && !PS.HidingFromHouseEnemy)
        {
            hunting = true;
            travelBack = false;
            huntingTimer = huntTimerMax;
        }

        if (hunting && player != null && agent != null && agent.isOnNavMesh)
        {
            Vector3 chaseDest = ResolveChaseDestination(player.position);
            agent.isStopped = false;
            if (!agent.hasPath || (agent.destination - chaseDest).sqrMagnitude > 0.1f)
                agent.SetDestination(chaseDest);

            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= distanceElectricCharge)
            {
                PlayHands("RobotArmsShoot");
                if (deathTrigger != null) deathTrigger.SetActive(true);
                if (electricitySFX != null)
                {
                    electricitySFX.volume = 1f;
                    if (!electricitySFX.isPlaying) electricitySFX.Play();
                }
                if (electricDischarge != null)
                    foreach (var p in electricDischarge) if (p != null && !p.isPlaying) p.Play();
            }
            else
            {
                PlayHands("RobotArmsAggro");
                if (deathTrigger != null) deathTrigger.SetActive(false);
            }

            if (!sees)
            {
                huntingTimer -= Time.deltaTime;
                if (huntingTimer <= 0f)
                {
                    hunting = false;
                    travelBack = true;
                }
            }
        }
        else if (travelBack && idlePoint != null && agent != null && agent.isOnNavMesh)
        {
            PlayHands("RobotArmsIdle");
            if (deathTrigger != null) deathTrigger.SetActive(false);
            Vector3 backDest = ResolveChaseDestination(idlePoint.position);
            agent.isStopped = false;
            if (!agent.hasPath || (agent.destination - backDest).sqrMagnitude > 0.1f)
                agent.SetDestination(backDest);
            if (!agent.pathPending && agent.remainingDistance <= 0.6f)
                travelBack = false;
        }

        UpdatePatrolAudio(hunting || travelBack);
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
        return CheckRay(sight1) || CheckRay(sight2);
    }

    private bool CheckRay(Transform origin)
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

    public void DeathUponRobot()
    {
        if (dead) return;
        dead = true;
        hunting = false;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        PlayHead("RobotHeadBlow");
        PlayHands("RobotArmsDeath");
        if (lampObject != null) lampObject.SetActive(false);
        if (deathTrigger != null) deathTrigger.SetActive(false);
        if (patrolSFX != null) patrolSFX.SetActive(false);
        if (electricitySFX != null && electricitySFX.isPlaying) electricitySFX.Stop();
        if (electricDischarge != null)
            foreach (var p in electricDischarge) if (p != null) p.Stop();

        if (explosionDoor != null) explosionDoor.SetActive(true);
        if (partsDoor != null)
        {
            foreach (var rb in partsDoor)
            {
                if (rb == null) continue;
                rb.isKinematic = false;
                rb.AddExplosionForce(400f, transform.position, 6f);
            }
        }
        if (lightObjDoor != null && lightObjDoor.material != null)
            lightObjDoor.material.color = Color.green;

        if (robotDefeat != null) AudioSource.PlayClipAtPoint(robotDefeat, transform.position);
    }

    private void PlayHead(string clip)
    {
        if (headUnitAnim != null && headUnitAnim.GetClip(clip) != null && !headUnitAnim.IsPlaying(clip))
            headUnitAnim.Play(clip);
    }

    private void PlayHands(string clip)
    {
        if (handsAnim != null && handsAnim.GetClip(clip) != null && !handsAnim.IsPlaying(clip))
            handsAnim.CrossFade(clip, 0.15f);
    }
}
