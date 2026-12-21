using UnityEngine;

public class FollowHand : MonoBehaviour
{
    public GameObject Head;
    public float RotateSpeed = 12f;

    private void Start()
    {
        if (Head != null)
        {
            transform.position = Head.transform.position;
            transform.rotation = Head.transform.rotation;
        }
    }

    private void LateUpdate()
    {
        if (Head == null) return;
        transform.position = Head.transform.position;
        transform.rotation = Quaternion.Slerp(transform.rotation, Head.transform.rotation, Time.deltaTime * RotateSpeed);
    }
}
