using System.Collections;
using UnityEngine;

public class RagdollPL : MonoBehaviour
{
    public AudioClip[] Sounds;
    public AudioClip[] GrassFalls;
    public AudioClip Water;
    public bool OnlyOnce;
    public float TimesDropped;
    public bool CanWater;
    public bool Stopped;
    public bool DestroyOnSound;
    public bool WaterDes;
    public bool LookCamVal;
    public GameObject CameraPlayer;
    public GameObject ManagerPL;
    public GameObject RagdollParent;
    public Vector3 ImpactDirection;
    public Rigidbody NeckRigidbody;
    public Rigidbody MainBodyRigidbody;
    public float NeckDrag = 1.5f;
    public float DownDrag = 4f;
    public float GrannyForce = 5f;
    public float GrandpaForce = 5f;
    public float NormalForce = 3f;
    public float HowManyBumps;
    public float MaxBumps = 3f;
    public float NeckBounceForce;
    public float BodyBounceForce;
    public Transform InitialPositionCam;
    public float CamMoveDuration = 0.5f;
    public Transform RagdollTransform;
    public GameObject ElectricSparkles;

    private AudioSource _audio;
    private float _lastBumpSoundTime = -10f;
    private FootStep _footStep;

    private void Awake()
    {
        ConfigureRagdollPhysics();
    }

    private void Start()
    {
        _audio = GetComponent<AudioSource>();
        _footStep = Object.FindFirstObjectByType<FootStep>();
        ConfigureRagdollCamera();
        ImpactBodyFloor();
        StartCoroutine(DestroyTimer());
    }

    private void ConfigureRagdollPhysics()
    {
        Transform root = RagdollParent != null ? RagdollParent.transform : transform.root;
        foreach (var rb in root.GetComponentsInChildren<Rigidbody>(true))
        {
            if (rb == null) continue;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.linearDamping = Mathf.Max(rb.linearDamping, 0.75f);
            rb.angularDamping = Mathf.Max(rb.angularDamping, 1.8f);
            rb.maxAngularVelocity = 6f;
            rb.maxDepenetrationVelocity = 3.0f;
            rb.solverIterations = 12;
            rb.solverVelocityIterations = 6;
        }

        foreach (var joint in root.GetComponentsInChildren<CharacterJoint>(true))
        {
            if (joint == null) continue;
            joint.enableProjection = true;
            joint.projectionDistance = 0.04f;
            joint.projectionAngle = 12f;
            joint.enableCollision = false;
        }
    }

    private void ConfigureRagdollCamera()
    {
        GameObject camObj = CameraPlayer;
        if (camObj == null)
        {
            Transform root = RagdollParent != null ? RagdollParent.transform : transform.root;
            var childCam = root.GetComponentInChildren<Camera>(true);
            if (childCam != null) camObj = childCam.gameObject;
        }

        if (camObj != null && camObj.TryGetComponent<Camera>(out var cam))
        {
            cam.enabled = true;
            cam.fieldOfView = GameSettingsKeys.GetFovDegrees();
            cam.nearClipPlane = Mathf.Max(cam.nearClipPlane, 0.05f);
            cam.depth = 1f;
            if (camObj.TryGetComponent<AudioListener>(out var listener))
                listener.enabled = true;
        }
    }

    public void LookAt(Transform target)
    {
        if (CameraPlayer != null && target != null)
            CameraPlayer.transform.LookAt(target);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (Stopped || collision == null) return;
        if (collision.relativeVelocity.magnitude < 1.1f) return;
        if (collision.collider != null && collision.collider.CompareTag("water"))
        {
            if (_audio != null && Water != null) _audio.PlayOneShot(Water);
            Stopped = true;
            return;
        }

        TryPlayBumpSound();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Stopped || other == null) return;
        if (other.CompareTag("water"))
        {
            if (_audio != null && Water != null) _audio.PlayOneShot(Water);
            Stopped = true;
        }
    }

    private void TryPlayBumpSound()
    {
        int maxAllowed = MaxBumps > 0f ? Mathf.RoundToInt(MaxBumps) : 2;
        if (HowManyBumps >= maxAllowed) return;
        if (Time.time - _lastBumpSoundTime < 0.25f) return;

        _lastBumpSoundTime = Time.time;
        HowManyBumps += 1f;
        PlayRandomSound();
    }

    private IEnumerator DestroyTimer()
    {
        // Keep the ragdoll camera alive until Days.KillRagdolls() clears it after black fade-out.
        yield return new WaitForSeconds(10f);
        Destroy(RagdollParent != null ? RagdollParent : gameObject);
    }

    public void PlayRandomSound()
    {
        if (_audio == null) return;
        AudioClip[] pool = (_footStep != null && _footStep.Outside && GrassFalls != null && GrassFalls.Length > 0)
            ? GrassFalls
            : Sounds;
        if (pool == null || pool.Length == 0) return;

        AudioClip clip = pool[Random.Range(0, pool.Length)];
        if (clip != null) _audio.PlayOneShot(clip);
    }

    public void ImpactBodyFloor()
    {
        Vector3 dir = ImpactDirection.sqrMagnitude > 0.001f ? ImpactDirection.normalized : -transform.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.001f) dir = Vector3.back;
        dir.Normalize();

        float impulse = Mathf.Clamp(NormalForce > 0f ? NormalForce : 2.5f, 1.0f, 3.5f);
        if (MainBodyRigidbody != null)
        {
            MainBodyRigidbody.linearVelocity = Vector3.zero;
            MainBodyRigidbody.angularVelocity = Vector3.zero;
            MainBodyRigidbody.AddForce(dir * impulse + Vector3.up * 0.45f, ForceMode.VelocityChange);
            MainBodyRigidbody.AddTorque(new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 1f), Random.Range(-1.5f, 1.5f)), ForceMode.VelocityChange);
        }

        if (NeckRigidbody != null)
        {
            NeckRigidbody.linearVelocity = Vector3.zero;
            NeckRigidbody.angularVelocity = Vector3.zero;
            NeckRigidbody.AddForce(dir * (impulse * 0.45f), ForceMode.VelocityChange);
        }
    }

    private IEnumerator MoveCamToInitial()
    {
        yield return new WaitForSeconds(CamMoveDuration);
    }
}
