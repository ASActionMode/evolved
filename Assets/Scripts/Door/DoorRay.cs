using UnityEngine;
using Granny3OSP.Input;
using Granny3OSP.UI;

public class DoorRay : MonoBehaviour
{
    [Header("Main Components")]
    public float RaycastDis = 3.2f;
    public GameObject Ring;
    public bool buttonClicked;
    public GameObject Player;
    public PickRay PickRay;
    public PlayerStatus PlayerStatus;
    public HandleObjects OM;
    public KeyCode InteractKey = KeyCode.E;
    public ScreenEffects ScreenEffects;
    public WindowJumping WJ;

    [Header("Noisy Points Related")]
    public GameObject NoiseGranny;
    public GameObject NoiseGrandpa;
    public Transform ToiletNoiseSpawn;
    public Transform PianoNoiseSpawn;

    [Header("Highlights")]
    public GameObject firstHotAirPart1Highlight;
    public GameObject firstHotAirPart2Highlight;
    public GameObject firstHotAirPart3Highlight;
    public GameObject propaneTankHighlight;
    public GameObject gasValveHighlight;

    [Header("Sound effects")]
    public AudioSource Audio;

    [Header("Others")]
    public BGManager BG;
    public EscapeRouteChecks ERC;
    public CrowChimney CC;
    public GuillotineAnim GA;
    public Days dayStuff;

    private DoorLogic _hoveredDoor;
    private Animated _hoveredAnimated;
    private bool _hoveringDoor;
    private readonly RaycastHit[] _triggerHitBuffer = new RaycastHit[16];
    private float _nextKeySyncTime;

    private void Start()
    {
        InteractKey = GameSettingsKeys.GetKeyCode(GameSettingsKeys.PrimaryKey, KeyCode.E);
        _nextKeySyncTime = Time.unscaledTime + 1f;
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.IsJumpscared)) return;
        if (dayStuff != null && dayStuff.WakingUp) return;

        if (Time.unscaledTime >= _nextKeySyncTime)
        {
            InteractKey = GameSettingsKeys.GetKeyCode(GameSettingsKeys.PrimaryKey, KeyCode.E);
            _nextKeySyncTime = Time.unscaledTime + 1f;
        }
        float dist = RaycastDis > 0f ? RaycastDis : 3.2f;

        _hoveredDoor = null;
        _hoveredAnimated = null;
        _hoveringDoor = false;

        bool hasSolidHit = Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore);
        if (hasSolidHit)
        {
            _hoveredDoor = hit.collider.GetComponent<DoorLogic>() ?? hit.collider.GetComponentInParent<DoorLogic>();
            if (_hoveredDoor != null)
            {
                _hoveringDoor = true;
            }
            else
            {
                _hoveredAnimated = hit.collider.GetComponent<Animated>() ?? hit.collider.GetComponentInParent<Animated>();
                if (_hoveredAnimated != null)
                    _hoveringDoor = true;
            }
        }

        // Fallback for drawers whose non-convex negative-scaled MeshCollider can be skipped by single-sided raycasts:
        // check trigger BoxColliders on Animated objects as long as they aren't occluded behind another solid collider.
        if (_hoveredDoor == null && _hoveredAnimated == null)
        {
            float maxTriggerDist = hasSolidHit ? hit.distance + 0.05f : dist;
            int hitCount = Physics.RaycastNonAlloc(transform.position, transform.forward, _triggerHitBuffer, maxTriggerDist, ~0, QueryTriggerInteraction.Collide);
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _triggerHitBuffer[i].collider;
                if (col == null) continue;
                Animated anim = col.GetComponent<Animated>() ?? col.GetComponentInParent<Animated>();
                if (anim != null && _triggerHitBuffer[i].distance < bestDist)
                {
                    bestDist = _triggerHitBuffer[i].distance;
                    _hoveredAnimated = anim;
                    _hoveringDoor = true;
                }
            }
        }

        if (hasSolidHit || _hoveringDoor)
        {
            if (InputAssetManager.Instance.PrimaryInteractPressed || buttonClicked)
            {
                buttonClicked = false;
                if (_hoveredDoor != null)
                {
                    _hoveredDoor.OpeningClosingAttempts();
                }
                else if (_hoveredAnimated != null)
                {
                    _hoveredAnimated.OpeningClosingAttempts();
                }
                else if (hasSolidHit)
                {
                    var wj = hit.collider.GetComponent<WindowJumping>() ?? hit.collider.GetComponentInParent<WindowJumping>();
                    wj?.JumpInside();
                }
            }
        }

        if (PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.IsHoveringDoorOrInteractable = _hoveringDoor;
    }

    private void HandleButtonClick()
    {
        buttonClicked = true;
    }
}
