using UnityEngine;
using Granny3OSP.Core;
using Granny3OSP.UI;

public class EndCam1_1 : MonoBehaviour
{
    public GameObject BloodScreen;
    public Gameovers GO;
    public GameObject dynamiteGranny;
    public GameObject explosion;
    public GameObject granny;
    public GameObject ragdollGranny;

    public void BloodSc() => GameHUDController.Instance?.SetEndBloodVisible(true);
    public void Fade() => CutsceneUtility.FadeBlack(this, 1f, 0f, 0.6f);
    public void FadeOut() => CutsceneUtility.FadeBlack(this, 0f, 1f, 0.65f);
    public void Send() => GO?.EndProcess();

    private void OnEnable()
    {
        StartExplosionWalk();
    }

    private void StartExplosionWalk()
    {
        GameObject grandpaObj = GO != null ? GO.Granpa : null;
        if (grandpaObj != null)
        {
            Transform walkStart = GO != null && GO.PosGrandpaEnd_Car != null ? GO.PosGrandpaEnd_Car : grandpaObj.transform;
            CutsceneUtility.PlaceCutsceneCharacter(grandpaObj, walkStart, "walkExplosion", WrapMode.Loop);
            if (grandpaObj.TryGetComponent<Animation>(out var rootAnim) && rootAnim.GetClip("WalkFromCar") != null)
                CutsceneUtility.PlayAnimationClip(rootAnim, "WalkFromCar", WrapMode.ClampForever);
        }

        GameObject grannyObj = granny != null ? granny : (GO != null ? GO.GrannyThere : null);
        if (grannyObj != null)
            CutsceneUtility.PlayCharacterClip(grannyObj, "Granny_Suspicious", WrapMode.Loop);
    }

    public void Explosion()
    {
        if (explosion != null)
        {
            explosion.SetActive(true);
            foreach (var ps in explosion.GetComponentsInChildren<ParticleSystem>(true))
                if (ps != null) ps.Play(true);
            foreach (var src in explosion.GetComponentsInChildren<AudioSource>(true))
                if (src != null) src.Play();
        }
        if (dynamiteGranny != null) dynamiteGranny.SetActive(false);

        GameObject spawnedRagdoll = null;
        if (ragdollGranny != null)
        {
            if (ragdollGranny.scene.IsValid())
            {
                ragdollGranny.SetActive(true);
                spawnedRagdoll = ragdollGranny;
            }
            else if (granny != null)
            {
                spawnedRagdoll = Instantiate(ragdollGranny, granny.transform.position, granny.transform.rotation);
            }
        }
        if (granny != null) granny.SetActive(false);

        if (spawnedRagdoll != null)
        {
            Vector3 boomPos = explosion != null ? explosion.transform.position : spawnedRagdoll.transform.position;
            foreach (var rb in spawnedRagdoll.GetComponentsInChildren<Rigidbody>(true))
            {
                if (rb == null) continue;
                rb.isKinematic = false;
                rb.AddExplosionForce(750f, boomPos, 12f, 2.5f, ForceMode.Impulse);
            }
        }
    }
}
