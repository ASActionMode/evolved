using UnityEngine;

public class MoonlightStateTrigger : MonoBehaviour
{
    public GameObject moonlight;
    public bool OffState;

    private void OnTriggerStay(Collider other)
    {
        if (moonlight == null || !other.CompareTag("Player")) return;
        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        moonlight.SetActive(rtLights && !OffState);
    }
}
