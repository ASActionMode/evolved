using System.Collections;
using UnityEngine;

public class FallingHolder : MonoBehaviour
{
    [Header("Core")]
    public CharacterController ch;
    public MobileFPS FPS;
    public PlayerStatus PlayerStatus;
    public PickRay Ray1;
    public DoorRay Ray2;
    public FootStep fsPlayer;

    [Header("Animations")]
    public Animation playerAnimation;
    public AnimationClip Land;
    public AnimationClip LandBad;

    [Header("Fall Settings")]
    public float FallDurationHold = 0.8f;
    public float FallChecker = 0.25f;
    public float FallMega = 1.6f;
    public float MinLethalFallHeight = 6.5f;
    public float Speed = 1f;

    [Header("Ground Checking")]
    public float groundCheckDis = 0.4f;
    public LayerMask groundLayer;

    [Header("Audio")]
    public GameObject LandSound;
    public GameObject LandSoundGrass;
    public AudioSource Falling;
    public AudioSource LandTiny;

    [Header("Fall Values")]
    public bool CanFallSound = true;
    public bool isFalling;
    public bool isLanding;
    public bool Fell;
    public bool IsLandBadPlaying
    {
        get
        {
            if (LandBad == null || playerAnimation == null) return false;
            if (playerAnimation.GetClip(LandBad.name) == null) return false;
            return playerAnimation.IsPlaying(LandBad.name);
        }
    }
    // From Programmer ASActionMode: In order tvent o preplayer from crouching during landBad anim, i added this bool.vent 
    public bool IsCrouchStateLocked => _landBadLocks > 0 || IsLandBadPlaying || _stoneStunActive;

    public bool IsStoneStunActive => _stoneStunActive;

    private bool _stoneStunActive;
    private int _landBadLocks;
    private bool _landBadRestoreAbleToMove;
    private bool _standPoseCached;
    private Vector3 _standRigLocalPosition;
    private Quaternion _standRigLocalRotation;
    private Transform _standCameraPivot;
    private bool _standCameraPivotCached;
    private Vector3 _standCameraPivotLocalPosition;
    private Quaternion _standCameraPivotLocalRotation;
    private Coroutine _stoneStunRoutine;

    public bool Damaged;
    public bool DeathFall;
    public float fallDuration;
    public float DurateCan;

    [Header("Camera Stuff")]
    public Transform Cam;
    public bool CanCamSmooth;
    public Transform CamPivot;

    private bool _wasGrounded = true;
    private float _fallPeakY;
    private float _peakFallSpeed;
    private PlayerCrouch _playerCrouch;

    private void Awake()
    {
        CacheStandPose();
        _playerCrouch = GetComponent<PlayerCrouch>();
    }

    private void OnDisable()
    {
        if (_stoneStunRoutine != null)
        {
            StopCoroutine(_stoneStunRoutine);
            _stoneStunRoutine = null;
        }
        if (_landBadLocks > 0)
        {
            _landBadLocks = 0;
            if (FPS != null && _landBadRestoreAbleToMove &&
                (PlayerStatus == null || (!PlayerStatus.Killed && !PlayerStatus.IsJumpscared)))
                FPS.AbleToMove = true;
            _landBadRestoreAbleToMove = false;
        }
        _stoneStunActive = false;
    }

    private void Start()
    {
        _fallPeakY = transform.position.y;
    }

    private void Update()
    {
        if (ch == null || !ch.enabled || Paused.IsPaused) return;
        if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.IsJumpscared || PlayerStatus.HidingFromHouseEnemy))
        {
            ResetFallState();
            return;
        }
        if (FPS != null && (!FPS.AbleToMove || !FPS.isAllowedToMove))
        {
            ResetFallState();
            return;
        }

        bool onFloor = ch.isGrounded || (FPS != null && FPS.InElev);
        bool grounded = isFalling ? onFloor : (onFloor || IsCloseToGround());
        if (!grounded)
        {
            // yes I did this in two places 
            if (_playerCrouch == null) _playerCrouch = GetComponent<PlayerCrouch>();
            if (_playerCrouch != null && _playerCrouch.IsCrouched)
                _playerCrouch.ForceStand();

            if (_wasGrounded)
            {
                _fallPeakY = transform.position.y;
                _peakFallSpeed = 0f;
            }
            else if (transform.position.y > _fallPeakY)
            {
                _fallPeakY = transform.position.y;
            }

            _peakFallSpeed = Mathf.Min(_peakFallSpeed, ch.velocity.y);
            fallDuration += Time.deltaTime;
            float currentDrop = _fallPeakY - transform.position.y;
            float checkerThreshold = Mathf.Max(FallChecker > 0f ? FallChecker : 0.3f, 0.3f);
            if (fallDuration >= checkerThreshold && currentDrop >= 1.35f && _peakFallSpeed <= -4.5f)
            {
                if (!isFalling)
                {
                    isFalling = true;
                    if (_playerCrouch == null) _playerCrouch = GetComponent<PlayerCrouch>();
                    if (_playerCrouch != null && _playerCrouch.IsCrouched)
                        _playerCrouch.ForceStand();
                }
            }

            if (fallDuration >= FallDurationHold && CanFallSound && Falling != null && !Falling.isPlaying && currentDrop >= 2.2f && _peakFallSpeed <= -4.5f)
                Falling.Play();
        }
        else if (!_wasGrounded && isFalling && (_fallPeakY - transform.position.y) >= 1.35f && _peakFallSpeed <= -4.5f)
        {
            if (Falling != null && Falling.isPlaying) Falling.Stop();
            float dropHeight = _fallPeakY - transform.position.y;
            float minLethalDuration = Mathf.Min(FallMega > 0f ? FallMega : 0.35f, 0.35f);
            bool lethal = fallDuration >= minLethalDuration && dropHeight >= MinLethalFallHeight;
            HandleLanding(lethal, dropHeight);
            fallDuration = 0f;
            isFalling = false;
            _peakFallSpeed = 0f;
            _fallPeakY = transform.position.y;
        }
        else if (grounded)
        {
            fallDuration = 0f;
            isFalling = false;
            _peakFallSpeed = 0f;
            _fallPeakY = transform.position.y;
        }

        _wasGrounded = grounded;
    }

    private void ResetFallState()
    {
        fallDuration = 0f;
        isFalling = false;
        _wasGrounded = true;
        _fallPeakY = transform.position.y;
        if (Falling != null && Falling.isPlaying) Falling.Stop();
    }

    private bool IsCloseToGround()
    {
        if (ch == null) return false;
        Vector3 lossy = transform.lossyScale;
        float scaleXZ = Mathf.Max(0.1f, Mathf.Max(Mathf.Abs(lossy.x), Mathf.Abs(lossy.z)));
        float scaleY = Mathf.Max(0.1f, Mathf.Abs(lossy.y));
        float radius = Mathf.Clamp(ch.radius * scaleXZ * 0.85f, 0.1f, 0.38f);
        float halfHeight = Mathf.Max(radius, ch.height * 0.5f * scaleY);
        Vector3 worldCenter = transform.TransformPoint(ch.center);
        Vector3 sphereOrigin = worldCenter - Vector3.up * Mathf.Max(0f, halfHeight - radius);
        float castDist = Mathf.Max(groundCheckDis > 0f ? groundCheckDis : 0.45f, 0.55f);
        const int solidGroundMask = ~((1 << 2) | (1 << 7) | (1 << 8) | (1 << 13));
        return Physics.SphereCast(sphereOrigin, radius, Vector3.down, out RaycastHit hit, castDist, solidGroundMask, QueryTriggerInteraction.Ignore)
               && hit.normal.y > 0.3f;
    }

    public void HandleLanding(bool hit, float dropHeight = 0f)
    {
        if (hit && PlayerStatus != null)
        {
            DeathFall = true;
            if (fsPlayer != null && fsPlayer.Outside && LandSoundGrass != null)
                Instantiate(LandSoundGrass, transform.position, Quaternion.identity);
            else if (LandSound != null)
                Instantiate(LandSound, transform.position, Quaternion.identity);

            if (playerAnimation != null && LandBad != null)
            {
                FacePlayerForward();
                playerAnimation.Rewind(LandBad.name);
                playerAnimation.Play(LandBad.name);
            }

            PlayerStatus.NormalDeath(false);
        }
        else
        {
            if (LandTiny != null) LandTiny.Play();
            if (playerAnimation != null)
            {
                bool moderateFall = dropHeight >= 2.2f && LandBad != null;
                string clipName = moderateFall ? LandBad.name : (Land != null ? Land.name : "playerLand");
                if (moderateFall)
                    FacePlayerForward();
                if (playerAnimation.GetClip(clipName) != null)
                {
                    playerAnimation.Rewind(clipName);
                    playerAnimation.Play(clipName);
                }
                if (moderateFall)
                    StartCoroutine(LockMovementDuringLandBad(LandBad.length > 0f ? LandBad.length : 1.0f));
            }
        }
    }

    private void FacePlayerForward()
    {
        if (FPS != null)
            FPS.ResetRotation();
        else
            GetComponent<PlayerLook>()?.ResetLook();
    }

    private IEnumerator LockMovementDuringLandBad(float duration)
    {
        BeginLandBadMovementLock();
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.IsJumpscared))
                break;
            elapsed += Time.deltaTime;
            yield return null;
        }
        EndLandBadMovementLock();
    }

    public bool PlayStoneHitLandBad()
    {
        if (_stoneStunActive) return false;
        if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.IsJumpscared)) return false;
        if (playerAnimation == null || LandBad == null || playerAnimation.GetClip(LandBad.name) == null) return false;
        if (!gameObject.activeInHierarchy) return false;

        _stoneStunRoutine = StartCoroutine(StoneHitStunRoutine());
        return true;
    }

    private IEnumerator StoneHitStunRoutine()
    {
        _stoneStunActive = true;
        ResetFallState();
        StopCameraHurtClip();
        FacePlayerForward();
        BeginLandBadMovementLock();

        playerAnimation.Stop();
        AnimationState state = playerAnimation[LandBad.name];
        if (state != null) state.speed = 1f;
        playerAnimation.Rewind(LandBad.name);
        playerAnimation.Play(LandBad.name);

        float duration = LandBad.length > 0f ? LandBad.length : 1f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.IsJumpscared))
                break;
            elapsed += Time.deltaTime;
            yield return null;
        }

        _stoneStunActive = false;
        if (_landBadLocks <= 1 && playerAnimation != null)
            playerAnimation.Stop(LandBad.name);
        EndLandBadMovementLock();
        _stoneStunRoutine = null;
    }

    private void StopCameraHurtClip()
    {
        if (FPS == null) return;
        Animation camAnim = FPS.CameraAnim;
        if (camAnim == null)
        {
            Transform pivot = ResolveCameraPivot();
            if (pivot != null) camAnim = pivot.GetComponent<Animation>();
        }
        if (camAnim == null || !camAnim.IsPlaying("playerHurt")) return;
        camAnim.Stop("playerHurt");
        RestoreCameraPivotStandPose();
    }

    private void BeginLandBadMovementLock()
    {
        if (_landBadLocks == 0)
        {
            _landBadRestoreAbleToMove = FPS == null || FPS.AbleToMove;
            if (FPS != null) FPS.AbleToMove = false;
        }
      // PROGRAMMER ASACTIONMODE: disable crouch script during landBad animation  // 
        if (_playerCrouch == null) _playerCrouch = GetComponent<PlayerCrouch>();
        if (_playerCrouch != null) _playerCrouch.enabled = false;
        
        _landBadLocks++;
    }

    private void EndLandBadMovementLock()
    {
        _landBadLocks = Mathf.Max(0, _landBadLocks - 1);
        if (_landBadLocks > 0) return;

        RestoreStandPose();
        bool canRestore = PlayerStatus == null || (!PlayerStatus.Killed && !PlayerStatus.IsJumpscared);
        if (FPS != null && canRestore && _landBadRestoreAbleToMove)
            FPS.AbleToMove = true;

        // re-enable PlayerCrouch once LandBad finishes (yes yes)
        if (_playerCrouch != null && canRestore)
            _playerCrouch.enabled = true;
    }

    private void CacheStandPose()
    {
        if (!_standPoseCached && playerAnimation != null)
        {
            Transform rig = playerAnimation.transform;
            _standRigLocalPosition = rig.localPosition;
            _standRigLocalRotation = rig.localRotation;
            _standPoseCached = true;
        }
        if (_standCameraPivotCached) return;
        _standCameraPivot = ResolveCameraPivot();
        if (_standCameraPivot == null) return;
        _standCameraPivotLocalPosition = _standCameraPivot.localPosition;
        _standCameraPivotLocalRotation = _standCameraPivot.localRotation;
        _standCameraPivotCached = true;
    }

    private Transform ResolveCameraPivot()
    {
        if (FPS == null) return null;
        if (FPS.CameraAnim != null) return FPS.CameraAnim.transform;
        if (FPS.CamPivot == null) return null;
        if (FPS.CamPivot.GetComponent<Animation>() != null) return FPS.CamPivot;
        Transform parent = FPS.CamPivot.parent;
        return parent != null && parent.GetComponent<Animation>() != null ? parent : null;
    }

    private void RestoreCameraPivotStandPose()
    {
        if (!_standCameraPivotCached || _standCameraPivot == null) return;
        _standCameraPivot.localPosition = _standCameraPivotLocalPosition;
        _standCameraPivot.localRotation = _standCameraPivotLocalRotation;
    }

    private void RestoreStandPose()
    {
        if (_standPoseCached && playerAnimation != null)
        {
            Transform rig = playerAnimation.transform;
            rig.localPosition = _standRigLocalPosition;
            rig.localRotation = _standRigLocalRotation;
        }
        RestoreCameraPivotStandPose();
        if (FPS != null) FPS.ResetRotation();
        else GetComponent<PlayerLook>()?.ResetLook();
    }

    private IEnumerator WaitForAnimationEnd(string animName)
    {
        isLanding = true;
        yield return new WaitForSeconds(0.5f);
        isLanding = false;
    }

    public void TestStop()
    {
        fallDuration = 0f;
        isFalling = false;
        DeathFall = false;
    }
}
