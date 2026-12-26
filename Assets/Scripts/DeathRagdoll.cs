using UnityEngine;

public class DeathRagdoll : MonoBehaviour
{
    public GameObject Electrify;
    public bool ElectricDeath;
    public Animation Anim;

    private void Start()
    {
        if (Electrify != null) Electrify.SetActive(ElectricDeath);
        if (Anim != null)
        {
            if (ElectricDeath && Anim.clip != null)
            {
                Anim.Rewind();
                Anim.Play();
            }
            else
            {
                Anim.Stop();
                Anim.enabled = false;
            }
        }
    }
}
