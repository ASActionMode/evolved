using UnityEngine;
using Granny3OSP.Core;
using Granny3OSP.UI;

public class EndCam3 : MonoBehaviour
{
    public GameObject BloodScreen;
    public Gameovers GO;
    public Animation trainAnim;
    public Animation grandpaAnim;

    private Transform _trainTransform;
    private Transform _grannyTransform;
    private Transform _grandpaTransform;
    private Vector3 _grannyOffset;
    private Vector3 _grandpaOffset;
    private bool _followTrain;

    public void AttachActorsToTrain(Transform train, Transform granny, Transform grandpa)
    {
        _trainTransform = train != null ? train : (trainAnim != null ? trainAnim.transform : null);
        _grannyTransform = granny;
        _grandpaTransform = grandpa;
        _followTrain = _trainTransform != null;
        if (_followTrain)
        {
            if (_grannyTransform != null) _grannyOffset = _grannyTransform.position - _trainTransform.position;
            if (_grandpaTransform != null) _grandpaOffset = _grandpaTransform.position - _trainTransform.position;
        }
    }

    private void LateUpdate()
    {
        if (!_followTrain || _trainTransform == null) return;
        if (_grannyTransform != null) _grannyTransform.position = _trainTransform.position + _grannyOffset;
        if (_grandpaTransform != null) _grandpaTransform.position = _trainTransform.position + _grandpaOffset;
    }

    public void BloodSc() => GameHUDController.Instance?.SetEndBloodVisible(true);
    public void Fade() => CutsceneUtility.FadeBlack(this, 1f, 0f, 0.7f);
    public void FadeOut() => CutsceneUtility.FadeBlack(this, 0f, 1f, 0.7f);
    public void Send() => GO?.EndProcess();
    public void MoveTrain() => CutsceneUtility.PlayAnimationClip(trainAnim, null, WrapMode.ClampForever);
    public void GranpdaDance() => CutsceneUtility.PlayAnimationClip(grandpaAnim, "Grandpa_Dancing", WrapMode.Loop);
}
