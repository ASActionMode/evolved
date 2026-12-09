using UnityEngine;

public class Eyes_Grandpa : MonoBehaviour
{
    public Camera CameraView;
    public float ViewRange = 24f;
    public GameObject Player;
    public bool IsChasing;
    public bool Seeing;
    public float TimerStopVision;
    public float MaxVisionConvinced = 4.5f;
    public AudioSource Talk;
    public AudioClip[] YappingClips;
    public float SquareMagnitude;
    public PlayerStatus PlayerStatus;
    public AI_Grandpa AI;
    public bool PlayerSpotted;
    public GameObject NoiseObjGranny;
    public AudioSource SeeS;
    public Escapes E;
    public float OriginalGrandpaPitch = 1f;
    public DoorLogic prisonerDoor;

    private float _yapCooldown;

    private void Start()
    {
        if (ViewRange <= 0f) ViewRange = 24f;
        if (MaxVisionConvinced <= 0f) MaxVisionConvinced = 4.5f;
    }

    public void FixedUpdate()
    {
        if (_yapCooldown > 0f) _yapCooldown -= Time.fixedDeltaTime;

        if (Player == null || AI == null || AI.IsDying || Paused.IsPaused)
        {
            Seeing = false;
            return;
        }

        if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.HidingFromHouseEnemy))
        {
            Seeing = false;
            return;
        }

        Vector3 toPlayer = Player.transform.position - transform.position;
        SquareMagnitude = toPlayer.sqrMagnitude;
        bool inRange = toPlayer.magnitude <= ViewRange;
        bool inCone = Vector3.Angle(transform.forward, toPlayer.normalized) <= 68f;

        Seeing = false;
        if (inRange && inCone)
        {
            if (Physics.Raycast(transform.position, toPlayer.normalized, out RaycastHit hit, ViewRange, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag("Player"))
                    Seeing = true;
            }
        }

        if (Seeing)
        {
            TimerStopVision = 0f;
            if (!PlayerSpotted)
            {
                PlayerSpotted = true;
                if (SeeS != null && !SeeS.isPlaying) SeeS.Play();
                if (Talk != null && YappingClips != null && YappingClips.Length > 0 && _yapCooldown <= 0f)
                {
                    _yapCooldown = 5f;
                    AudioClip clip = YappingClips[Random.Range(0, YappingClips.Length)];
                    if (clip != null) Talk.PlayOneShot(clip);
                }
                if (NoiseObjGranny != null)
                    Instantiate(NoiseObjGranny, Player.transform.position, Quaternion.identity);
                if (E != null) E.SeenOnce = true;
            }
            IsChasing = true;
            AI.ChaseAction();
            if (AI.ScreenEffects != null) AI.ScreenEffects.NormalSee = true;
        }
        else if (IsChasing)
        {
            TimerStopVision += Time.fixedDeltaTime;
            if (TimerStopVision >= MaxVisionConvinced)
            {
                TimerStopVision = 0f;
                IsChasing = false;
                PlayerSpotted = false;
                AI.StopChase();
                if (AI.ScreenEffects != null)
                {
                    bool allyChasing = AI.Ally != null && AI.Ally.EnemyVision != null && AI.Ally.EnemyVision.IsChasing;
                    AI.ScreenEffects.NormalSee = allyChasing;
                }
            }
        }
    }
}
