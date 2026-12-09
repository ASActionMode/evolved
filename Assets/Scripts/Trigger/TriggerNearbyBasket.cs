using UnityEngine;

public class TriggerNearbyBasket : MonoBehaviour
{
    public GameObject player;
    public BoxCollider collisionBasketCollider;
    public Renderer rendererBasketCollider;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (rendererBasketCollider != null) rendererBasketCollider.enabled = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (rendererBasketCollider != null) rendererBasketCollider.enabled = false;
    }
}
