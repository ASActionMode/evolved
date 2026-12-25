using System.Collections;
using UnityEngine;

public class GuillotineAnim : MonoBehaviour
{
    public Animation anim;
    public GameObject Gj;
    public AudioClip SoundGuillotine;
    public GameObject CutArea;
    public GameObject NoiseOBJ;

    private bool _running;
    public bool IsRunning => _running;

    private void Start()
    {
        if (anim == null) anim = GetComponent<Animation>();
    }

    private void Update()
    {
    }

    public void Start1()
    {
        if (_running) return;
        _running = true;

        float animDuration = 2.67f;
        if (anim != null)
        {
            AnimationClip clip = anim.GetClip("giljotinOn");
            if (clip != null && clip.length > 0f)
                animDuration = clip.length;
            anim.Rewind("giljotinOn");
            anim.Play("giljotinOn");
        }

        float soundDuration = SoundGuillotine != null ? SoundGuillotine.length : 0f;
        if (SoundGuillotine != null) AudioSource.PlayClipAtPoint(SoundGuillotine, transform.position);
        if (CutArea != null) CutArea.SetActive(true);
        SoundTrigger.SpawnNoise(NoiseOBJ, transform.position, Quaternion.identity);
        StartCoroutine(WaitForAnimationEnd1(Mathf.Max(animDuration, soundDuration)));
    }

    public IEnumerator WaitForAnimationEnd1()
    {
        return WaitForAnimationEnd1(2.67f);
    }

    private IEnumerator WaitForAnimationEnd1(float totalDuration)
    {
        yield return new WaitForSeconds(1.2f);
        if (CutArea != null) CutArea.SetActive(false);

        float remaining = Mathf.Max(0f, totalDuration - 1.2f);
        if (remaining > 0f)
            yield return new WaitForSeconds(remaining);

        while (anim != null && anim.IsPlaying("giljotinOn"))
            yield return null;

        _running = false;
    }
}
