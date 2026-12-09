using UnityEngine;

public class PlankPlacementTrigger : MonoBehaviour
{
    public GameObject Highlight;
    public GameObject H_PL;

    private void Start()
    {
        if (Highlight != null) Highlight.SetActive(false);
    }

    private void Update()
    {
    }

    private void OnTriggerStay(Collider other)
    {
        if (Highlight != null && H_PL != null)
            Highlight.SetActive(H_PL.activeInHierarchy);
    }

    private void OnTriggerExit(Collider other)
    {
        if (Highlight != null) Highlight.SetActive(false);
    }
}
