using UnityEngine;

public class SpecificAnimInitiate : MonoBehaviour
{
    public Animation Anim;

    private void Start()
    {
        if (Anim == null) Anim = GetComponent<Animation>();
    }

    public void PlayAnimation(string name)
    {
        if (Anim != null && !string.IsNullOrEmpty(name) && Anim.GetClip(name) != null)
        {
            Anim.Play(name);
            if (AllowsPassThrough(name))
                DoorPassThrough.Begin(Anim, name);
        }
    }

    private bool AllowsPassThrough(string clipName)
    {
        string objectName = Anim.gameObject.name;
        bool isDoor = objectName.IndexOf("door", System.StringComparison.OrdinalIgnoreCase) >= 0
            || objectName.IndexOf("gate", System.StringComparison.OrdinalIgnoreCase) >= 0
            || objectName.IndexOf("barrier", System.StringComparison.OrdinalIgnoreCase) >= 0;
        if (!isDoor) return false;

        string clip = clipName.ToLowerInvariant();
        if (clip.Contains("lock")) return false;
        return clip.Contains("open") || clip.Contains("close") || clip.Contains("slide");
    }
}
