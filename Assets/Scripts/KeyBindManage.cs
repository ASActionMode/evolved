using System;
using System.Collections.Generic;
using UnityEngine;
using Granny3OSP.Input;
using Granny3OSP.UI;

public class KeyBindManage : MonoBehaviour
{
    [Header("KeyCodes Interactions")]
    public GameObject PrimaryB;
    public GameObject SecondaryB;
    public GameObject DropB;
    public GameObject CrouchB;
    public GameObject ShootB;

    [Header("Key Codes")]
    public KeyCode PrimaryInteraction = KeyCode.E;
    public KeyCode SecondaryInteraction = KeyCode.F;
    public KeyCode Dropping = KeyCode.Space;
    public KeyCode Crouching = KeyCode.C;
    public KeyCode Shooting = KeyCode.Mouse0;

    [Header("Variables")]
    public float CurrentKeyBindTab;
    public List<KeyCode> allowedKeys = new List<KeyCode>();
    public bool WaitingForKey;
    public KeyCode NewKey;

    [Header("Others")]
    public GameObject KeyBindMenu;
    public GameObject PressEnterText;

    [Header("Scripts")]
    public PickRay PickRay;
    public DoorRay DoorRay;
    public CrouchHolder CrouchHolder;
    public RayRemoveTraps BearRay;

    private static readonly string[] TabTitles =
    {
        "Primary Interaction",
        "Secondary Interaction",
        "Dropping",
        "Crouch  Standing",
        "Weapon Usage"
    };

    private string _pendingControlPath;
    private string _pendingDisplayName;
    private int _rebindStartFrame = -1;

    private void Start()
    {
        InputAssetManager.EnsureInstance();
        LoadKeyBinds();
        ApplyToGameplayScripts();
        if (GameHUDController.Instance != null)
        {
            GameHUDController.Instance.KeyBindRef = this;
            RefreshUI();
        }
    }

    private void Update()
    {
        if (!WaitingForKey) return;

        // Avoid capturing the mouse click that pressed the Rebind button on the same frame.
        if (Time.frameCount <= _rebindStartFrame) return;

        if (!string.IsNullOrEmpty(_pendingControlPath) && InputAssetManager.Instance.UISubmitPressed)
        {
            ConfirmNewKey();
            return;
        }

        DetectKeyPress();
    }

    private void LoadKeyBinds()
    {
        PrimaryInteraction = GameSettingsKeys.GetKeyCode(GameSettingsKeys.PrimaryKey, KeyCode.E);
        SecondaryInteraction = GameSettingsKeys.GetKeyCode(GameSettingsKeys.SecondaryKey, KeyCode.F);
        Dropping = GameSettingsKeys.GetKeyCode(GameSettingsKeys.DropKey, KeyCode.Space);
        Crouching = GameSettingsKeys.GetKeyCode(GameSettingsKeys.CrouchKey, KeyCode.C);
        Shooting = GameSettingsKeys.GetKeyCode(GameSettingsKeys.WeaponKey, KeyCode.Mouse0);
    }

    private void ApplyToGameplayScripts()
    {
        if (PickRay != null)
        {
            PickRay.MainInteract = PrimaryInteraction;
            PickRay.DropKey = Dropping;
            PickRay.ShootKey = Shooting;
        }
        if (DoorRay != null)
            DoorRay.InteractKey = PrimaryInteraction;
        if (CrouchHolder != null)
            CrouchHolder.CrouchKey = Crouching;
        if (BearRay != null)
            BearRay.KeyInteract = SecondaryInteraction;
    }

    public void StartCurrentTabRebind()
    {
        StartRebind(Mathf.RoundToInt(CurrentKeyBindTab));
    }

    public void StartRebind(int i)
    {
        CurrentKeyBindTab = Mathf.Clamp(i, 0, 4);
        WaitingForKey = true;
        NewKey = KeyCode.None;
        _pendingControlPath = null;
        _pendingDisplayName = null;
        _rebindStartFrame = Time.frameCount;
        RefreshUI();
    }

    public void DetectKeyPress()
    {
        if (InputAssetManager.TryGetPressedBindableControl(out string controlPath, out string displayName))
        {
            _pendingControlPath = controlPath;
            _pendingDisplayName = displayName;
            if (TryParseDisplayKeyCode(controlPath, out KeyCode parsed))
                NewKey = parsed;
            RefreshUI();
        }
    }

    public void ConfirmNewKey()
    {
        if (string.IsNullOrEmpty(_pendingControlPath)) return;

        int tab = Mathf.Clamp(Mathf.RoundToInt(CurrentKeyBindTab), 0, 4);
        InputAssetManager.Instance.SetSlotBinding(tab, _pendingControlPath);

        if (NewKey != KeyCode.None)
        {
            switch (tab)
            {
                case 0:
                    PrimaryInteraction = NewKey;
                    PlayerPrefs.SetInt(GameSettingsKeys.PrimaryKey, (int)NewKey);
                    break;
                case 1:
                    SecondaryInteraction = NewKey;
                    PlayerPrefs.SetInt(GameSettingsKeys.SecondaryKey, (int)NewKey);
                    break;
                case 2:
                    Dropping = NewKey;
                    PlayerPrefs.SetInt(GameSettingsKeys.DropKey, (int)NewKey);
                    break;
                case 3:
                    Crouching = NewKey;
                    PlayerPrefs.SetInt(GameSettingsKeys.CrouchKey, (int)NewKey);
                    break;
                case 4:
                    Shooting = NewKey;
                    PlayerPrefs.SetInt(GameSettingsKeys.WeaponKey, (int)NewKey);
                    break;
            }
            PlayerPrefs.Save();
        }

        WaitingForKey = false;
        NewKey = KeyCode.None;
        _pendingControlPath = null;
        _pendingDisplayName = null;
        ApplyToGameplayScripts();
        RefreshUI();
    }

    public void BackOrNextTab(int i)
    {
        WaitingForKey = false;
        NewKey = KeyCode.None;
        _pendingControlPath = null;
        _pendingDisplayName = null;
        int next = Mathf.RoundToInt(CurrentKeyBindTab) + i;
        if (next < 0) next = 4;
        if (next > 4) next = 0;
        CurrentKeyBindTab = next;
        RefreshUI();
    }

    public void RefreshUI()
    {
        int tab = Mathf.Clamp(Mathf.RoundToInt(CurrentKeyBindTab), 0, 4);
        string currentLabel = InputAssetManager.Instance.GetSlotDisplayName(tab);
        if (string.IsNullOrEmpty(currentLabel))
        {
            KeyCode fallback = tab switch
            {
                0 => PrimaryInteraction,
                1 => SecondaryInteraction,
                2 => Dropping,
                3 => Crouching,
                _ => Shooting
            };
            currentLabel = FormatKey(fallback);
        }

        bool hasPending = WaitingForKey && !string.IsNullOrEmpty(_pendingControlPath);
        string keyText = WaitingForKey
            ? (hasPending ? _pendingDisplayName : "...")
            : currentLabel;

        GameHUDController.Instance?.UpdateKeybindUI(TabTitles[tab], keyText, hasPending);
    }

    public static string FormatKey(KeyCode k)
    {
        return k switch
        {
            KeyCode.Mouse0 => "LMB",
            KeyCode.Mouse1 => "RMB",
            KeyCode.Mouse2 => "MMB",
            _ => k.ToString()
        };
    }

    private static bool TryParseDisplayKeyCode(string controlPath, out KeyCode keyCode)
    {
        keyCode = KeyCode.None;
        if (string.IsNullOrEmpty(controlPath)) return false;

        if (controlPath.Equals("<Mouse>/leftButton", StringComparison.OrdinalIgnoreCase)) { keyCode = KeyCode.Mouse0; return true; }
        if (controlPath.Equals("<Mouse>/rightButton", StringComparison.OrdinalIgnoreCase)) { keyCode = KeyCode.Mouse1; return true; }
        if (controlPath.Equals("<Mouse>/middleButton", StringComparison.OrdinalIgnoreCase)) { keyCode = KeyCode.Mouse2; return true; }
        if (controlPath.Equals("<Mouse>/forwardButton", StringComparison.OrdinalIgnoreCase)) { keyCode = KeyCode.Mouse3; return true; }
        if (controlPath.Equals("<Mouse>/backButton", StringComparison.OrdinalIgnoreCase)) { keyCode = KeyCode.Mouse4; return true; }

        int slash = controlPath.LastIndexOf('/');
        string leaf = slash >= 0 && slash + 1 < controlPath.Length ? controlPath.Substring(slash + 1) : controlPath;
        if (leaf.Length == 1 && char.IsLetter(leaf[0]))
        {
            keyCode = KeyCode.A + (char.ToUpperInvariant(leaf[0]) - 'A');
            return true;
        }
        if (leaf.Length == 1 && char.IsDigit(leaf[0]))
        {
            keyCode = KeyCode.Alpha0 + (leaf[0] - '0');
            return true;
        }

        return leaf.ToLowerInvariant() switch
        {
            "space" => Assign(KeyCode.Space, out keyCode),
            "leftshift" => Assign(KeyCode.LeftShift, out keyCode),
            "rightshift" => Assign(KeyCode.RightShift, out keyCode),
            "leftctrl" => Assign(KeyCode.LeftControl, out keyCode),
            "rightctrl" => Assign(KeyCode.RightControl, out keyCode),
            "leftalt" => Assign(KeyCode.LeftAlt, out keyCode),
            "rightalt" => Assign(KeyCode.RightAlt, out keyCode),
            "tab" => Assign(KeyCode.Tab, out keyCode),
            _ => Enum.TryParse(leaf, true, out keyCode)
        };
    }

    private static bool Assign(KeyCode value, out KeyCode target)
    {
        target = value;
        return true;
    }
}
