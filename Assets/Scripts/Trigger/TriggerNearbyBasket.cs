using UnityEngine;

public class TriggerNearbyBasket : MonoBehaviour
{
    public GameObject player;
    public BoxCollider collisionBasketCollider;
    public Renderer rendererBasketCollider;
    public GameObject placeBasketCollision;

    private void Awake()
    {
        if (placeBasketCollision == null && collisionBasketCollider != null)
            placeBasketCollision = collisionBasketCollider.gameObject;
        if (placeBasketCollision == null)
        {
            var balloon = Object.FindFirstObjectByType<BalloonLogic>();
            if (balloon != null)
            {
                foreach (var t in balloon.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "PlaceBasketCollision") { placeBasketCollision = t.gameObject; break; }
                }
            }
        }
        if (placeBasketCollision == null)
        {
            foreach (var rp in Object.FindObjectsByType<RegPuzzle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (rp.name == "PlaceBasketCollision") { placeBasketCollision = rp.gameObject; break; }
            }
        }
        if (collisionBasketCollider != null && collisionBasketCollider.size.y < 1f)
            collisionBasketCollider.size = new Vector3(collisionBasketCollider.size.x, 6f, collisionBasketCollider.size.z);
    }

    private Inventory _inventory;
    private BalloonLogic _balloon;

    private void Update()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || placeBasketCollision == null) return;

        if (_balloon == null)
            _balloon = Object.FindFirstObjectByType<BalloonLogic>();

        // If already placed/completed via RegPuzzle or BalloonLogic, keep inactive.
        if ((placeBasketCollision.TryGetComponent<RegPuzzle>(out var rp) && rp.performedAction) ||
            (_balloon != null && _balloon.IsBasketPlaced()))
        {
            if (rendererBasketCollider != null && rendererBasketCollider.enabled)
                rendererBasketCollider.enabled = false;
            if (placeBasketCollision.activeSelf)
                placeBasketCollision.SetActive(false);
            return;
        }

        if (_inventory == null)
            _inventory = Object.FindFirstObjectByType<Inventory>();

        float dist = Vector3.Distance(player.transform.position, transform.position);
        bool holdingFirstBox = _inventory != null && _inventory.IsHolding("BalloonPack1");
        bool showZone = dist <= 6.0f || holdingFirstBox;

        if (showZone)
        {
            if (!placeBasketCollision.activeSelf) placeBasketCollision.SetActive(true);
            if (rendererBasketCollider != null && !rendererBasketCollider.enabled)
                rendererBasketCollider.enabled = true;
        }
        else if (rendererBasketCollider != null && rendererBasketCollider.enabled)
        {
            rendererBasketCollider.enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (placeBasketCollision != null && (!placeBasketCollision.TryGetComponent<RegPuzzle>(out var rp) || !rp.performedAction))
            placeBasketCollision.SetActive(true);
        if (rendererBasketCollider != null) rendererBasketCollider.enabled = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (rendererBasketCollider != null) rendererBasketCollider.enabled = false;
    }
}
