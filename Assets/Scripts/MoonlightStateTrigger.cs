using UnityEngine;

public class MoonlightStateTrigger : MonoBehaviour
{
    public GameObject moonlight;
    public bool OffState;

    private void OnTriggerEnter(Collider other)
    {
        ApplyState(other);
    }

    private void OnTriggerStay(Collider other)
    {
        ApplyState(other);
    }

    private void ApplyState(Collider other)
    {
        if (moonlight == null || !other.CompareTag("Player")) return;
        bool rtLights = GameSettingsKeys.GetBool(GameSettingsKeys.RealtimeLights, true);
        bool target = rtLights && !OffState;
        if (moonlight.activeSelf != target)
            moonlight.SetActive(target);
    }
}
