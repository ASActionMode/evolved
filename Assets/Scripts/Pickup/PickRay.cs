using System.Collections;
using UnityEngine;
using Granny3OSP.Input;
using Granny3OSP.UI;

public class PickRay : MonoBehaviour
{
    [Header("General")]
    public GameObject Button;
    public GameObject Ring;
    public GameObject Drop1;
    public GameObject Player;

    [Header("Raycasting & Drop")]
    public float RaycastDis = 3.2f;
    public float RaycastCheckItemDis = 2.5f;
    public bool CanDropDis = true;
    public float DropForceItem = 3.5f;
    public Transform DropP;

    [Header("Systems")]
    public PlayerStatus PlayerStatus;
    public WindowJumping WJ;
    public Escapes Escapes;

    [Header("Slingshot")]
    public GameObject ShootT;
    public Transform PosShootStone;
    public float ShootSpeed = 32f;
    public float StoneAmount = 3f;
    public GameObject Stone1;
    public GameObject Stone2;
    public GameObject Stone3;
    public GameObject stoneShoot;
    public AudioClip stoneShootSFX;
    public AudioClip reloadSlingSFX;

    [Header("Grenade")]
    public GameObject ThrowG;
    public GameObject LethalGrenade;
    public Transform PosThrowGrenade;
    public float SpeedForceThrowGrenade = 14f;

    [Header("Book")]
    public GameObject BlastT;
    public GameObject MagicBlast;
    public ParticleSystem electricBook;
    public Animation bookAnim;
    public Transform PosShootBlast;
    public Transform PosShootBlastCrouch;
    public GameObject boxColliderOldBook;
    public GameObject boxColliderNewBook;
    public bool hasSoul;
    public float SpeedForceBlast = 25f;

    [Header("Baton")]
    public GameObject batonHand;
    public GameObject AttackT;
    public float distanceAttack = 2.6f;
    public AudioClip hitBaton;
    public GameObject effectHit;

    [Header("Shotgun/s")]
    public GameObject ShootB2;
    public float ImpactS2 = 25f;
    public GameObject MuzzleFront;
    public float Gun2RayDistance = 30f;
    public Transform RayShoot2;
    public float AmmoAmount;
    public Transform ShotgunHandMain;
    public Transform ShotgunHandPipes;
    public Vector3 ShotgunHandMain_ZeroPos;
    public Vector3 ShotgunHandMain_ZeroRot;
    public AudioClip EmptyGun;
    public Animation ShootHead;
    public GameObject BloodEffect;
    public GameObject ExplosionGas;
    public bool IsPOWER;
    public GameObject MoreAmmo;

    [Header("UI Others")]
    public GameObject lockPickUIUsing;
    public GameObject AmmoCounterUI;
    public GameObject AmmoUI1;
    public GameObject AmmoUI2;

    [Header("Objects Prefabs & Others")]
    public GameObject slingShotHand;
    public Animation slingShotAnim;
    public GameObject ShotgunPickHand;
    public GameObject H_DSH;
    public GameObject H_GRE;
    public GameObject H_GRVAS;
    public GameObject H_PAVAS;
    public GameObject H_CO;
    public GameObject H_MOM;
    public GameObject H_BOX1;
    public GameObject H_MAT;
    public GameObject H_BOOK;
    public GameObject ShotgunDrop;
    public GameObject ImpactLord;

    [Header("Text Items")]
    public GameObject T_HighlightItem;
    public GameObject T_NeedShit;
    public string stoneTextHighlight = "Stone";

    [Header("Sound effects")]
    public AudioClip PickUp;
    public AudioClip ImpactSound;

    [Header("Other Important Components")]
    public bool buttonClicked;
    public bool buttonClicked2;
    public EnemyController EnemyControl;
    public EscapeRouteChecks ERC;
    public DiskLogic DL;
    public Inventory Inventory;
    public CrowChimney CC;
    public BalloonLogic BL;
    public Days dayStuff;
    public LayerMask GunLayers;
    public LayerMask DropDistanceCheckLayers;
    public GameObject Noisy1;
    public GameObject Noisy2;
    public LayerMask LayersIncluded;
    public GameObject LockPickUI;
    public GameObject doorCollisionLockPick;
    public GameObject coconutInPlace;
    public GameObject momInPlace;
    public bool vase1Filled;
    public bool vase2Filled;
    public bool placedCoconut;
    public bool pickedCoco;
    public bool pickedMom;
    public bool pickedBook;
    public bool pickedSling;
    public bool shotWithSling;
    public TrainDoor tDoors1;
    public TrainDoor tDoors2;
    public GameObject highlightBalloonSpot;

    [Header("KeyCodes")]
    public KeyCode MainInteract = KeyCode.E;
    public KeyCode DropKey = KeyCode.Space;
    public KeyCode ShootKey = KeyCode.Mouse0;

    private AudioSource _audio;
    private bool _slingCooldown;
    private bool _shotgunInitialized;
    private Coroutine _needHintRoutine;
    private RaycastHit _currentHit;
    private bool _hasHit;
    private LockPickRay _lockPickRay;
    private CashRegisterPuzzle _cashRegisterPuzzle;

    private static readonly (string Token, string ItemName)[] ItemNameAliases =
    {
        ("IntenseCoin", "IntenseCoin"),
        ("GoldCoin", "Coin"),
        ("PadlockKey", "PDKey"),
        ("WeaponKey", "WPKey"),
        ("ElectricSwitch", "ElecSwitch"),
        ("HotAirBalloonPackage_1", "BalloonPack1"),
        ("HotAirBalloonPackage_2", "BalloonPack2"),
        ("HotAirBalloonPackage_3", "BalloonPack3"),
        ("SubmarineAccessKey", "SubKey"),
        ("SecurityRelay", "SecRelay"),
        ("FrictionLocBaton", "Baton"),
        ("SubmarineLever", "SubLever"),
        ("DoorActivator", "DoorActivator"),
        ("HandwheelSubmarine", "Handwheel"),
        ("GasValve", "Valve"),
        ("PaintingCastle", "Painting"),
        ("CastleFigure", "Castle"),
        ("GeneratorCable", "Cable"),
        ("GateFuse", "Fuse"),
        ("VaseGrannyTop", "Vase"),
        ("VaseDown", "Vase"),
        ("VaseGrandpaTop", "Vase2"),
        ("SlendrinaMomHeadOnly", "SlendrinasMother"),
        ("MomBodyInCell", "SlendrinasMother"),
        ("MomBody", "SlendrinasMother")
    };

    private void Start()
    {
        _audio = GetComponent<AudioSource>();
        if (Inventory == null) Inventory = Object.FindFirstObjectByType<Inventory>();
        if (ERC == null) ERC = Object.FindFirstObjectByType<EscapeRouteChecks>();
        if (BL == null) BL = Object.FindFirstObjectByType<BalloonLogic>();
        SyncKeyBindings();
    }

    private void SyncKeyBindings()
    {
        MainInteract = GameSettingsKeys.GetKeyCode(GameSettingsKeys.PrimaryKey, KeyCode.E);
        DropKey = GameSettingsKeys.GetKeyCode(GameSettingsKeys.DropKey, KeyCode.Space);
        ShootKey = GameSettingsKeys.GetKeyCode(GameSettingsKeys.WeaponKey, KeyCode.Mouse0);
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        if (PlayerStatus != null && (PlayerStatus.Killed || PlayerStatus.IsJumpscared)) return;
        if (dayStuff != null && dayStuff.WakingUp) return;

        SyncKeyBindings();
        UpdateWeaponHUD();
        HandleWeaponActions();
        ScanInteractables();

        if (InputAssetManager.Instance.DropPressed)
            CheckItemDropping();
    }

    private void UpdateWeaponHUD()
    {
        bool holdingShotgun = ShotgunPickHand != null && ShotgunPickHand.activeInHierarchy;
        bool holdingSlingshot = slingShotHand != null && slingShotHand.activeInHierarchy;
        bool holdingBaton = batonHand != null && batonHand.activeInHierarchy;
        bool holdingBook = H_BOOK != null && H_BOOK.activeInHierarchy;
        bool holdingGrenade = H_GRE != null && H_GRE.activeInHierarchy;

        var hud = GameHUDController.Instance;
        if (hud != null)
        {
            hud.SetAmmoUI(holdingShotgun, Mathf.RoundToInt(AmmoAmount));
            hud.SetStoneUI(Mathf.RoundToInt(StoneAmount));

            string keyLabel = InputAssetManager.Instance.GetSlotDisplayName((int)InputAssetManager.RebindSlot.Weapon);
            if (string.IsNullOrEmpty(keyLabel)) keyLabel = KeyBindManage.FormatKey(ShootKey);
            if (holdingShotgun) hud.SetWeaponPrompt("Gun", keyLabel);
            else if (holdingSlingshot) hud.SetWeaponPrompt("Slingshot", keyLabel);
            else if (holdingBaton) hud.SetWeaponPrompt("Baton", keyLabel);
            else if (holdingBook && hasSoul) hud.SetWeaponPrompt("Book", keyLabel);
            else if (holdingGrenade) hud.SetWeaponPrompt("Grenade", keyLabel);
            else hud.SetWeaponPrompt("", keyLabel);
        }

        if (Stone1 != null) Stone1.SetActive(StoneAmount >= 1f);
        if (Stone2 != null) Stone2.SetActive(StoneAmount >= 2f);
        if (Stone3 != null) Stone3.SetActive(StoneAmount >= 3f);

        if (PlayerStatus != null)
            PlayerStatus.HasTeddy = Inventory != null && Inventory.IsHolding("Teddy");
    }

    private void HandleWeaponActions()
    {
        if (!InputAssetManager.Instance.WeaponPressed && !buttonClicked) return;
        buttonClicked = false;

        if (ShotgunPickHand != null && ShotgunPickHand.activeInHierarchy)
        {
            ShootGun2();
        }
        else if (slingShotHand != null && slingShotHand.activeInHierarchy && !_slingCooldown)
        {
            ShootSlingshot();
        }
        else if (batonHand != null && batonHand.activeInHierarchy)
        {
            AttackBaton();
        }
        else if (H_BOOK != null && H_BOOK.activeInHierarchy && hasSoul)
        {
            FireMagicBook();
        }
        else if (H_GRE != null && H_GRE.activeInHierarchy)
        {
            ThrowGrenade();
        }
    }

    private void ScanInteractables()
    {
        float dist = RaycastDis > 0f ? RaycastDis : 3.2f;
        int mask = LayersIncluded.value != 0 ? LayersIncluded.value : ~0;
        _hasHit = Physics.Raycast(transform.position, transform.forward, out _currentHit, dist, mask);

        bool canPick = false;
        string highlight = "";
        bool interactPressed = InputAssetManager.Instance.PrimaryInteractPressed || buttonClicked2;
        buttonClicked2 = false;

        if (_hasHit)
        {
            GameObject go = _currentHit.collider.gameObject;
            string goName = go.name;

            if (_currentHit.collider.CompareTag("shotgun"))
            {
                canPick = true;
                highlight = "Double barrel shotgun";
                if (interactPressed)
                    PickShooty(_currentHit.collider.gameObject);
            }
            else if (_currentHit.collider.CompareTag("ammo"))
            {
                bool holdingShotgun = ShotgunPickHand != null && ShotgunPickHand.activeInHierarchy;
                canPick = true;
                highlight = "Shotgun ammo";
                if (interactPressed)
                {
                    if (!holdingShotgun)
                    {
                        TimedTextInitiate("I need the shotgun");
                    }
                    else if (AmmoAmount < 2f)
                    {
                        AmmoAmount = Mathf.Clamp(AmmoAmount + 1f, 0f, 2f);
                        _currentHit.collider.gameObject.SetActive(false);
                        if (_audio != null && PickUp != null) _audio.PlayOneShot(PickUp);
                        if (ShotgunPickHand.TryGetComponent<Animation>(out var sgAnim))
                        {
                            string loadClip = sgAnim.GetClip("Load_0") != null ? "Load_0" : (sgAnim.GetClip("Reload") != null ? "Reload" : null);
                            if (!string.IsNullOrEmpty(loadClip))
                            {
                                sgAnim.Rewind(loadClip);
                                sgAnim.Play(loadClip);
                            }
                        }
                    }
                    else
                    {
                        TimedTextInitiate("Ammo is full");
                    }
                }
            }
            else if (goName.Equals("LockpickOnTheGround", System.StringComparison.OrdinalIgnoreCase))
            {
                canPick = true;
                highlight = "Lockpick";
                if (interactPressed)
                {
                    if (_lockPickRay == null) _lockPickRay = Object.FindFirstObjectByType<LockPickRay>();
                    _lockPickRay?.GrantLockpick();
                    go.SetActive(false);
                    if (_audio != null && PickUp != null) _audio.PlayOneShot(PickUp);
                }
            }
            else if (IsStonePickable(go))
            {
                canPick = true;
                highlight = string.IsNullOrEmpty(stoneTextHighlight) ? "Stone" : stoneTextHighlight;
                if (interactPressed && StoneAmount < 3f)
                {
                    bool wasEmpty = StoneAmount <= 0f;
                    StoneAmount += 1f;
                    go.SetActive(false);
                    if (_audio != null && PickUp != null) _audio.PlayOneShot(PickUp);
                    if (wasEmpty && slingShotHand != null && slingShotHand.activeInHierarchy && !_slingCooldown)
                        PlaySlingshotReloadVisual();
                }
            }
            else if (IsEnemySlingshot(go))
            {
                canPick = true;
                highlight = "Slingshot";
                if (interactPressed)
                    PickEnemySlingshot(go);
            }
            else
            {
                ItemDefs def = MatchItemDef(go);
                if (def != null)
                {
                    canPick = true;
                    highlight = string.IsNullOrEmpty(def.textHighlighted) ? def.itemName : def.textHighlighted;
                    if (interactPressed)
                    {
                        DropShotgunIfHolding();
                        if (slingShotHand != null) slingShotHand.SetActive(false);
                        Inventory.PickupItem(def.itemName, go);
                        OnSpecialItemPicked(def.itemName);
                        if (def.itemName.Equals("Slingshot", System.StringComparison.OrdinalIgnoreCase))
                        {
                            if (EnemyControl == null) EnemyControl = Object.FindFirstObjectByType<EnemyController>();
                            if (EnemyControl != null && go == EnemyControl.GrannyDeathDroppedSlingshot)
                            {
                                EnemyControl.GrannyDeathDroppedSlingshot = null;
                                EnemyControl.SetGrannyHasSlingshot(false);
                            }
                        }
                    }
                }
                else if (TryCheckWorldInteraction(go, out highlight, false))
                {
                    canPick = true;
                    if (interactPressed)
                        TryCheckWorldInteraction(go, out highlight, true);
                }
            }
        }

        if (PlayerInteraction.Instance != null)
        {
            PlayerInteraction.Instance.IsHoveringItem = canPick;
            PlayerInteraction.Instance.ActiveItemHighlight = highlight;
        }

        GameHUDController.Instance?.SetItemHighlight(highlight);
        bool doorHover = PlayerInteraction.Instance != null && PlayerInteraction.Instance.IsHoveringDoorOrInteractable;
        bool climbHover = PlayerInteraction.Instance != null && PlayerInteraction.Instance.IsHoveringClimb;
        GameHUDController.Instance?.SetReticleState(doorHover, canPick, climbHover);
    }

    public bool IsWorldPickableItem(GameObject go)
    {
        if (go == null || go.layer == 2) return false;
        if (Inventory == null) Inventory = Object.FindFirstObjectByType<Inventory>();
        if (go.CompareTag("shotgun") || go.CompareTag("ammo")) return true;
        if (IsEnemySlingshot(go)) return true;
        if (go.name.Equals("LockpickOnTheGround", System.StringComparison.OrdinalIgnoreCase)) return true;
        if (IsStonePickable(go)) return true;
        return MatchItemDef(go) != null;
    }

    private static bool IsEnemySlingshot(GameObject go)
    {
        return go != null && go.name.Equals("SlingshotHandGranny", System.StringComparison.OrdinalIgnoreCase);
    }

    private void PickEnemySlingshot(GameObject worldSlingshot)
    {
        DropShotgunIfHolding();
        if (slingShotHand != null) slingShotHand.SetActive(false);
        if (worldSlingshot != null) worldSlingshot.SetActive(false);
        Inventory?.PickupItem("Slingshot", null);
        OnSpecialItemPicked("Slingshot");
        if (EnemyControl == null) EnemyControl = Object.FindFirstObjectByType<EnemyController>();
        EnemyControl?.SetGrannyHasSlingshot(false);
    }

    private static bool IsStonePickable(GameObject go)
    {
        if (go.GetComponent<StoneLogic>() != null) return true;
        string n = go.name;
        if (n.Equals("StoneReadySlingshotHand", System.StringComparison.OrdinalIgnoreCase)) return true;
        return go.layer == 7 && n.IndexOf("Stone", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private ItemDefs FindItemDefByName(string itemName)
    {
        if (Inventory == null || Inventory.ItemDefs == null || string.IsNullOrEmpty(itemName)) return null;
        foreach (var def in Inventory.ItemDefs)
        {
            if (def != null && !string.IsNullOrEmpty(def.itemName) &&
                def.itemName.Equals(itemName, System.StringComparison.OrdinalIgnoreCase))
                return def;
        }
        return null;
    }

    private ItemDefs MatchItemDef(GameObject go)
    {
        if (Inventory == null || Inventory.ItemDefs == null || go == null) return null;
        string n = go.name;

        // Placement triggers, locks, preset containers, IgnoreRaycast props (e.g. crib Teddy), and structure geometry are never directly pickable.
        if (go.layer == 2 || go.layer == 10 || go.CompareTag("floor"))
            return null;

        bool isDoorActivatorPickup =
            n.Equals("DoorActivator", System.StringComparison.OrdinalIgnoreCase) ||
            n.Equals("DoorActivatorAttached", System.StringComparison.OrdinalIgnoreCase);

        if (n.IndexOf("Collider", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Trigger", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Preset", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("SpotReposition", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Room", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            (n.IndexOf("Door", System.StringComparison.OrdinalIgnoreCase) >= 0 && !isDoorActivatorPickup) ||
            n.IndexOf("Window", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Cabinet", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Glass", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Floor", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Holder", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Frame", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("InPlace", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Placed", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return null;

        for (int i = 0; i < ItemNameAliases.Length; i++)
        {
            if (n.IndexOf(ItemNameAliases[i].Token, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var mapped = FindItemDefByName(ItemNameAliases[i].ItemName);
                if (mapped != null) return mapped;
            }
        }

        var seedData = go.GetComponent<ItemSeedData>() ?? (go.layer == 7 ? go.GetComponentInParent<ItemSeedData>() : null);
        if (seedData != null && seedData.enabled && !string.IsNullOrEmpty(seedData.itemName))
        {
            var seedDef = FindItemDefByName(seedData.itemName);
            if (seedDef != null) return seedDef;
        }

        bool isPickableBody = go.layer == 7 || (go.TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic);
        if (!isPickableBody) return null;
        if (n.IndexOf("Lock", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            n.IndexOf("Hand", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return null;

        ItemDefs bestMatch = null;
        int bestLen = 0;
        foreach (var def in Inventory.ItemDefs)
        {
            if (def == null || string.IsNullOrEmpty(def.itemName)) continue;
            if (n.IndexOf(def.itemName, System.StringComparison.OrdinalIgnoreCase) >= 0 && def.itemName.Length > bestLen)
            {
                bestMatch = def;
                bestLen = def.itemName.Length;
            }
        }
        return bestMatch;
    }

    private void OnSpecialItemPicked(string itemName)
    {
        if (itemName.Equals("Coconut", System.StringComparison.OrdinalIgnoreCase)) pickedCoco = true;
        if (itemName.Equals("SlendrinasMother", System.StringComparison.OrdinalIgnoreCase)) pickedMom = true;
        if (itemName.Equals("Book", System.StringComparison.OrdinalIgnoreCase)) pickedBook = true;
        if (itemName.Equals("Slingshot", System.StringComparison.OrdinalIgnoreCase))
        {
            pickedSling = true;
            if (StoneAmount > 0f)
                PlaySlingshotReloadVisual();
        }
    }

    private bool TryCheckWorldInteraction(GameObject go, out string prompt, bool execute)
    {
        prompt = "";

        if (go.name == "BarrelWithWater")
        {
            bool holdingVase1 = Inventory != null && Inventory.IsHolding("Vase");
            bool holdingVase2 = Inventory != null && Inventory.IsHolding("Vase2");
            prompt = (holdingVase1 && !vase1Filled) || (holdingVase2 && !vase2Filled)
                ? "Fill with water"
                : "Water barrel";
            if (execute)
            {
                if (holdingVase1 || holdingVase2)
                {
                    bool alreadyFilled = holdingVase1 ? vase1Filled : vase2Filled;
                    if (alreadyFilled)
                    {
                        TimedTextInitiate("Already filled with water");
                    }
                    else
                    {
                        if (holdingVase1) vase1Filled = true;
                        else vase2Filled = true;

                        var barrelAudio = go.GetComponent<AudioSource>();
                        if (barrelAudio != null) barrelAudio.Play();
                        TimedTextInitiate("Filled vase with water");
                    }
                }
                else
                {
                    TimedTextInitiate("I need a vase to fill with water");
                }
            }
            return true;
        }

        if (WJ != null && (go == WJ.windowOld || go == WJ.windowBroken || go == WJ.windowCollision ||
                           go.name == "SubwayCrowbarRoomWindow" || go.name == "SubwayCrowbarRoomCollisionWindowGlass"))
        {
            if (!WJ.canJump)
            {
                // Subway Crowbar Room glass can only be broken by shooting it with the Slingshot, never pried.
                return false;
            }

            prompt = "Jump through window";
            if (execute)
                WJ.JumpInside();
            return true;
        }

        if (go.name == "TurnOnFlameCollision" && BL != null)
        {
            if (BL.valveGasOn) return false;
            prompt = "Light burner";
            if (execute)
                BL.TryLightBurner(Inventory, this);
            return true;
        }

        if (go.name == "GasValve_InPlace" && BL != null)
        {
            if (BL.valveTurned) return false;
            prompt = "Turn gas valve";
            if (execute)
                BL.TurnGasValve(this);
            return true;
        }

        if (go.name == "PlaceBasketCollision" && BL != null)
        {
            prompt = "Place balloon basket";
            if (execute)
            {
                if (Inventory != null && Inventory.IsHolding("BalloonPack1"))
                {
                    if (go.TryGetComponent<RegPuzzle>(out var basketPuzzle) && basketPuzzle.enabled)
                        basketPuzzle.Interacted();
                    else
                        BL.TryPlaceFromInventory(Inventory, this);
                }
                else
                {
                    TimedTextInitiate("I need the balloon basket");
                }
            }
            return true;
        }

        if (go.name == "HotAirBalloonTopCollider" && BL != null)
        {
            prompt = "Place balloon burner";
            if (execute && go.TryGetComponent<RegPuzzle>(out var topPuzzle) && topPuzzle.enabled)
                topPuzzle.Interacted();
            return true;
        }

        if (go.name == "BalloonCollider" && BL != null)
        {
            prompt = "Place balloon";
            if (execute && go.TryGetComponent<RegPuzzle>(out var balloonPuzzle) && balloonPuzzle.enabled)
                balloonPuzzle.Interacted();
            return true;
        }

        if (go.name == "PropaneTank_Collider" && BL != null)
        {
            prompt = "Place propane tank";
            if (execute)
            {
                if (!BL.AreAllPartsPlaced())
                {
                    TimedTextInitiate("I need to assemble all 3 balloon parts first");
                }
                else if (go.TryGetComponent<RegPuzzle>(out var propanePuzzle) && propanePuzzle.enabled)
                {
                    propanePuzzle.Interacted();
                }
            }
            return true;
        }

        if (go.name == "GasValve_Collider" && BL != null)
        {
            prompt = "Place gas valve";
            if (execute && go.TryGetComponent<RegPuzzle>(out var valvePuzzle) && valvePuzzle.enabled)
                valvePuzzle.Interacted();
            return true;
        }

        var ticketBot = go.GetComponentInParent<TicketControlBot>();
        if (ticketBot != null && !ticketBot.dead && !ticketBot.gaveTicket)
        {
            bool hasTicket = PlayerStatus != null && PlayerStatus.HasTrainTicket;
            prompt = hasTicket ? "Give train ticket" : "Ticket robot";
            if (execute)
            {
                if (hasTicket)
                {
                    PlayerStatus.ConsumeTrainTicket();
                    ticketBot.GiveTicket();
                }
                else
                {
                    TimedTextInitiate("I need a train ticket");
                }
            }
            return true;
        }

        var puzzle = go.GetComponentInParent<RegPuzzle>();
        if (puzzle != null && puzzle.enabled)
        {
            //prompt = "Interact";
            if (execute) puzzle.Interacted();
            return true;
        }

        var interactive = go.GetComponentInParent<Interactive>();
        if (interactive != null && interactive.enabled)
        {
            prompt = interactive.gameObject.name;
            if (execute)
            {
                if (interactive.gameObject.name == "PaperNumberPadCashRegister")
                {
                    if (_cashRegisterPuzzle == null)
                        _cashRegisterPuzzle = Object.FindFirstObjectByType<CashRegisterPuzzle>();
                    _cashRegisterPuzzle?.ShowPaperCodeOnHUD();
                }
                else if (interactive.gameObject.name == "TrainTicket")
                {
                    PlayerStatus?.GrantTrainTicket();
                    interactive.gameObject.SetActive(false);
                }
                interactive.Interacted();
            }
            return true;
        }

        if (go.name == "PaperNumberPadCashRegister")
        {
            prompt = "Cash register note";
            if (execute)
            {
                if (_cashRegisterPuzzle == null)
                    _cashRegisterPuzzle = Object.FindFirstObjectByType<CashRegisterPuzzle>();
                _cashRegisterPuzzle?.ShowPaperCodeOnHUD();
            }
            return true;
        }

        var coco = go.GetComponentInParent<CocoCut>(true);
        var guilAnim = go.GetComponentInParent<GuillotineAnim>(true);
        if (coco == null && guilAnim != null)
            coco = guilAnim.GetComponentInChildren<CocoCut>(true);

        if (coco != null || guilAnim != null)
        {
            if (guilAnim != null && guilAnim.IsRunning)
                return false;

            if (coco != null && !coco.IsCoconutSliced)
            {
                bool holdingCoco = Inventory != null && Inventory.IsHolding("Coconut");
                prompt = holdingCoco ? "Cut Coconut" : "A Guillotine";
                if (execute)
                {
                    if (holdingCoco)
                    {
                        Inventory.ConsumeHeldItem();
                        if (guilAnim != null) guilAnim.Start1();
                        coco.UseGuillotine();
                    }
                    else
                    {
                        TimedTextInitiate("I need a coconut");
                        if (guilAnim != null && go.name.IndexOf("Handle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                            guilAnim.Start1();
                    }
                }
                return true;
            }

            if (guilAnim != null)
            {
                prompt = "Guillotine";
                if (execute) guilAnim.Start1();
                return true;
            }
        }

        var melon = go.GetComponentInParent<MelonContainItem>();
        if (melon != null)
        {
            prompt = "Cut";
            if (execute)
            {
                if (Inventory != null && Inventory.IsHolding("Crowbar"))
                    melon.OpenMelon();
                else TimedTextInitiate("I need something sharp");
            }
            return true;
        }

        var cash = go.GetComponentInParent<CashRegisterPuzzle>();
        if (cash != null)
        {
            prompt = "Cash register";
            if (execute)
            {
                if (Inventory != null && Inventory.IsHolding("Coin"))
                {
                    Inventory.ConsumeHeldItem();
                    cash.InsertCoin();
                }
                else TimedTextInitiate("I need a coin");
            }
            return true;
        }

        string name = go.name;
        if (name == "VasePlacementCollider1" || name == "VasePlacementCollider2")
        {
            bool v1 = name == "VasePlacementCollider1";
            if ((v1 && DL != null && DL.vaseGrannyFilled) || (!v1 && DL != null && DL.vaseGrandpaFilled))
                return false;

            prompt = "Place vase";
            if (execute)
            {
                string req = v1 ? "Vase" : "Vase2";
                if (Inventory != null && Inventory.IsHolding(req))
                {
                    bool isFilled = v1 ? vase1Filled : vase2Filled;
                    if (!isFilled)
                    {
                        TimedTextInitiate("I need to fill the vase with water");
                        return true;
                    }

                    Inventory.ConsumeHeldItem();
                    if (v1)
                    {
                        if (DL != null)
                        {
                            DL.vaseGrannyFilled = true;
                            if (DL.vaseGranny != null) DL.vaseGranny.SetActive(true);
                        }
                    }
                    else
                    {
                        if (DL != null)
                        {
                            DL.vaseGrandpaFilled = true;
                            if (DL.vaseGrandpa != null) DL.vaseGrandpa.SetActive(true);
                        }
                    }
                }
                else TimedTextInitiate("I need the missing vase");
            }
            return true;
        }

        if (name == "BookPlaceNoMagicCollider" && pickedBook && !hasSoul)
        {
            prompt = "Capture soul";
            if (execute) CaptureSoulBook();
            return true;
        }

        return false;
    }

    public void PickShooty()
    {
        if (_hasHit && _currentHit.collider != null)
            PickShooty(_currentHit.collider.gameObject);
    }

    public void PickShooty(GameObject worldShotgun)
    {
        Inventory?.DropLogic();
        if (worldShotgun != null) worldShotgun.SetActive(false);
        if (EnemyControl == null) EnemyControl = Object.FindFirstObjectByType<EnemyController>();
        EnemyControl?.SetGrandpaHasShotgun(false);
        if (!_shotgunInitialized)
        {
            _shotgunInitialized = true;
            if (AmmoAmount <= 0f) AmmoAmount = 2f;
        }
        if (ShotgunPickHand != null)
        {
            ShotgunPickHand.SetActive(true);
            if (ShotgunHandMain != null)
            {
                ShotgunHandMain.localPosition = ShotgunHandMain_ZeroPos;
                ShotgunHandMain.localRotation = Quaternion.Euler(ShotgunHandMain_ZeroRot);
            }
            if (ShotgunPickHand.TryGetComponent<Animation>(out var anim))
            {
                string clip = AmmoAmount > 0f ? "PickUpShooty" : "PickUpShootyEmpty";
                if (anim.GetClip(clip) == null) clip = anim.GetClip("PickUpShooty") != null ? "PickUpShooty" : null;
                if (!string.IsNullOrEmpty(clip))
                {
                    anim.Rewind(clip);
                    anim.Play(clip);
                }
            }
        }
        if (_audio != null && PickUp != null) _audio.PlayOneShot(PickUp);
    }

    public void ShootGun2()
    {
        if (AmmoAmount <= 0f)
        {
            if (EmptyGun != null)
            {
                AudioSource clickSrc = (ShotgunPickHand != null && ShotgunPickHand.TryGetComponent<AudioSource>(out var handAudio))
                    ? handAudio
                    : _audio;
                if (clickSrc != null) clickSrc.PlayOneShot(EmptyGun);
            }
            return;
        }

        AmmoAmount -= 1f;
        if (ShotgunPickHand != null && ShotgunPickHand.TryGetComponent<Animation>(out var sgAnim))
        {
            string shootClip = AmmoAmount <= 0f && sgAnim.GetClip("ShootShootyEmpty") != null
                ? "ShootShootyEmpty"
                : (sgAnim.GetClip("ShootShooty") != null ? "ShootShooty" : null);
            if (!string.IsNullOrEmpty(shootClip))
            {
                sgAnim.Rewind(shootClip);
                sgAnim.Play(shootClip);
            }
        }
        if (MuzzleFront != null)
        {
            if (MuzzleFront.scene.IsValid())
            {
                MuzzleFront.SetActive(false);
                MuzzleFront.SetActive(true);
            }
            else
            {
                Transform barrel = ShotgunHandMain != null ? ShotgunHandMain : transform;
                Vector3 fwd = RayShoot2 != null ? RayShoot2.forward : transform.forward;
                Vector3 muzzlePos = (RayShoot2 != null ? RayShoot2.position : barrel.position) + fwd * 0.75f - transform.up * 0.08f + transform.right * 0.08f;
                var fx = Instantiate(MuzzleFront, muzzlePos, Quaternion.LookRotation(fwd));
                Destroy(fx, 1.5f);
            }
        }
        if (ShootHead != null)
        {
            string headClip = ShootHead.GetClip("playerShootNew") != null ? "playerShootNew"
                : (ShootHead.GetClip("playerShoot") != null ? "playerShoot" : null);
            if (!string.IsNullOrEmpty(headClip))
            {
                ShootHead.Rewind(headClip);
                ShootHead.Play(headClip);
            }
            else
            {
                ShootHead.Rewind();
                ShootHead.Play();
            }
        }
        SoundTrigger.SpawnNoise(Noisy1, transform.position, Quaternion.identity);

        Vector3 origin = RayShoot2 != null ? RayShoot2.position : transform.position;
        Vector3 dir = RayShoot2 != null ? RayShoot2.forward : transform.forward;
        int mask = GunLayers.value != 0 ? GunLayers.value : ~0;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, Gun2RayDistance > 0f ? Gun2RayDistance : 35f, mask))
        {
            var granny = hit.collider.GetComponentInParent<AI_Granny>();
            if (granny != null) { EnemyControl?.GrannyDeathS(0, false); if (BloodEffect != null) Instantiate(BloodEffect, hit.point, Quaternion.identity); return; }

            var grandpa = hit.collider.GetComponentInParent<AI_Grandpa>();
            if (grandpa != null) { EnemyControl?.GrandpaDeathS(0, false); if (BloodEffect != null) Instantiate(BloodEffect, hit.point, Quaternion.identity); return; }

            var alli = hit.collider.GetComponentInParent<AI_Alligator>();
            if (alli != null) { alli.HurtAlligatorWeapon(); return; }

            var crow = hit.collider.GetComponentInParent<CrowChimney>();
            if (crow != null) { crow.KillAssBird(); return; }

            var bot = hit.collider.GetComponentInParent<TicketControlBot>();
            if (bot != null) { bot.DeathUponRobot(); return; }

            var fbot = hit.collider.GetComponentInParent<FacilityBot>();
            if (fbot != null) { fbot.DeathUponRobot(); return; }

            var wj = hit.collider.GetComponentInParent<WindowJumping>() ?? Object.FindFirstObjectByType<WindowJumping>();
            if (wj != null && !wj.initiatedEvent &&
                (hit.collider.gameObject.name == "SubwayCrowbarRoomWindow" ||
                 hit.collider.gameObject.name == "SubwayCrowbarRoomCollisionWindowGlass" ||
                 (wj.windowOld != null && (hit.collider.gameObject == wj.windowOld || hit.collider.transform.IsChildOf(wj.windowOld.transform)))))
            {
                wj.DestroyWindow();
                return;
            }

            var gas = hit.collider.GetComponentInParent<GasExplosion>();
            if (gas != null) { gas.ExplodeGas(); return; }

            var prop = hit.collider.GetComponentInParent<PropaneExplosion>();
            if (prop != null) { prop.Boom(); return; }

            if (hit.rigidbody != null)
                hit.rigidbody.AddForce(dir * ImpactS2, ForceMode.Impulse);
        }
    }

    private void ShootSlingshot()
    {
        if (StoneAmount <= 0f)
        {
            TimedTextInitiate("I need a stone");
            return;
        }
        StoneAmount -= 1f;
        shotWithSling = true;
        _slingCooldown = true;

        if (slingShotAnim != null && slingShotAnim.GetClip("slingshotShoot") != null)
            slingShotAnim.Play("slingshotShoot");
        if (_audio != null && stoneShootSFX != null)
            _audio.PlayOneShot(stoneShootSFX);

        if (stoneShoot != null)
        {
            Vector3 camOrigin = transform.position;
            Vector3 camForward = transform.forward;
            Vector3 targetPoint = RaycastIgnoringOwnRig(camOrigin, camForward, 60f, out RaycastHit aimHit)
                ? aimHit.point
                : camOrigin + camForward * 40f;

            Vector3 sp = PosShootStone != null ? PosShootStone.position : camOrigin + camForward * 0.5f;
            Vector3 toSpawn = sp - camOrigin;
            float spawnDist = toSpawn.magnitude;
            if (Vector3.Dot(toSpawn, camForward) < 0.1f || spawnDist <= 0.01f)
            {
                sp = camOrigin + camForward * 0.45f;
            }
            else if (RaycastIgnoringOwnRig(camOrigin, toSpawn / spawnDist, spawnDist, out RaycastHit spawnObstacle))
            {
                sp = camOrigin + (toSpawn / spawnDist) * Mathf.Max(0.2f, spawnObstacle.distance - 0.1f);
            }

            Quaternion rot = PosShootStone != null ? PosShootStone.rotation : transform.rotation;
            GameObject proj = Instantiate(stoneShoot, sp, rot);
            if (proj.TryGetComponent<StoneEnhanced>(out var se))
                se.isProjectile = true;

            IgnorePlayerRigCollisions(proj);

            Vector3 aimDir = targetPoint - sp;
            Vector3 dir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : camForward;
            float force = ShootSpeed > 1f ? ShootSpeed : 32f;
            var rb = proj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.AddForce(dir * force, ForceMode.Impulse);
            }
        }

        StartCoroutine(TimerResetSling());
    }

    private bool IsOwnRigCollider(Collider col)
    {
        if (col == null) return true;
        if (col.CompareTag("Player")) return true;
        if (Player != null && col.transform.IsChildOf(Player.transform)) return true;
        if (col.transform.IsChildOf(transform.root)) return true;
        if (slingShotHand != null && col.transform.IsChildOf(slingShotHand.transform.root)) return true;
        return false;
    }

    private bool RaycastIgnoringOwnRig(Vector3 origin, Vector3 direction, float maxDistance, out RaycastHit firstValidHit)
    {
        int ignoreMask = ~((1 << 2) | (1 << 8) | (1 << 17) | (1 << 20));
        RaycastHit[] hits = Physics.RaycastAll(origin, direction, maxDistance, ignoreMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].collider == null || IsOwnRigCollider(hits[i].collider))
                continue;
            firstValidHit = hits[i];
            return true;
        }

        firstValidHit = default;
        return false;
    }

    private void IgnorePlayerRigCollisions(GameObject projectile)
    {
        if (projectile == null) return;
        Collider[] projCols = projectile.GetComponentsInChildren<Collider>(true);
        if (projCols.Length == 0) return;

        IgnoreCollidersInHierarchy(projCols, Player != null ? Player.transform : null);
        IgnoreCollidersInHierarchy(projCols, transform.root);
        if (slingShotHand != null)
            IgnoreCollidersInHierarchy(projCols, slingShotHand.transform.root);
    }

    private static void IgnoreCollidersInHierarchy(Collider[] projCols, Transform root)
    {
        if (root == null) return;
        Collider[] cols = root.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < projCols.Length; i++)
        {
            for (int j = 0; j < cols.Length; j++)
            {
                if (projCols[i] != null && cols[j] != null && projCols[i] != cols[j])
                    Physics.IgnoreCollision(projCols[i], cols[j], true);
            }
        }
    }

    private void PlaySlingshotReloadVisual()
    {
        if (slingShotAnim != null && slingShotAnim.GetClip("slingshotReload") != null)
        {
            slingShotAnim.Rewind("slingshotReload");
            slingShotAnim.Play("slingshotReload");
        }
    }

    public void AttackBaton()
    {
        if (batonHand == null) return;
        var anim = batonHand.GetComponent<Animation>();
        if (anim != null && anim.GetClip("batonHit") != null)
            anim.Play("batonHit");

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, distanceAttack > 0f ? distanceAttack : 2.6f))
        {
            if (_audio != null && hitBaton != null) _audio.PlayOneShot(hitBaton);
            if (effectHit != null) Instantiate(effectHit, hit.point, Quaternion.LookRotation(hit.normal));

            var granny = hit.collider.GetComponentInParent<AI_Granny>();
            if (granny != null) granny.dizzy = true;
            var grandpa = hit.collider.GetComponentInParent<AI_Grandpa>();
            if (grandpa != null) grandpa.dizzy = true;
            var bot = hit.collider.GetComponentInParent<TicketControlBot>();
            if (bot != null) bot.DeathUponRobot();
            var fbot = hit.collider.GetComponentInParent<FacilityBot>();
            if (fbot != null) fbot.DeathUponRobot();
        }
    }

    private void FireMagicBook()
    {
        if (MagicBlast == null) return;
        hasSoul = false;
        if (electricBook != null) electricBook.Stop();
        if (bookAnim != null && bookAnim.GetClip("BookBlast") != null)
            bookAnim.Play("BookBlast");

        Transform sp = PosShootBlast != null ? PosShootBlast : transform;
        GameObject blast = Instantiate(MagicBlast, sp.position, sp.rotation);
        var rb = blast.GetComponent<Rigidbody>();
        if (rb != null)
            rb.AddForce(transform.forward * SpeedForceBlast, ForceMode.Impulse);

        if (boxColliderOldBook != null) boxColliderOldBook.SetActive(true);
        if (boxColliderNewBook != null) boxColliderNewBook.SetActive(false);
    }

    private void ThrowGrenade()
    {
        if (LethalGrenade == null) return;
        Inventory?.ConsumeHeldItem();
        if (H_GRE != null) H_GRE.SetActive(false);
        Vector3 sp = PosThrowGrenade != null ? PosThrowGrenade.position : transform.position + transform.forward * 0.5f;
        GameObject g = Instantiate(LethalGrenade, sp, Quaternion.identity);
        var rb = g.GetComponent<Rigidbody>();
        if (rb != null)
            rb.AddForce(transform.forward * SpeedForceThrowGrenade, ForceMode.Impulse);
    }

    private IEnumerator TimerResetSling()
    {
        yield return new WaitForSeconds(0.55f);
        if (StoneAmount > 0f)
        {
            if (slingShotAnim != null && slingShotAnim.GetClip("slingshotReload") != null)
            {
                slingShotAnim.Rewind("slingshotReload");
                slingShotAnim.Play("slingshotReload");
            }
            if (_audio != null && reloadSlingSFX != null)
                _audio.PlayOneShot(reloadSlingSFX);
        }
        else if (slingShotAnim != null)
        {
            string normalClip = slingShotAnim.GetClip("slingshotNormal") != null ? "slingshotNormal"
                : (slingShotAnim.GetClip("slingshotIdle") != null ? "slingshotIdle" : null);
            if (!string.IsNullOrEmpty(normalClip))
            {
                slingShotAnim.Rewind(normalClip);
                slingShotAnim.Play(normalClip);
            }
        }
        _slingCooldown = false;
    }

    public void CaptureSoulBook()
    {
        hasSoul = true;
        if (electricBook != null) electricBook.Play();
        if (boxColliderOldBook != null) boxColliderOldBook.SetActive(false);
        if (boxColliderNewBook != null) boxColliderNewBook.SetActive(true);
        StartCoroutine(TimerTextSoulStatus());
    }

    private IEnumerator TimerTextSoulStatus()
    {
        TimedTextInitiate("Captured soul");
        yield return new WaitForSeconds(2.5f);
        TurnOffItemTexts();
    }

    public void DeathAction()
    {
        CheckItemDropping();
        OffHoldingItemLogic();
        TurnOffItemTexts();
    }

    private bool DropShotgunIfHolding()
    {
        if (ShotgunPickHand == null || !ShotgunPickHand.activeInHierarchy) return false;
        ShotgunPickHand.SetActive(false);
        if (ShotgunDrop != null)
        {
            Vector3 pos = DropP != null ? DropP.position : transform.position + transform.forward * 0.8f;
            Vector3 toPos = pos - transform.position;
            float dist = toPos.magnitude;
            if (dist > 0.05f)
            {
                int wallMask = ~((1 << 2) | (1 << 7) | (1 << 8) | (1 << 13) | (1 << 20));
                if (Physics.Raycast(transform.position, toPos / dist, out RaycastHit hit, dist, wallMask, QueryTriggerInteraction.Ignore))
                    pos = transform.position + (toPos / dist) * Mathf.Max(0.25f, hit.distance - 0.12f);
            }
            GameObject s = Instantiate(ShotgunDrop, pos, Quaternion.identity);
            var rb = s.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.WakeUp();
                rb.AddForce(transform.forward * DropForceItem, ForceMode.VelocityChange);
            }
        }
        GameHUDController.Instance?.SetAmmoUI(false, 0);
        return true;
    }

    public void CheckItemDropping()
    {
        if (DropShotgunIfHolding())
            return;

        if (slingShotHand != null && slingShotHand.activeInHierarchy)
        {
            slingShotHand.SetActive(false);
        }

        if (Inventory == null) Inventory = Object.FindFirstObjectByType<Inventory>();
        Inventory?.DropLogic();
    }

    public void FellObjectDining()
    {
        SoundTrigger.SpawnNoise(Noisy1, transform.position, Quaternion.identity);
    }

    public void FellObjectMoat()
    {
        SoundTrigger.SpawnNoise(Noisy2, transform.position, Quaternion.identity);
    }

    public void OffHoldingItemLogic()
    {
        if (ShotgunPickHand != null) ShotgunPickHand.SetActive(false);
        if (slingShotHand != null) slingShotHand.SetActive(false);
        if (batonHand != null) batonHand.SetActive(false);
        if (H_BOOK != null) H_BOOK.SetActive(false);
        if (H_GRE != null) H_GRE.SetActive(false);
        Inventory?.ConsumeHeldItem();
        GameHUDController.Instance?.SetAmmoUI(false, 0);
        GameHUDController.Instance?.SetStoneUI(0);
        GameHUDController.Instance?.SetDropPrompt(false);
        string weaponLabel = InputAssetManager.Instance.GetSlotDisplayName((int)InputAssetManager.RebindSlot.Weapon);
        GameHUDController.Instance?.SetWeaponPrompt("", string.IsNullOrEmpty(weaponLabel) ? KeyBindManage.FormatKey(ShootKey) : weaponLabel);
    }

    public void TimedTextInitiate(string t)
    {
        if (_needHintRoutine != null) StopCoroutine(_needHintRoutine);
        _needHintRoutine = StartCoroutine(ShowNeedHintRoutine(t));
    }

    private IEnumerator ShowNeedHintRoutine(string t)
    {
        GameHUDController.Instance?.SetNeedHint(t);
        yield return new WaitForSeconds(2.5f);
        GameHUDController.Instance?.SetNeedHint("");
        _needHintRoutine = null;
    }

    public void StopSetOfTexts()
    {
        if (_needHintRoutine != null) StopCoroutine(_needHintRoutine);
        TurnOffItemTexts();
    }

    public void TurnOffItemTexts()
    {
        GameHUDController.Instance?.SetNeedHint("");
        GameHUDController.Instance?.SetItemHighlight("");
    }
}
