using UnityEngine;

public class TeddyHunt : MonoBehaviour
{
    public AudioSource audioSource;
    public bool fading;
    public float fadeSpeed = 1.2f;
    public bool SupposedToFade;
    public bool NeedPlay;
    public float TimerGone;
    public bool AlreadyHunted;
    public GameObject TeddyH;
    public bool AlwaysAngry1;
    public bool AlwaysAngry2;
    public Renderer GrannyEyeM;
    public Renderer GrandpaEyeM;
    public AI_Granny Granny;
    public AI_Grandpa Grandpa;
    public Color GrannyEyesNormal = Color.white;
    public Color GrannyEyesAngry = Color.red;
    public Color GrandpaEyesNormal = Color.white;
    public Color GrandpaEyesAngry = Color.red;
    public Color GrannyEyesSetDark = Color.black;
    public Color GrandpaEyesSetDark = Color.black;
    public AudioSource soulHunt;
    public PickRay pickRay;

    private bool _started;
    private bool _calmPending;
    private float _calmTimer;

    private void Awake()
    {
        NeedPlay = false;
        AlreadyHunted = false;
        AlwaysAngry1 = false;
        AlwaysAngry2 = false;
        fading = false;
        SupposedToFade = false;
        _started = false;
        _calmPending = false;
        _calmTimer = 0f;
    }

    private void Start()
    {
        if (GrannyEyeM != null) GrannyEyesNormal = GrannyEyeM.material.color;
        if (GrandpaEyeM != null) GrandpaEyesNormal = GrandpaEyeM.material.color;
    }

    public void StartHunt()
    {
        _calmPending = false;
        _calmTimer = 0f;
        AlreadyHunted = true;
        NeedPlay = true;
    }

    public void ScheduleCalmDown(float delaySeconds = 3.5f)
    {
        if (!AlreadyHunted && !AlwaysAngry1 && !AlwaysAngry2 &&
            (Granny == null || !Granny.IsAngry) && (Grandpa == null || !Grandpa.IsAngry))
        {
            StopAll();
            return;
        }

        _calmPending = true;
        _calmTimer = Mathf.Max(0.5f, delaySeconds);
        TimerGone = _calmTimer;
        SupposedToFade = true;
        fading = true;
    }

    public void StopAll()
    {
        _started = false;
        _calmPending = false;
        _calmTimer = 0f;
        TimerGone = 0f;
        NeedPlay = false;
        AlreadyHunted = false;
        AlwaysAngry1 = false;
        AlwaysAngry2 = false;
        SupposedToFade = true;
        fading = true;

        CalmEnemiesToNormal();
    }

    public void StopEnding()
    {
        StopAll();
        if (audioSource != null) audioSource.Stop();
        if (soulHunt != null) soulHunt.Stop();
    }

    private void CalmEnemiesToNormal()
    {
        if (GrannyEyeM != null)
        {
            GrannyEyeM.material.color = GrannyEyesNormal;
            GrannyEyeM.material.SetColor("_EmissionColor", GrannyEyesSetDark);
        }
        if (GrandpaEyeM != null)
        {
            GrandpaEyeM.material.color = GrandpaEyesNormal;
            GrandpaEyeM.material.SetColor("_EmissionColor", GrandpaEyesSetDark);
        }

        if (soulHunt != null && soulHunt.isPlaying)
            soulHunt.Stop();

        if (Granny != null)
        {
            Granny.IsAngry = false;
            if (Granny.EnemyVision != null)
            {
                Granny.EnemyVision.Seeing = false;
                Granny.EnemyVision.IsChasing = false;
                Granny.EnemyVision.PlayerSpotted = false;
                Granny.EnemyVision.TimerStopVision = 0f;
            }
            if (Granny.IsChasing)
                Granny.StopChase();
            if (Granny.Agent != null && Granny.Agent.enabled && Granny.Agent.isOnNavMesh)
                Granny.Agent.ResetPath();
        }

        if (Grandpa != null)
        {
            Grandpa.IsAngry = false;
            if (Grandpa.EnemyVision != null)
            {
                Grandpa.EnemyVision.Seeing = false;
                Grandpa.EnemyVision.IsChasing = false;
                Grandpa.EnemyVision.PlayerSpotted = false;
                Grandpa.EnemyVision.TimerStopVision = 0f;
            }
            if (Grandpa.IsChasing)
                Grandpa.StopChase();
            if (Grandpa.Agent != null && Grandpa.Agent.enabled && Grandpa.Agent.isOnNavMesh)
                Grandpa.Agent.ResetPath();
        }
    }

    private void Update()
    {
        if (Paused.IsPaused) return;

        if (NeedPlay && !_started)
        {
            _started = true;
            _calmPending = false;
            _calmTimer = 0f;
            fading = false;
            SupposedToFade = false;
            AlwaysAngry1 = true;
            AlwaysAngry2 = true;

            if (audioSource != null)
            {
                audioSource.volume = 1f;
                if (!audioSource.isPlaying) audioSource.Play();
            }
            if (soulHunt != null && !soulHunt.isPlaying)
                soulHunt.Play();

            if (GrannyEyeM != null)
            {
                GrannyEyeM.material.color = GrannyEyesAngry;
                GrannyEyeM.material.SetColor("_EmissionColor", GrannyEyesAngry * 2f);
            }
            if (GrandpaEyeM != null)
            {
                GrandpaEyeM.material.color = GrandpaEyesAngry;
                GrandpaEyeM.material.SetColor("_EmissionColor", GrandpaEyesAngry * 2f);
            }
        }

        if (_calmPending)
        {
            _calmTimer -= Time.deltaTime;
            TimerGone = Mathf.Max(0f, _calmTimer);
            if (_calmTimer <= 0f)
            {
                StopAll();
                return;
            }
        }
        else if (!AlreadyHunted && !NeedPlay && !_started &&
                 ((Granny != null && Granny.IsAngry) || (Grandpa != null && Grandpa.IsAngry)))
        {
            StopAll();
        }

        if (AlwaysAngry1 && Granny != null && Granny.Player != null)
        {
            Granny.IsAngry = true;
            Granny.IsChasing = true;
            Granny.CurrentTarget = Granny.Player.position;
        }
        if (AlwaysAngry2 && Grandpa != null && Grandpa.Player != null)
        {
            Grandpa.IsAngry = true;
            Grandpa.IsChasing = true;
            Grandpa.CurrentTarget = Grandpa.Player.position;
        }

        if (fading && audioSource != null)
        {
            audioSource.volume = Mathf.MoveTowards(audioSource.volume, 0f, Time.deltaTime * fadeSpeed);
            if (audioSource.volume <= 0.001f)
            {
                audioSource.Stop();
                fading = false;
                if (!_calmPending) _started = false;
            }
        }
    }
}
