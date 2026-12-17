using UnityEngine;

public class FurnitureUnit : MonoBehaviour
{
    public Vector3 InitialPosition;
    public Quaternion InitialRotation;
    public bool WithRigidbody;
    public SoundTrigger ST;

    private bool _initialized;

    private void Awake()
    {
        CaptureInitialTransform();
    }

    private void Start()
    {
        CaptureInitialTransform();
    }

    private void CaptureInitialTransform()
    {
        if (_initialized) return;
        InitialPosition = transform.position;
        InitialRotation = transform.rotation;
        _initialized = true;
    }

    public void CleanUpFurniture()
    {
        CaptureInitialTransform();
        transform.position = InitialPosition;
        transform.rotation = InitialRotation;
        if (WithRigidbody)
        {
            var rb = GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }
}
