using UnityEngine;

public class AttachToConstrainedParent : MonoBehaviour
{
    public Transform parent;
    public bool forceIt;
    public Vector3 localPos;
    public bool attached;

    private bool _hasCapturedLocalPos;

    private void Awake()
    {
        CaptureInitialOffset();
    }

    private void Start()
    {
        CaptureInitialOffset();
    }

    public void AttachNow()
    {
        CaptureInitialOffset();
        attached = true;
    }

    private void CaptureInitialOffset()
    {
        if (_hasCapturedLocalPos || parent == null) return;
        localPos = parent.InverseTransformPoint(transform.position);
        _hasCapturedLocalPos = true;
    }

    private void LateUpdate()
    {
        if ((attached || forceIt) && parent != null)
            transform.position = parent.TransformPoint(localPos);
    }
}
