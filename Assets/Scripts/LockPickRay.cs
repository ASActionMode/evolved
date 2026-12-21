using System.Collections;
using UnityEngine;
using Granny3OSP.Input;
using Granny3OSP.UI;

public class LockPickRay : MonoBehaviour
{
    public GameObject lockPickAvailable;
    public Animation doorLockPicking;
    public float distanceRay = 3f;
    public float lockPickProgress;
    public string nameCollHitLockPick;
    public DoorLogic currentDoor;
    public bool availableToLockPick;
    public bool lockPicking;
    public GameObject lockPickingSound;
    public PickRay PRay;
    public GameObject Player;
    public PlayerStatus PS;
    public AudioClip lockPickedSound;
    public GameObject lockPickHintKeybind;
    public GameObject indicatorKeyLockPick;
    public bool lockPickActivated;
    public bool hasLockpick;

    private KeyCode _interactKey = KeyCode.E;

    private void Start()
    {
        _interactKey = GameSettingsKeys.GetKeyCode(GameSettingsKeys.PrimaryKey, KeyCode.E);
#if UNITY_ANDROID || UNITY_IOS
        if (lockPickHintKeybind != null) lockPickHintKeybind.SetActive(false);
        if (indicatorKeyLockPick != null) indicatorKeyLockPick.SetActive(false);
#endif
        GameHUDController.Instance?.SetLockpickPresence(hasLockpick);
        GameHUDController.Instance?.SetLockpickActiveUI(false, 0f);
    }

    public void GrantLockpick()
    {
        hasLockpick = true;
        GameHUDController.Instance?.SetLockpickPresence(true);
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        if (PS != null && (PS.Killed || PS.IsJumpscared)) return;

        _interactKey = GameSettingsKeys.GetKeyCode(GameSettingsKeys.PrimaryKey, KeyCode.E);
        float dist = distanceRay > 0f ? distanceRay : 3.5f;

        currentDoor = null;
        availableToLockPick = false;

        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, dist))
        {
            bool isLockpickColl = hit.collider.gameObject.name == nameCollHitLockPick ||
                                  hit.collider.gameObject.name.IndexOf("LockPick", System.StringComparison.OrdinalIgnoreCase) >= 0;
            var dl = hit.collider.GetComponent<DoorLogic>() ?? hit.collider.GetComponentInParent<DoorLogic>();
            if (dl != null && dl.Locked && (dl.LockpickAvailable || isLockpickColl))
            {
                currentDoor = dl;
                availableToLockPick = true;
            }
        }

        GameHUDController.Instance?.SetLockpickPresence(hasLockpick);

        if (availableToLockPick && !hasLockpick)
        {
            GameHUDController.Instance?.SetLockpickActiveUI(false, 0f);
            if (InputAssetManager.Instance.PrimaryInteractPressed)
                PRay?.TimedTextInitiate("I need a lockpick");
            return;
        }

        if (availableToLockPick && hasLockpick && InputAssetManager.Instance.PrimaryInteractHeld)
        {
            lockPicking = true;
            if (lockPickingSound != null && !lockPickingSound.activeSelf) lockPickingSound.SetActive(true);
            float speed = currentDoor.lockPickSpeed > 0f ? currentDoor.lockPickSpeed : 0.45f;
            if (currentDoor.lockPickHighSpedUp) speed *= 1.6f;

            lockPickProgress = Mathf.MoveTowards(lockPickProgress, 1f, Time.deltaTime * speed);
            if (doorLockPicking != null && !doorLockPicking.isPlaying)
            {
                doorLockPicking.wrapMode = WrapMode.Loop;
                var state = doorLockPicking["PicklockMove"];
                if (state != null)
                {
                    state.speed = 0.65f;
                    doorLockPicking.Play("PicklockMove");
                }
                else if (doorLockPicking.clip != null)
                {
                    if (doorLockPicking[doorLockPicking.clip.name] != null)
                        doorLockPicking[doorLockPicking.clip.name].speed = 0.65f;
                    doorLockPicking.Play();
                }
            }
            GameHUDController.Instance?.SetLockpickActiveUI(true, lockPickProgress, true);

            if (!lockPickActivated)
            {
                lockPickActivated = true;
#if !(UNITY_ANDROID || UNITY_IOS)
                if (GameHUDController.Instance == null)
                    StartCoroutine(HowtoUseLockPick());
#endif
            }

            if (lockPickProgress >= 1f)
            {
                lockPickProgress = 0f;
                lockPicking = false;
                if (doorLockPicking != null && doorLockPicking.isPlaying) doorLockPicking.Stop();
                if (lockPickingSound != null) lockPickingSound.SetActive(false);
                if (lockPickedSound != null) AudioSource.PlayClipAtPoint(lockPickedSound, transform.position);
                currentDoor.UnlockDoor(true);
                GameHUDController.Instance?.SetLockpickActiveUI(false, 0f, false);
            }
        }
        else
        {
            if (lockPicking)
            {
                lockPicking = false;
                if (doorLockPicking != null && doorLockPicking.isPlaying) doorLockPicking.Stop();
                if (lockPickingSound != null) lockPickingSound.SetActive(false);
            }
            lockPickProgress = Mathf.MoveTowards(lockPickProgress, 0f, Time.deltaTime * 0.8f);
            GameHUDController.Instance?.SetLockpickActiveUI(availableToLockPick && hasLockpick, lockPickProgress, false);
        }
    }

#if !(UNITY_ANDROID || UNITY_IOS)
    private IEnumerator HowtoUseLockPick()
    {
        if (lockPickHintKeybind != null) lockPickHintKeybind.SetActive(true);
        yield return new WaitForSeconds(3f);
        if (lockPickHintKeybind != null) lockPickHintKeybind.SetActive(false);
    }
#endif
}
