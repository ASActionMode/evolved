using UnityEngine;

/// <summary>
/// Lightweight procedural head/spine look-at controller replacing external ootii LookAtMotor stubs.
/// </summary>
public class HeadLookController : MonoBehaviour
{
    public Transform boneToRotate;
    public Transform target;
    public float maxAngle = 60f;
    public float turnSpeed = 5f;
    public Vector3 localForwardAxis = Vector3.forward;

    private Quaternion _currentOffset = Quaternion.identity;

    private void LateUpdate()
    {
        if (boneToRotate == null)
            return;

        Quaternion desiredOffset = Quaternion.identity;
        if (target != null)
        {
            Vector3 toTarget = target.position - boneToRotate.position;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                Vector3 worldForward = transform.TransformDirection(localForwardAxis);
                float angle = Vector3.Angle(worldForward, toTarget);
                if (angle <= maxAngle)
                {
                    Quaternion worldLook = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                    Quaternion parentRot = boneToRotate.parent != null ? boneToRotate.parent.rotation : transform.rotation;
                    desiredOffset = Quaternion.Inverse(parentRot) * worldLook * Quaternion.Inverse(boneToRotate.localRotation);
                }
            }
        }

        _currentOffset = Quaternion.Slerp(_currentOffset, desiredOffset, Time.deltaTime * turnSpeed);
        boneToRotate.localRotation = boneToRotate.localRotation * _currentOffset;
    }
}
