using UnityEngine;

public class ContainSlendrinaItem : MonoBehaviour
{
    public bool PlacedItemIn;
    public Transform slendrinaItemContainer;

    private GameObject _heldItem;
    private bool _released;

    private void Awake()
    {
        PlacedItemIn = false;
        _released = false;
    }

    private void OnTriggerEnter(Collider other) => TryCaptureItem(other);
    private void OnTriggerStay(Collider other) => TryCaptureItem(other);

    private void TryCaptureItem(Collider other)
    {
        if (_released || other == null || other.CompareTag("Player")) return;
        if (other.gameObject.name.IndexOf("Teddy", System.StringComparison.OrdinalIgnoreCase) >= 0) return;
        if (other.attachedRigidbody == null) return;

        if (_heldItem == null)
            _heldItem = other.gameObject;

        if (other.gameObject == _heldItem)
        {
            other.transform.position = transform.position;
            if (!other.attachedRigidbody.isKinematic)
            {
                other.attachedRigidbody.linearVelocity = Vector3.zero;
                other.attachedRigidbody.angularVelocity = Vector3.zero;
                other.attachedRigidbody.isKinematic = true;
            }
        }
    }

    /// <summary>
    /// Summons the item held by Slendrina to DropItemPointSlendrina and drops it into the crib.
    /// </summary>
    public GameObject ReleaseHeldItem(Transform dropOriginOverride = null)
    {
        _released = true;
        PlacedItemIn = true;

        Transform dropOrigin = dropOriginOverride != null ? dropOriginOverride : slendrinaItemContainer;
        if (dropOrigin != null && !dropOrigin.gameObject.activeSelf)
            dropOrigin.gameObject.SetActive(true);

        if (_heldItem == null)
            _heldItem = FindFallbackDigestItem();

        if (_heldItem == null) return null;

        _heldItem.transform.SetParent(null, true);
        if (dropOrigin != null)
            _heldItem.transform.position = dropOrigin.position;
        _heldItem.SetActive(true);

        foreach (var r in _heldItem.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null) r.enabled = true;
        }
        foreach (var col in _heldItem.GetComponentsInChildren<Collider>(true))
        {
            if (col != null && !col.isTrigger) col.enabled = true;
        }

        if (!_heldItem.TryGetComponent<Rigidbody>(out var rb))
            rb = _heldItem.AddComponent<Rigidbody>();
        Physics.SyncTransforms();
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.None;
        rb.detectCollisions = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.WakeUp();

        return _heldItem;
    }

    private GameObject FindFallbackDigestItem()
    {
        Collider[] cols = Physics.OverlapSphere(transform.position, 2.0f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < cols.Length; i++)
        {
            Collider c = cols[i];
            if (c == null || c.gameObject == gameObject || c.CompareTag("Player")) continue;
            if (c.gameObject.name.IndexOf("Teddy", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
            if (c.attachedRigidbody != null)
                return c.attachedRigidbody.gameObject;
        }
        return null;
    }
}
