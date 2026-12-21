using UnityEngine;

public class PlankPlacementTrigger : MonoBehaviour
{
    public GameObject Highlight;
    public GameObject H_PL;

    private Transform _playerTransform;

    private void Start()
    {
        if (Highlight != null) Highlight.SetActive(false);
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null) _playerTransform = player.transform;
    }

    private void Update()
    {
        if (Highlight == null || H_PL == null) return;

        bool holdingPlank = H_PL.activeInHierarchy;
        if (!holdingPlank)
        {
            if (Highlight.activeSelf) Highlight.SetActive(false);
            return;
        }

        if (_playerTransform == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) _playerTransform = player.transform;
        }

        if (_playerTransform != null)
        {
            Vector3 p = _playerTransform.position;
            Vector3 target = Highlight.transform.position;
            float horizDist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(target.x, target.z));
            float vertDist = Mathf.Abs(p.y - target.y);
            if (horizDist <= 5.5f && vertDist <= 2.8f)
            {
                if (!Highlight.activeSelf) Highlight.SetActive(true);
                return;
            }
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (Highlight != null && H_PL != null)
            Highlight.SetActive(H_PL.activeInHierarchy);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (Highlight != null && H_PL != null && !H_PL.activeInHierarchy)
            Highlight.SetActive(false);
    }
}
