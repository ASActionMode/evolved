using System.Collections;
using UnityEngine;

public class CrowChimney : MonoBehaviour
{
    public Animation NestBird;
    public Animation Flying;
    public AudioSource Audio;
    public AudioClip Attack;
    public AudioClip Crow;
    public ScreenEffects ScreenEffects;
    public GameObject ColliderPickUp;
    public GameObject BloodKill;
    public bool Killed;
    public TeddyHunt TH;
    public EnemyController EC;
    public bool HurtTemp;
    public GameObject burningLog;
    public float logEndTimer;
    public bool flewff;
    public BoxCollider log;
    public Transform player;
    public Transform playerHead;
    public float pointRadius = 2.5f;
    public Transform body;
    public Quaternion oldRotation;

    private bool _returning;
    private float _crowCallTimer = 3f;

    private void Start()
    {
        if (body != null) oldRotation = body.localRotation;
        else oldRotation = transform.localRotation;
        PlayNestClip("idle_0", "idle");
        if (ColliderPickUp != null) ColliderPickUp.SetActive(true);
    }

    private void PlayNestClip(string primary, string fallback = null)
    {
        if (NestBird == null) return;
        string clipName = NestBird.GetClip(primary) != null ? primary
            : (!string.IsNullOrEmpty(fallback) && NestBird.GetClip(fallback) != null ? fallback : null);
        if (!string.IsNullOrEmpty(clipName))
            NestBird.Play(clipName);
    }

    private void Update()
    {
        if (Paused.IsPaused || Killed) return;

        if (burningLog != null && burningLog.activeSelf)
        {
            logEndTimer -= Time.deltaTime;
            if (logEndTimer <= 0f)
            {
                burningLog.SetActive(false);
                if (!flewff)
                {
                    flewff = true;
                    if (Flying != null && Flying.GetClip("FlyAway") != null)
                        Flying.Play("FlyAway");
                    if (ColliderPickUp != null) ColliderPickUp.SetActive(false);
                    StartCoroutine(TimerWaitBirdReturn());
                }
            }
        }

        if (HurtTemp || flewff) return;

        _crowCallTimer -= Time.deltaTime;
        if (_crowCallTimer <= 0f)
        {
            _crowCallTimer = Random.Range(4f, 9f);
            if (Audio != null && Crow != null) Audio.PlayOneShot(Crow);
        }

        if (playerHead != null && body != null)
        {
            float dist = Vector3.Distance(body.position, playerHead.position);
            if (dist <= pointRadius)
            {
                Vector3 dir = playerHead.position - body.position;
                if (dir.sqrMagnitude > 0.001f)
                    body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
                AttemptSteal();
            }
            else
            {
                body.localRotation = Quaternion.Slerp(body.localRotation, oldRotation, Time.deltaTime * 4f);
            }
        }
    }

    public void HurtDart()
    {
        HurtBird();
    }

    public void HurtBird()
    {
        if (Killed || HurtTemp) return;
        HurtTemp = true;
        if (NestBird != null && NestBird.GetClip("hurt") != null)
            NestBird.Play("hurt");
        if (Audio != null && Crow != null)
            Audio.PlayOneShot(Crow);
        if (ColliderPickUp != null) ColliderPickUp.SetActive(false);
        StartCoroutine(WaitAfterAttack2());
    }

    private IEnumerator WaitAfterAttack2()
    {
        yield return new WaitForSeconds(6f);
        HurtTemp = false;
        if (!Killed)
            PlayNestClip("idle_0", "idle");
    }

    public void KillAssBird()
    {
        if (Killed) return;
        Killed = true;
        if (Audio != null && Crow != null) Audio.PlayOneShot(Crow);
        if (BloodKill != null) Instantiate(BloodKill, transform.position, Quaternion.identity);
        if (ColliderPickUp != null) ColliderPickUp.SetActive(false);
        if (Flying != null && Flying.GetClip("FlyAway") != null) Flying.Play("FlyAway");
        else gameObject.SetActive(false);
    }

    public void AttemptSteal()
    {
        if (Killed || HurtTemp || flewff || _returning) return;
        _returning = true;
        PlayNestClip("attack_0", "attack");
        if (Audio != null && Attack != null)
            Audio.PlayOneShot(Attack);
        if (ScreenEffects != null)
            ScreenEffects.HurtPlayer();
        StartCoroutine(WaitAfterAttack());
    }

    private IEnumerator WaitAfterAttack()
    {
        yield return new WaitForSeconds(1.8f);
        _returning = false;
        if (!Killed && !HurtTemp)
            PlayNestClip("idle_0", "idle");
    }

    private IEnumerator TimerWaitBirdReturn()
    {
        yield return new WaitForSeconds(25f);
        if (!Killed)
        {
            flewff = false;
            if (ColliderPickUp != null) ColliderPickUp.SetActive(true);
            if (Flying != null && Flying.GetClip("FlyBack") != null)
                Flying.Play("FlyBack");
            PlayNestClip("idle_0", "idle");
        }
    }
}
