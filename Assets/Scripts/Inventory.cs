using System.Collections.Generic;
using UnityEngine;
using Granny3OSP.UI;

public class Inventory : MonoBehaviour
{
    [Header("Components")]
    public List<ItemDefs> ItemDefs = new List<ItemDefs>();
    public AudioSource Audio;
    public float mainDropSpeed = 3.5f;

    public string CurrentHeldItem { get; private set; }
    private GameObject _worldSourceObject;

    private void Start()
    {
        foreach (var def in ItemDefs)
        {
            if (def != null && def.handObject != null)
                def.handObject.SetActive(false);
        }
        GameHUDController.Instance?.SetDropPrompt(false);
    }

    private void Update()
    {
        if (Paused.IsPaused) return;
        GameHUDController.Instance?.SetDropPrompt(!string.IsNullOrEmpty(CurrentHeldItem));
    }

    public void PickupItem(string itemName)
    {
        PickupItem(itemName, null);
    }

    public void PickupItem(string itemName, GameObject worldObject)
    {
        ItemDefs def = GetItemDefByName(itemName);
        if (def == null) return;

        if (!string.IsNullOrEmpty(CurrentHeldItem))
            DropLogic();

        CurrentHeldItem = def.itemName;
        _worldSourceObject = worldObject;
        if (worldObject != null)
        {
            worldObject.transform.SetParent(null, true);
            worldObject.SetActive(false);
        }

        if (def.handObject != null)
            def.handObject.SetActive(true);

        if (Audio != null && def.pickAudioClip != null)
            Audio.PlayOneShot(def.pickAudioClip);

        if (string.Equals(CurrentHeldItem, "Teddy", System.StringComparison.OrdinalIgnoreCase))
        {
            Object.FindFirstObjectByType<TeddyHunt>()?.StartHunt();
        }

        GameHUDController.Instance?.SetDropPrompt(true);
    }

    public ItemDefs GetItemDefByName(string itemName)
    {
        if (string.IsNullOrEmpty(itemName) || ItemDefs == null) return null;
        for (int i = 0; i < ItemDefs.Count; i++)
        {
            var d = ItemDefs[i];
            if (d != null && string.Equals(d.itemName, itemName, System.StringComparison.OrdinalIgnoreCase))
                return d;
        }
        return null;
    }

    public ItemDefs GetItem(string itemName) => GetItemDefByName(itemName);

    public bool IsHolding(string itemName)
    {
        return !string.IsNullOrEmpty(CurrentHeldItem) &&
               string.Equals(CurrentHeldItem, itemName, System.StringComparison.OrdinalIgnoreCase);
    }

    public void ConsumeHeldItem()
    {
        if (string.IsNullOrEmpty(CurrentHeldItem)) return;
        ItemDefs def = GetItemDefByName(CurrentHeldItem);
        if (def != null && def.handObject != null)
            def.handObject.SetActive(false);

        if (string.Equals(CurrentHeldItem, "Teddy", System.StringComparison.OrdinalIgnoreCase))
        {
            if (PlayerInteraction.Instance != null && PlayerInteraction.Instance.pickRay != null && PlayerInteraction.Instance.pickRay.PlayerStatus != null)
                PlayerInteraction.Instance.pickRay.PlayerStatus.HasTeddy = false;
            Object.FindFirstObjectByType<TeddyHunt>()?.ScheduleCalmDown(3.5f);
        }

        CurrentHeldItem = null;
        _worldSourceObject = null;
        GameHUDController.Instance?.SetDropPrompt(false);
    }

    private Transform ResolveDropCameraTransform()
    {
        if (PlayerInteraction.Instance != null && PlayerInteraction.Instance.pickRay != null)
            return PlayerInteraction.Instance.pickRay.transform;

        var parentCam = GetComponentInParent<Camera>();
        if (parentCam != null) return parentCam.transform;

        var fps = Object.FindFirstObjectByType<MobileFPS>();
        if (fps != null && fps.playerCamera2 != null)
            return fps.playerCamera2.transform;

        return Camera.main != null ? Camera.main.transform : transform;
    }

    public void DropLogic()
    {
        if (string.IsNullOrEmpty(CurrentHeldItem)) return;

        ItemDefs def = GetItemDefByName(CurrentHeldItem);
        if (def != null)
        {
            if (def.handObject != null)
                def.handObject.SetActive(false);

            Transform camT = ResolveDropCameraTransform();
            Vector3 forward = camT != null ? camT.forward.normalized : transform.forward;
            Vector3 spawnPos = def.dropPoint != null
                ? def.dropPoint.position
                : (camT != null ? camT.position + forward * 0.7f : transform.position);
            Quaternion spawnRot = def.dropPoint != null ? def.dropPoint.rotation : Quaternion.identity;

            if (camT != null)
            {
                Vector3 toSpawn = spawnPos - camT.position;
                float dist = toSpawn.magnitude;
                if (dist > 0.05f)
                {
                    int wallMask = ~((1 << 2) | (1 << 7) | (1 << 8) | (1 << 13) | (1 << 20));
                    if (Physics.Raycast(camT.position, toSpawn / dist, out RaycastHit hit, dist, wallMask, QueryTriggerInteraction.Ignore))
                        spawnPos = camT.position + (toSpawn / dist) * Mathf.Max(0.25f, hit.distance - 0.12f);
                }
            }

            GameObject dropped = null;
            if (_worldSourceObject != null)
            {
                // Static/stuck world items (e.g. CrowbarStuck, FrictionLocBaton) lack a Rigidbody;
                // spawn their clean dropPrefabObject while leaving the scene source inactive.
                if (_worldSourceObject.GetComponent<Rigidbody>() == null && def.dropPrefabObject != null)
                {
                    dropped = Instantiate(def.dropPrefabObject, spawnPos, spawnRot);
                }
                else
                {
                    _worldSourceObject.transform.SetParent(null, true);
                    _worldSourceObject.transform.position = spawnPos;
                    _worldSourceObject.transform.rotation = spawnRot;
                    _worldSourceObject.SetActive(true);
                    dropped = _worldSourceObject;
                }
            }
            else if (def.dropPrefabObject != null)
            {
                dropped = Instantiate(def.dropPrefabObject, spawnPos, spawnRot);
            }

            if (dropped != null)
            {
                foreach (var col in dropped.GetComponentsInChildren<Collider>(true))
                {
                    if (col != null && !col.isTrigger)
                        col.enabled = true;
                }

                EnsureDropSoundTrigger(dropped, def);

                if (!dropped.TryGetComponent<Rigidbody>(out var rb))
                    rb = dropped.AddComponent<Rigidbody>();
                Physics.SyncTransforms();
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.constraints = RigidbodyConstraints.None;
                rb.detectCollisions = true;
                if (rb.collisionDetectionMode == CollisionDetectionMode.Continuous)
                    rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.WakeUp();
                rb.AddForce(forward * mainDropSpeed, ForceMode.VelocityChange);
            }
        }

        if (string.Equals(CurrentHeldItem, "Teddy", System.StringComparison.OrdinalIgnoreCase))
        {
            if (PlayerInteraction.Instance != null && PlayerInteraction.Instance.pickRay != null && PlayerInteraction.Instance.pickRay.PlayerStatus != null)
                PlayerInteraction.Instance.pickRay.PlayerStatus.HasTeddy = false;
            Object.FindFirstObjectByType<TeddyHunt>()?.ScheduleCalmDown(3.5f);
        }

        CurrentHeldItem = null;
        _worldSourceObject = null;
        GameHUDController.Instance?.SetDropPrompt(false);
    }

    private static void EnsureDropSoundTrigger(GameObject dropped, ItemDefs def)
    {
        if (dropped == null) return;

        foreach (var sfx in dropped.GetComponentsInChildren<EnableSFX>(true))
            sfx.EnableDropSound();

        var st = dropped.GetComponentInChildren<SoundTrigger>(true);
        if (st == null && def != null && def.dropPrefabObject != null)
        {
            var prefabTrigger = def.dropPrefabObject.GetComponentInChildren<SoundTrigger>(true);
            if (prefabTrigger != null)
            {
                var clone = Instantiate(prefabTrigger.gameObject, dropped.transform, false);
                clone.name = prefabTrigger.gameObject.name;
                st = clone.GetComponent<SoundTrigger>();
            }
        }

        if (st != null)
        {
            st.gameObject.SetActive(true);
            st.enabled = true;
            st.Stopped = false;
            var col = st.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            var src = st.GetComponent<AudioSource>();
            if (src != null && src.volume <= 0f) src.volume = 1f;
        }
    }
}
