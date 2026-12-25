using UnityEngine;

public class Crystal_Grandpa : MonoBehaviour
{
    public GameObject EC;
    public GameObject Shotgun;

    private void Start()
    {
        EnemyController ec = EC != null ? EC.GetComponent<EnemyController>() : FindFirstObjectByType<EnemyController>();
        bool showShotgun = ec == null || ec.GrandpaHasShotgun;
        if (Shotgun != null)
        {
            Shotgun.SetActive(showShotgun);
            if (showShotgun && Shotgun.TryGetComponent<Collider>(out var col))
                col.enabled = true;
        }
    }
}
