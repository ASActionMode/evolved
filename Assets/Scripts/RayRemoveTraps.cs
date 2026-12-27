using UnityEngine;
using Granny3OSP.Input;
using Granny3OSP.UI;

public class RayRemoveTraps : MonoBehaviour
{
    public float RaycastDis = 3f;
    public GameObject TrapRemoval;
    public AudioClip KillTrap;
    public AudioClip KillTrapNM;
    public bool Trapped;
    public float ValueClock;
    public float SpeedRev = 0.5f;
    public ScreenEffects ScreenEffects;
    public GameObject Player;
    public PlayerStatus PlayerStatus;
    public LayerMask LS;
    public KeyCode KeyInteract = KeyCode.E;

    private BearTrapLogic _activeTrap;
    private float _nextKeySyncTime;

    private void Start()
    {
        KeyInteract = GameSettingsKeys.GetKeyCode(GameSettingsKeys.SecondaryKey, KeyCode.F);
        _nextKeySyncTime = Time.unscaledTime + 1f;
        GameHUDController.Instance?.SetBearTrapUI(false, 0f);
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        if (Time.unscaledTime >= _nextKeySyncTime)
        {
            KeyInteract = GameSettingsKeys.GetKeyCode(GameSettingsKeys.SecondaryKey, KeyCode.F);
            _nextKeySyncTime = Time.unscaledTime + 1f;
        }

        if (_activeTrap == null)
        {
            var activeTraps = BearTrapLogic.ActiveTraps;
            for (int i = 0; i < activeTraps.Count; i++)
            {
                var t = activeTraps[i];
                if (t != null && t.TrappedPlayer)
                {
                    _activeTrap = t;
                    Trapped = true;
                    break;
                }
            }
        }

        if (_activeTrap == null || !_activeTrap.TrappedPlayer)
        {
            Trapped = false;
            ValueClock = 0f;
            GameHUDController.Instance?.SetBearTrapUI(false, 0f);
            return;
        }

        bool releaseHeld = InputAssetManager.Instance.SecondaryInteractHeld ||
                           (UnityEngine.InputSystem.Keyboard.current != null &&
                            UnityEngine.InputSystem.Keyboard.current.fKey.isPressed);
        if (releaseHeld)
        {
            ValueClock = Mathf.MoveTowards(ValueClock, 1f, Time.deltaTime * (SpeedRev > 0f ? SpeedRev : 0.65f));
            GameHUDController.Instance?.SetBearTrapUI(true, ValueClock);
            if (ValueClock >= 1f)
            {
                ValueClock = 0f;
                Trapped = false;
                AudioClip clip = GameSettingsKeys.GetBool(GameSettingsKeys.NightmareMode, false) && KillTrapNM != null ? KillTrapNM : KillTrap;
                if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
                _activeTrap.ShootGun();
                _activeTrap = null;
                GameHUDController.Instance?.SetBearTrapUI(false, 0f);
            }
        }
        else
        {
            ValueClock = Mathf.MoveTowards(ValueClock, 0f, Time.deltaTime * 0.4f);
            GameHUDController.Instance?.SetBearTrapUI(true, ValueClock);
        }
    }
}
