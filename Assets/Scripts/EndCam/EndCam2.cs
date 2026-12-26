using UnityEngine;
using UnityEngine.AI;
using Granny3OSP.Core;
using Granny3OSP.UI;

public class EndCam2 : MonoBehaviour
{
    public GameObject BloodScreen;
    public Gameovers GO;
    public GameObject alligator;
    public Animation alligatorAnim;
    public Transform posMainBody;
    public Transform posBodyAnim;
    public GameObject alligatorGrowl;
    public Animation alligatorBehaviorAnim;
    public Animation grandpaAnim;
    public GameObject bloodEffect;

    private Vector3 _initialAnimLocalPos;
    private Quaternion _initialAnimLocalRot;
    private Vector3 _initialAnimLocalScale;
    private bool _cachedAnimPose;

    private void Awake()
    {
        CacheInitialHolderPose();
    }

    private void OnEnable()
    {
        PrepareAlligator();
    }

    private void CacheInitialHolderPose()
    {
        if (_cachedAnimPose || alligatorAnim == null) return;
        _initialAnimLocalPos = alligatorAnim.transform.localPosition;
        _initialAnimLocalRot = alligatorAnim.transform.localRotation;
        _initialAnimLocalScale = alligatorAnim.transform.localScale;
        _cachedAnimPose = true;
    }

    private void PrepareAlligator()
    {
        if (alligator == null) return;
        CacheInitialHolderPose();

        alligator.SetActive(true);

        var ai = alligator.GetComponent<AI_Alligator>();
        if (ai != null)
        {
            ai.StopAllCoroutines();
            ai.enabled = false;
        }

        var agent = alligator.GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }

        foreach (var r in alligator.GetComponentsInChildren<Renderer>(true))
        {
            if (r != null) r.enabled = true;
        }

        if (posMainBody != null)
        {
            alligator.transform.position = posMainBody.position;
            alligator.transform.rotation = posMainBody.rotation;
            if (posMainBody.localScale.sqrMagnitude > 0.001f)
                alligator.transform.localScale = posMainBody.localScale;
        }

        if (alligatorAnim != null && _cachedAnimPose)
        {
            alligatorAnim.Stop();
            alligatorAnim.transform.localPosition = _initialAnimLocalPos;
            alligatorAnim.transform.localRotation = _initialAnimLocalRot;
            alligatorAnim.transform.localScale = _initialAnimLocalScale;
        }
    }

    public void BloodSc() => GameHUDController.Instance?.SetEndBloodVisible(true);
    public void Fade() => CutsceneUtility.FadeBlack(this, 1f, 0f, 0.6f);
    public void FadeOut() => CutsceneUtility.FadeBlack(this, 0f, 1f, 0.7f);
    public void Send() => GO?.EndProcess();

    public void StartUp()
    {
        PrepareAlligator();
        CutsceneUtility.PlayAnimationClip(alligatorAnim, "startAnim", WrapMode.ClampForever);
        CutsceneUtility.PlayAnimationClip(alligatorBehaviorAnim, "idle", WrapMode.Loop);
    }

    public void growlSFX()
    {
        if (alligatorGrowl != null) alligatorGrowl.SetActive(true);
    }

    public void AlligatorRepos()
    {
        if (posBodyAnim == null) return;
        if (alligatorAnim != null)
        {
            alligatorAnim.Stop();
            alligatorAnim.transform.position = posBodyAnim.position;
            alligatorAnim.transform.rotation = posBodyAnim.rotation;
        }
        else if (alligator != null)
        {
            alligator.transform.position = posBodyAnim.position;
            alligator.transform.rotation = posBodyAnim.rotation;
        }
    }

    public void GrandpaShoot() => CutsceneUtility.PlayAnimationClip(grandpaAnim, "shootGun", WrapMode.Once);

    public void BloodyEffect()
    {
        if (bloodEffect == null) return;
        if (bloodEffect.scene.IsValid())
        {
            bloodEffect.SetActive(true);
        }
        else
        {
            Transform sp = posBodyAnim != null ? posBodyAnim : (alligator != null ? alligator.transform : transform);
            Instantiate(bloodEffect, sp.position, Quaternion.identity);
        }
    }

    public void AlligatorBite() => CutsceneUtility.PlayAnimationClip(alligatorBehaviorAnim, "attack", WrapMode.Once);
}
