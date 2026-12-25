using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class AI_Alligator : MonoBehaviour
{
    [Header("Core")]
    public NavMeshAgent agent;
    public Animation animAlli;
    public PlayerStatus PS;
    public bool awakens;
    public bool hurt;
    public bool onHunt;
    public bool killingPlayer;
    public float timerDeathPlayer;
    public float detectDistanceAttack = 2.6f;
    public Transform player;
    public MeshCollider waterCollision;
    public float timesHit;
    public EscapeRouteChecks ERC;

    [Header("SFX")]
    public AudioSource ascendAudio;
    public AudioSource hurtAudio;
    public AudioSource aggroAudio;
    public AudioClip waterSplash;

    [Header("Awakening")]
    public Transform awakePoint;
    public Animation positionAnim;

    private bool _dead;
    private Vector3 _patrolTarget;
    private float _patrolTimer;
    private Vector3 _initialPos;
    private Quaternion _initialRot;
    private bool _hasInitialPose;
    private readonly HashSet<TriggerLethalWater> _activeWaterTriggers = new HashSet<TriggerLethalWater>();
    private Coroutine _sleepRoutine;

    private void Awake()
    {
        _initialPos = transform.position;
        _initialRot = transform.rotation;
        _hasInitialPose = true;
    }

    private void Start()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        PlayClip("idle");
        PickPatrolPoint();
    }

    public void EnterWaterTrigger(TriggerLethalWater trigger)
    {
        if (trigger != null) _activeWaterTriggers.Add(trigger);
        if (_sleepRoutine != null)
        {
            StopCoroutine(_sleepRoutine);
            _sleepRoutine = null;
        }
        BeastAwaken();
    }

    public void ExitWaterTrigger(TriggerLethalWater trigger)
    {
        if (trigger != null) _activeWaterTriggers.Remove(trigger);
        if (_activeWaterTriggers.Count == 0 && awakens && !_dead && !killingPlayer && _sleepRoutine == null)
            _sleepRoutine = StartCoroutine(SleepAfterLeavingWater());
    }

    private IEnumerator SleepAfterLeavingWater()
    {
        yield return new WaitForSeconds(1.5f);
        _sleepRoutine = null;
        if (_activeWaterTriggers.Count == 0 && !_dead && !killingPlayer)
            ResetAlligator();
    }

    public void ResetAlligator()
    {
        if (_dead) return;
        StopAllCoroutines();
        _activeWaterTriggers.Clear();
        _sleepRoutine = null;
        awakens = false;
        onHunt = false;
        killingPlayer = false;
        hurt = false;

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        if (positionAnim != null)
        {
            positionAnim.Stop();
            if (positionAnim.GetClip("startAnim") != null)
            {
                positionAnim.Rewind("startAnim");
                positionAnim.Sample();
            }
        }
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.enabled = false;
        if (_hasInitialPose)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.Warp(_initialPos);
            transform.SetPositionAndRotation(_initialPos, _initialRot);
        }
        PlayClip("idle");
    }

    private bool EnsureAtAwakePointOnNavMesh()
    {
        if (agent == null || _dead) return false;
        Vector3 desired = awakePoint != null ? awakePoint.position : transform.position;
        if (!agent.enabled || !agent.isOnNavMesh || Vector3.Distance(transform.position, desired) > 40f)
        {
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 12f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
                if (!agent.enabled) agent.enabled = true;
                if (agent.isOnNavMesh) agent.Warp(hit.position);
                return agent.isOnNavMesh;
            }
            transform.position = desired;
            if (!agent.enabled) agent.enabled = true;
        }
        return agent.isOnNavMesh;
    }

    private void Update()
    {
        if (Paused.IsPaused || _dead) return;
        if (!awakens || hurt || killingPlayer) return;
        if (PS != null && (PS.Killed || PS.IsJumpscared)) return;

        if (onHunt && player != null)
        {
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(player.position);
            }

            PlayClip("walk");

            float dist = Vector3.Distance(transform.position, player.position);
            if (dist <= detectDistanceAttack)
            {
                killingPlayer = true;
                StartCoroutine(AttackRoutine());
            }
        }
        else
        {
            _patrolTimer -= Time.deltaTime;
            if (agent != null && agent.isOnNavMesh && (!agent.hasPath || agent.remainingDistance <= 1f || _patrolTimer <= 0f))
                PickPatrolPoint();

            PlayClip("walk");
        }
    }

    private void PickPatrolPoint()
    {
        _patrolTimer = 6f;
        if (agent == null || !agent.isOnNavMesh) return;
        Vector3 center = awakePoint != null ? awakePoint.position : transform.position;
        Vector3 rand = center + Random.insideUnitSphere * 8f;
        rand.y = center.y;
        if (NavMesh.SamplePosition(rand, out NavMeshHit hit, 8f, NavMesh.AllAreas))
        {
            _patrolTarget = hit.position;
            agent.SetDestination(_patrolTarget);
        }
    }

    public void BeastAwaken()
    {
        if (awakens || _dead) return;
        awakens = true;
        onHunt = true;
        foreach (var r in GetComponentsInChildren<Renderer>(true))
            r.enabled = true;
        EnsureAtAwakePointOnNavMesh();
        if (ascendAudio != null) ascendAudio.Play();
        if (aggroAudio != null) aggroAudio.Play();
        if (positionAnim != null)
        {
            if (positionAnim.GetClip("startAnim") != null)
            {
                positionAnim.Rewind("startAnim");
                positionAnim.Play("startAnim");
            }
            else
            {
                positionAnim.Rewind();
                positionAnim.Play();
            }
        }
        StartCoroutine(PrepareToAttack());
    }

    public void HurtAlligatorWeapon()
    {
        if (_dead) return;
        timesHit += 1f;
        if (hurtAudio != null) hurtAudio.Play();

        if (timesHit >= 2f)
        {
            StartCoroutine(AlligatorFadeOutExternalDeath());
        }
        else
        {
            StartCoroutine(HurtAlligator());
        }
    }

    private IEnumerator AttackRoutine()
    {
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        PlayClip("attack");
        if (aggroAudio != null) aggroAudio.Play();

        if (PS != null)
            PS.SquidDeath();

        yield return new WaitForSeconds(Mathf.Max(1.5f, timerDeathPlayer));
        killingPlayer = false;
    }

    private IEnumerator AlligatorFadeOutExternalDeath()
    {
        _dead = true;
        onHunt = false;
        PlayClip("hit");
        if (waterCollision != null) waterCollision.enabled = false;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;

        float t = 0f;
        Vector3 startPos = transform.position;
        while (t < 2f)
        {
            t += Time.deltaTime;
            transform.position = Vector3.Lerp(startPos, startPos + Vector3.down * 3f, t / 2f);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    private IEnumerator HurtAlligator()
    {
        hurt = true;
        onHunt = false;
        if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
        PlayClip("hit");
        yield return new WaitForSeconds(3.5f);
        hurt = false;
        if (!_dead && awakens)
        {
            onHunt = true;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
        }
    }

    private IEnumerator PrepareToAttack()
    {
        yield return new WaitForSeconds(1.2f);
        if (awakePoint != null && agent != null && agent.isOnNavMesh)
            agent.SetDestination(awakePoint.position);
        onHunt = true;
    }

    private void PlayClip(string clipName)
    {
        if (animAlli == null || animAlli.GetClip(clipName) == null) return;
        if (!animAlli.IsPlaying(clipName))
            animAlli.CrossFade(clipName, 0.15f);
    }
}
