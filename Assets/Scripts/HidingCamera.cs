using UnityEngine;
using Granny3OSP.Input;

public class HidingCamera : MonoBehaviour
{
    public float cameraRotationSpeed = 2f;
    public Transform playerCamera;
    private float rotationY;
    public float XReser;
    public float YReser;
    public float ZReser;
    public PlayerStatus Status;
    public GameObject Granny;
    public GameObject Grandpa;
    private Quaternion _baseLocalRotation = Quaternion.identity;
    private bool _capturedBaseRotation;

    private void Awake()
    {
        if (playerCamera != null)
        {
            _baseLocalRotation = playerCamera.localRotation;
            _capturedBaseRotation = true;
        }
    }

    private void OnEnable()
    {
        if (!_capturedBaseRotation && playerCamera != null)
        {
            _baseLocalRotation = playerCamera.localRotation;
            _capturedBaseRotation = true;
        }
        ResetRotation();
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        float sens = PlayerPrefs.GetFloat(GameSettingsKeys.Sensitivity, cameraRotationSpeed);
        rotationY = Mathf.Clamp(rotationY + InputAssetManager.Instance.LookInput.x * sens, -35f, 35f);
        if (playerCamera != null)
            playerCamera.localRotation = _baseLocalRotation * Quaternion.Euler(0f, rotationY, 0f);
    }

    private void ResetRotation()
    {
        rotationY = 0f;
        if (playerCamera != null)
            playerCamera.localRotation = _baseLocalRotation;
    }
}
