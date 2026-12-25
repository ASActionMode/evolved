using UnityEngine;
using UnityEngine.InputSystem;
using Granny3OSP.UI;

public class BalloonLogic : MonoBehaviour
{
    public PlayerStatus PS;
    public MobileFPS FPS;
    public Transform temporaryParentPlayerBalloon;
    public Transform exteriorPositionTeleport;
    public GameObject deterioratedBalloon;
    public Transform playerStuff;
    public GameObject flameThrowerTop;
    public GameObject gasSFX;
    public GameObject valveGas;
    public bool valveTurned;
    public bool valveGasOn;
    public bool insideBalloon;
    public BoxCollider fieryCollision;
    public GameObject fireGas;
    public GameObject propaneTank;
    public SkinnedMeshRenderer b1;
    public SkinnedMeshRenderer b2;
    public int blendInt;
    public float inflateSpeedBalloon = 35f;
    public float timerInflateOff;
    public GameObject ballonPart1;
    public GameObject ballonPart2;
    public GameObject basketPlacedObject;
    public bool floating;
    public Escapes E;
    public AI_Granny AI1;
    public AI_Grandpa AI2;

    [Header("Sit Settings")]
    public float sitInteractDistance = 3.5f;

    private float _inflateProgress;
    private Transform _insideTeleport;
    private Transform _outsideTeleport;
    private Transform _originalPlayerStuffParent;
    private bool _hasOriginalParent;
    private bool _playerInZone;

    private GameObject _part1Hint;
    private GameObject _part2Hint;
    private GameObject _part3Hint;
    private GameObject _propaneHint;
    private GameObject _valveHint;

    private GameObject _topColliderGo;
    private GameObject _balloonColliderGo;
    private GameObject _propaneColliderGo;
    private GameObject _valveColliderGo;
    private AudioSource _flameIgniteAudio;

    private Inventory _inventory;
    private PlayerMovement _playerMovement;

    private void Start()
    {
        if (basketPlacedObject == null)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "HotAirBalloonPlaced") { basketPlacedObject = t.gameObject; break; }
            }
        }

        foreach (var t in GetComponentsInChildren<Transform>(true))
        {
            switch (t.name)
            {
                case "InsideBalloon_TeleportPosition": _insideTeleport = t; break;
                case "OutsideBalloon_TeleportPosition": _outsideTeleport = t; break;
                case "HotAirBalloonTopCollider": _topColliderGo = t.gameObject; break;
                case "BalloonCollider": _balloonColliderGo = t.gameObject; break;
                case "PropaneTank_Collider": _propaneColliderGo = t.gameObject; break;
                case "GasValve_Collider": _valveColliderGo = t.gameObject; break;
                case "TurnOnFlameCollision": _flameIgniteAudio = t.GetComponent<AudioSource>(); break;
                case "AirballoonPart1_HintPlacement": _part1Hint = t.gameObject; break;
                case "AirballoonPart2_HintPlacement": _part2Hint = t.gameObject; break;
                case "Balloon_HintPlacement": _part3Hint = t.gameObject; break;
                case "PropaneTank_HintPlacement": _propaneHint = t.gameObject; break;
                case "GasValve_HintPlacement": _valveHint = t.gameObject; break;
            }
        }

        var doorRay = Object.FindFirstObjectByType<DoorRay>();
        if (doorRay != null)
        {
            if (_part1Hint == null) _part1Hint = doorRay.firstHotAirPart1Highlight;
            if (_part2Hint == null) _part2Hint = doorRay.firstHotAirPart2Highlight;
            if (_part3Hint == null) _part3Hint = doorRay.firstHotAirPart3Highlight;
            if (_propaneHint == null) _propaneHint = doorRay.propaneTankHighlight;
            if (_valveHint == null) _valveHint = doorRay.gasValveHighlight;
        }

        foreach (var col in GetComponentsInChildren<BoxCollider>(true))
        {
            if (col.gameObject.name == "HotAirBalloonTrigger")
            {
                col.isTrigger = true;
                if (!col.gameObject.TryGetComponent<HotAirBalloonEnterZone>(out var trigger))
                    trigger = col.gameObject.AddComponent<HotAirBalloonEnterZone>();
                trigger.owner = this;
            }
        }

        var anim = GetComponent<Animation>();
        if (anim != null) anim.cullingType = AnimationCullingType.AlwaysAnimate;

        if (playerStuff != null)
        {
            _originalPlayerStuffParent = playerStuff.parent;
            _hasOriginalParent = true;
        }

        _inventory = Object.FindFirstObjectByType<Inventory>();
        if (FPS != null) _playerMovement = FPS.GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        SyncRouteChecks();
        UpdatePlacementHints();
        HandleSitInput();

        if (valveGasOn && !floating)
        {
            if (flameThrowerTop != null && !flameThrowerTop.activeSelf) flameThrowerTop.SetActive(true);
            if (gasSFX != null && !gasSFX.activeSelf) gasSFX.SetActive(true);
            if (fireGas != null && !fireGas.activeSelf) fireGas.SetActive(true);

            _inflateProgress = Mathf.MoveTowards(_inflateProgress, 100f, Time.deltaTime * inflateSpeedBalloon);
            // Scene meshes start with blendShape weight 100 (deflated) and inflate toward 0.
            float blendWeight = 100f - _inflateProgress;
            if (b1 != null && b1.sharedMesh != null && b1.sharedMesh.blendShapeCount > blendInt)
                b1.SetBlendShapeWeight(blendInt, blendWeight);
            if (b2 != null && b2.sharedMesh != null && b2.sharedMesh.blendShapeCount > blendInt)
                b2.SetBlendShapeWeight(blendInt, blendWeight);

            if (_inflateProgress >= 100f && insideBalloon)
            {
                floating = true;
                GameHUDController.Instance?.SetBalloonSitPrompt(false, false);
                E?.EscapeBalloon();
            }
        }
    }

    public bool IsBasketPlaced()
    {
        return basketPlacedObject != null && basketPlacedObject.activeInHierarchy;
    }

    public bool AreAllPartsPlaced()
    {
        bool basketReady = IsBasketPlaced();
        bool part1Ready = ballonPart1 != null && ballonPart1.activeInHierarchy;
        bool part2Ready = ballonPart2 != null && ballonPart2.activeInHierarchy;
        return basketReady && part1Ready && part2Ready;
    }

    private void SyncRouteChecks()
    {
        if (E == null || E.ERC == null) return;
        E.ERC.maximizedBalloon = AreAllPartsPlaced();
        if (valveGas != null && valveGas.activeInHierarchy)
            E.ERC.valveKnobPlaced = true;
        if (propaneTank != null && propaneTank.activeInHierarchy)
            E.ERC.propaneTankPlaced = true;
    }

    private void UpdatePlacementHints()
    {
        if (_inventory == null) _inventory = Object.FindFirstObjectByType<Inventory>();
        if (_inventory == null) return;

        bool basketPlaced = IsBasketPlaced();
        bool allParts = AreAllPartsPlaced();

        SetHintActive(_part1Hint, !basketPlaced && _inventory.IsHolding("BalloonPack1"));
        SetHintActive(_part2Hint, basketPlaced && _topColliderGo != null && _topColliderGo.activeInHierarchy && _inventory.IsHolding("BalloonPack2"));
        SetHintActive(_part3Hint, ballonPart1 != null && ballonPart1.activeInHierarchy && _balloonColliderGo != null && _balloonColliderGo.activeInHierarchy && _inventory.IsHolding("BalloonPack3"));
        SetHintActive(_propaneHint, allParts && _propaneColliderGo != null && _propaneColliderGo.activeInHierarchy && _inventory.IsHolding("PropaneTank"));
        SetHintActive(_valveHint, propaneTank != null && propaneTank.activeInHierarchy && _valveColliderGo != null && _valveColliderGo.activeInHierarchy && _inventory.IsHolding("Valve"));
    }

    private static void SetHintActive(GameObject hint, bool active)
    {
        if (hint != null && hint.activeSelf != active)
            hint.SetActive(active);
    }

    private void HandleSitInput()
    {
        if (floating)
        {
            GameHUDController.Instance?.SetBalloonSitPrompt(false, false);
            return;
        }

        if (insideBalloon && IsPlayerIncapacitated())
        {
            ExitBalloon();
            return;
        }

        if (Paused.IsPaused || !IsBasketPlaced() || IsPlayerIncapacitated())
        {
            GameHUDController.Instance?.SetBalloonSitPrompt(false, false);
            return;
        }

        if (PS != null && (PS.InBed1 || PS.InBed2 || PS.InBed3))
        {
            GameHUDController.Instance?.SetBalloonSitPrompt(false, false);
            return;
        }

        bool canSitOrExit = insideBalloon || IsPlayerNearBasket();
        GameHUDController.Instance?.SetBalloonSitPrompt(canSitOrExit, insideBalloon);

        if (!canSitOrExit) return;

        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            if (insideBalloon)
                ExitBalloon();
            else if (FPS == null || FPS.AbleToMove)
                SitInBalloon();
        }
    }

    private bool IsPlayerIncapacitated()
    {
        if (PS != null && (PS.Killed || PS.IsJumpscared)) return true;
        if (FPS != null && FPS.SystemDay != null && FPS.SystemDay.WakingUp) return true;
        return false;
    }

    private bool IsPlayerNearBasket()
    {
        if (_playerInZone) return true;
        if (FPS == null || !IsBasketPlaced()) return false;

        Vector3 anchor = _insideTeleport != null ? _insideTeleport.position : basketPlacedObject.transform.position;
        return Vector3.Distance(FPS.transform.position, anchor) <= sitInteractDistance;
    }

    public void SetPlayerInsideBasket(bool inside)
    {
        _playerInZone = inside;
    }

    public void SitInBalloon()
    {
        if (!IsBasketPlaced() || floating || insideBalloon) return;

        if (FPS != null)
        {
            var cc = FPS.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            Vector3 seatPos = _insideTeleport != null
                ? _insideTeleport.position
                : basketPlacedObject.transform.position;
            if (exteriorPositionTeleport != null)
                seatPos.y = exteriorPositionTeleport.position.y;
            FPS.transform.position = seatPos;

            FPS.isAllowedToMove = false;
            FPS.AbleToMove = true;
            FPS.CamK = true;

            if (_playerMovement == null) _playerMovement = FPS.GetComponent<PlayerMovement>();
            _playerMovement?.ResetVelocity();
        }

        insideBalloon = true;
        GameHUDController.Instance?.SetBalloonSitPrompt(true, true);
    }

    public void ExitBalloon()
    {
        if (!insideBalloon) return;
        insideBalloon = false;

        if (playerStuff != null && _hasOriginalParent && playerStuff.parent != _originalPlayerStuffParent)
            playerStuff.SetParent(_originalPlayerStuffParent, true);

        if (FPS != null)
        {
            Transform exitPoint = exteriorPositionTeleport != null ? exteriorPositionTeleport : _outsideTeleport;
            if (exitPoint != null)
                FPS.transform.position = exitPoint.position;

            var cc = FPS.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;

            FPS.isAllowedToMove = true;
            FPS.AbleToMove = true;
            FPS.CamK = true;

            if (_playerMovement == null) _playerMovement = FPS.GetComponent<PlayerMovement>();
            _playerMovement?.ResetVelocity();
        }

        GameHUDController.Instance?.SetBalloonSitPrompt(IsPlayerNearBasket() && IsBasketPlaced(), false);
    }

    public void TurnGasValve(PickRay pickRay = null)
    {
        SyncRouteChecks();
        if (!AreAllPartsPlaced())
        {
            pickRay?.TimedTextInitiate("I need to assemble all 3 balloon parts first");
            return;
        }
        if (propaneTank == null || !propaneTank.activeInHierarchy || valveGas == null || !valveGas.activeInHierarchy)
        {
            pickRay?.TimedTextInitiate("I need to place the propane tank and gas valve first");
            return;
        }
        if (valveTurned) return;

        valveTurned = true;

        var anim = valveGas.GetComponent<Animation>();
        if (anim != null)
        {
            var clip = anim.GetClip("TurnOnGas");
            if (clip != null)
            {
                anim["TurnOnGas"].wrapMode = WrapMode.ClampForever;
                anim.Rewind("TurnOnGas");
                anim.Play("TurnOnGas");
            }
        }

        var valveAudio = valveGas.GetComponent<AudioSource>();
        if (valveAudio != null) valveAudio.Play();

        if (gasSFX != null && !gasSFX.activeSelf)
            gasSFX.SetActive(true);
    }

    public void TryLightBurner(Inventory inv, PickRay pickRay = null)
    {
        if (valveGasOn) return;
        SyncRouteChecks();

        if (E == null || E.ERC == null || !E.ERC.ballonAvailable)
        {
            pickRay?.TimedTextInitiate("I need more parts assembled before I light the fire");
            return;
        }

        if (!valveTurned)
        {
            pickRay?.TimedTextInitiate("I need to turn on the gas valve first");
            return;
        }

        if (inv == null || !inv.IsHolding("Matches"))
        {
            pickRay?.TimedTextInitiate("I need matches");
            return;
        }

        if (pickRay != null) pickRay.OffHoldingItemLogic();
        else inv.ConsumeHeldItem();

        if (_flameIgniteAudio != null)
            _flameIgniteAudio.Play();

        valveGasOn = true;
        if (deterioratedBalloon != null) deterioratedBalloon.SetActive(false);
        if (flameThrowerTop != null) flameThrowerTop.SetActive(true);
        if (fireGas != null) fireGas.SetActive(true);
        if (gasSFX != null) gasSFX.SetActive(true);
    }

    public void TurnOnBurner(PickRay pickRay = null)
    {
        var inv = _inventory != null ? _inventory : Object.FindFirstObjectByType<Inventory>();
        TryLightBurner(inv, pickRay);
    }

    public void BalloonContainPlayer()
    {
        SitInBalloon();
    }

    public void EnterHotAirBalloon()
    {
        SitInBalloon();
    }

    public void TryPlaceFromInventory(Inventory inv, PickRay pickRay)
    {
        if (inv == null || E == null || E.ERC == null) return;
        if (inv.IsHolding("BalloonPack1"))
        {
            inv.ConsumeHeldItem();
            if (basketPlacedObject != null) basketPlacedObject.SetActive(true);
        }
        else if (inv.IsHolding("BalloonPack2") && IsBasketPlaced())
        {
            inv.ConsumeHeldItem();
            if (ballonPart1 != null) ballonPart1.SetActive(true);
        }
        else if (inv.IsHolding("BalloonPack3") && ballonPart1 != null && ballonPart1.activeInHierarchy)
        {
            inv.ConsumeHeldItem();
            if (ballonPart2 != null) ballonPart2.SetActive(true);
            E.ERC.SetMaxBalloon();
        }
        else if (inv.IsHolding("PropaneTank"))
        {
            if (!AreAllPartsPlaced())
            {
                pickRay?.TimedTextInitiate("I need to assemble all 3 balloon parts first");
                return;
            }
            inv.ConsumeHeldItem();
            E.ERC.propaneTankPlaced = true;
            if (propaneTank != null) propaneTank.SetActive(true);
        }
        else if (inv.IsHolding("Valve"))
        {
            if (propaneTank == null || !propaneTank.activeInHierarchy)
            {
                pickRay?.TimedTextInitiate("I need to place the propane tank first");
                return;
            }
            inv.ConsumeHeldItem();
            E.ERC.PutValveOn();
            if (valveGas != null) valveGas.SetActive(true);
        }
        else
        {
            pickRay?.TimedTextInitiate("I need the balloon basket");
        }
    }
}

public class HotAirBalloonEnterZone : MonoBehaviour
{
    public BalloonLogic owner;

    private void OnTriggerEnter(Collider other)
    {
        if (owner != null && other.CompareTag("Player"))
            owner.SetPlayerInsideBasket(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (owner != null && other.CompareTag("Player"))
            owner.SetPlayerInsideBasket(false);
    }
}
