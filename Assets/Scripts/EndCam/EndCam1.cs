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
        if (dynamiteGranny != null) dynamiteGranny.SetActive(true);
        if (GO != null && GO.GrannyThere != null)
            CutsceneUtility.PlayCharacterClip(GO.GrannyThere, "dropDynamite");
    }

    public void DynamiteFused() { }

    public void GrandpaSpawn()
    {
        if (grandpa != null)
        {
            grandpa.SetActive(true);
            if (!CutsceneUtility.PlayCharacterClip(grandpa, "LookInCar"))
                CutsceneUtility.PlayCharacterClip(grandpa, "Grandpa_Idle");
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
