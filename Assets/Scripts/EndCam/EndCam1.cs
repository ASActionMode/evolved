using UnityEngine;
using Granny3OSP.Core;
using Granny3OSP.UI;

public class EndCam1 : MonoBehaviour
{
    public GameObject BloodScreen;
    public Gameovers GO;
    public GameObject dynamiteGranny;
    public GameObject differentPov;
    public GameObject grandpa;

    public void BloodSc() => GameHUDController.Instance?.SetEndBloodVisible(true);
    public void Fade() => CutsceneUtility.FadeBlack(this, 1f, 0f, 0.7f);
    public void FadeOut() => CutsceneUtility.FadeBlack(this, 0f, 1f, 0.7f);
    public void Send() => GO?.EndProcess();

    public void DynamiteAppear()
    {
        if (dynamiteGranny != null)
        {
            dynamiteGranny.SetActive(true);
            PlayEffects(dynamiteGranny);
        }
        if (GO != null && GO.GrannyThere != null)
        {
            CutsceneUtility.PlayCharacterClip(GO.GrannyThere, "dropDynamite", WrapMode.Once);
            foreach (var anim in GO.GrannyThere.GetComponentsInChildren<Animation>(true))
            {
                if (anim != null && anim.GetClip("dropDynamite") != null && anim.GetClip("Granny_Suspicious") != null)
                {
                    var q = anim.PlayQueued("Granny_Suspicious", QueueMode.CompleteOthers);
                    if (q != null) q.wrapMode = WrapMode.Loop;
                    break;
                }
            }
        }
    }

    public void DynamiteFused()
    {
        if (dynamiteGranny != null)
            PlayEffects(dynamiteGranny);
    }

    private static void PlayEffects(GameObject root)
    {
        foreach (var ps in root.GetComponentsInChildren<ParticleSystem>(true))
            if (ps != null) ps.Play(true);
        foreach (var src in root.GetComponentsInChildren<AudioSource>(true))
            if (src != null && !src.isPlaying) src.Play();
    }

    public void GrandpaSpawn()
    {
        if (grandpa != null)
        {
            Transform target = GO != null && GO.PosGrandpaEnd_Car != null ? GO.PosGrandpaEnd_Car : grandpa.transform;
            CutsceneUtility.PlaceCutsceneCharacter(grandpa, target, "LookInCar", WrapMode.Once);
            foreach (var anim in grandpa.GetComponentsInChildren<Animation>(true))
            {
                if (anim != null && anim.GetClip("LookInCar") != null && anim.GetClip("Grandpa_Idle") != null)
                {
                    var q = anim.PlayQueued("Grandpa_Idle", QueueMode.CompleteOthers);
                    if (q != null) q.wrapMode = WrapMode.Loop;
                    break;
                }
            }
        }
    }

    public void SwitchPOV()
    {
        if (differentPov != null)
        {
            CutsceneUtility.ActivateCutsceneRoot(differentPov, 12);
            gameObject.SetActive(false);
        }
    }
}
