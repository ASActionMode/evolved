using System.Collections;
using UnityEngine;

public class ItemSetAsChild : MonoBehaviour
{
    public bool PlacedItemIn;
    public bool AnimationLater;
    public Animation Anim;
    public AnimationClip CloseDoor;
    public bool offSomeSpecifics;

    private AttachToConstrainedParent _attach;
    private Collider _triggerCollider;
    private Animated _targetAnimated;

    private void Awake()
    {
        _attach = GetComponent<AttachToConstrainedParent>();
        _triggerCollider = GetComponent<Collider>();
        if (Anim != null)
            _targetAnimated = Anim.GetComponent<Animated>();
    }

    private void Start()
    {
    }
    private IEnumerator SetItOff()
    {
        yield return new WaitForSeconds(0.5f);
        if (AnimationLater && Anim != null && CloseDoor != null && (_targetAnimated == null || _targetAnimated.Closed))
        {
            Anim.Play(CloseDoor.name);
            DoorPassThrough.Begin(Anim, CloseDoor.name);
        }
        if (offSomeSpecifics)
        {
            if (transform.childCount == 0)
                gameObject.SetActive(false);
            else if (_triggerCollider != null)
                _triggerCollider.enabled = false;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (PlacedItemIn || other == null || other.isTrigger || other.CompareTag("Player")) return;

        // Ignore drawers, doors, and enemies so triggers never reparent/disable drawers themselves.
        if (other.GetComponentInParent<Animated>() != null || other.GetComponentInParent<DoorLogic>() != null)
            return;

        Transform itemRoot = null;
        if (other.GetComponentInParent<ItemSeedData>() is ItemSeedData seedData)
            itemRoot = seedData.transform;
        else if (other.gameObject.layer == 7 && other.attachedRigidbody != null)
            itemRoot = other.attachedRigidbody.transform;

        if (itemRoot == null) return;

        itemRoot.SetParent(transform, true);
        _attach?.AttachNow();
        if (_triggerCollider != null) _triggerCollider.enabled = false;
        PlacedItemIn = true;
        StartCoroutine(SetItOff());
    }
}
