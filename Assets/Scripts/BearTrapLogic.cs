using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Granny3OSP.UI;

public class BearTrapLogic : MonoBehaviour
{
    public static readonly List<BearTrapLogic> ActiveTraps = new List<BearTrapLogic>();
    public AudioClip PlacedTrap;
    public AudioClip AggroSound;
    public bool Placed;
    public bool TrappedPlayer;
    public Animation Anim;
    public AnimationClip Clip;
    public GameObject RayB;
    public GameObject ScEFF;
    public GameObject Noise;
    public GameObject Player;
    public float RayDistance = 3f;
    public bool PlayerHit;
    public Transform RayCaster;
    public bool ItemCaughtIt;
    public Collider collMain;

    private AudioSource _audio;

    private GameObject _spawnedNoise;
    private PlayerStatus _trappedStatus;
    private float _spawnTime;

    private void OnEnable()
    {
        if (!ActiveTraps.Contains(this))
            ActiveTraps.Add(this);
    }

    private void OnDisable()
    {
        ActiveTraps.Remove(this);
    }

    private void Start()
    {
        _spawnTime = Time.time;
        _audio = GetComponent<AudioSource>();
        if (_audio != null && PlacedTrap != null)
            _audio.PlayOneShot(PlacedTrap);
        if (RayB != null) RayB.SetActive(false);
        if (Anim != null)
        {
            Anim.playAutomatically = false;
            Anim.Stop();
        }
    }

    private void Update()
    {
        if (Paused.IsPaused) return;

        if (TrappedPlayer && _trappedStatus != null && _trappedStatus.Killed)
            ShootGun();
    }

    private IEnumerator TimerDes()
    {
        yield return new WaitForSeconds(0.15f);
        if (Noise != null)
        {
            if (Noise.scene.IsValid())
                Noise.SetActive(true);
            else
            {
                _spawnedNoise = SoundTrigger.SpawnNoise(Noise, transform.position, Quaternion.identity);
                if (_spawnedNoise != null) Destroy(_spawnedNoise, 10f);
            }
        }
        if (collMain != null) collMain.enabled = false;
    }

    private IEnumerator TimerDesItem()
    {
        yield return new WaitForSeconds(1.5f);
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (TrappedPlayer || ItemCaughtIt || Paused.IsPaused) return;

        PlayerStatus ps = other.GetComponent<PlayerStatus>() ?? other.GetComponentInParent<PlayerStatus>();
        if (other.CompareTag("Player") || ps != null)
        {
            if (ps != null && (ps.Killed || ps.IsJumpscared)) return;

            TrappedPlayer = true;
            PlayerHit = true;
            Player = ps != null ? ps.gameObject : other.gameObject;
            _trappedStatus = ps;

            if (collMain != null) collMain.enabled = false;

            if (Anim != null && Clip != null)
                Anim.Play(Clip.name);
            else if (Anim != null)
                Anim.Play();

            if (_audio != null && AggroSound != null)
                _audio.PlayOneShot(AggroSound);

            var fps = Player.GetComponent<MobileFPS>() ?? Player.GetComponentInParent<MobileFPS>();
            if (fps != null) fps.AbleToMove = false;

            var se = (ScEFF != null ? ScEFF.GetComponent<ScreenEffects>() : null) ?? Object.FindFirstObjectByType<ScreenEffects>();
            se?.HurtPlayer(false);

            var granny = Object.FindFirstObjectByType<AI_Granny>();
            granny?.AlertToTrap(transform.position);

            if (RayB != null) RayB.SetActive(true);
            GameHUDController.Instance?.SetBearTrapUI(true, 0f);
            StartCoroutine(TimerDes());
        }
        else if (!other.isTrigger &&
                 Time.time - _spawnTime > 0.5f &&
                 other.attachedRigidbody != null &&
                 !other.attachedRigidbody.isKinematic &&
                 !other.CompareTag("granny") &&
                 !other.CompareTag("granpa") &&
                 !other.CompareTag("Player") &&
                 other.GetComponentInParent<AI_Granny>() == null &&
                 other.GetComponentInParent<AI_Grandpa>() == null)
        {
            ItemCaughtIt = true;
            if (Anim != null && Clip != null) Anim.Play(Clip.name);
            else if (Anim != null) Anim.Play();
            if (_audio != null && AggroSound != null) _audio.PlayOneShot(AggroSound);
            StartCoroutine(TimerDesItem());
        }
    }

    public void ShootGun()
    {
        TrappedPlayer = false;
        GameHUDController.Instance?.SetBearTrapUI(false, 0f);
        if (Player != null)
        {
            var fps = Player.GetComponent<MobileFPS>() ?? Player.GetComponentInParent<MobileFPS>();
            if (fps != null) fps.AbleToMove = true;
        }
        if (_spawnedNoise != null) Destroy(_spawnedNoise);
        Destroy(gameObject);
    }
}
