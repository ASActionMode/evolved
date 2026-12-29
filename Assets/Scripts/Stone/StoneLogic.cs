using System.Collections;
using UnityEngine;

public class StoneLogic : MonoBehaviour
{
    public bool canHurtGeneral = true;
    public bool canHurtPlayer;
    public GameObject EnemyControl;
    public GameObject PS;
    public GameObject smoke;

    private EnemyController _ec;
    private PlayerStatus _ps;

    private void Start()
    {
        _ec = EnemyControl != null ? EnemyControl.GetComponent<EnemyController>() : Object.FindFirstObjectByType<EnemyController>();
        _ps = PS != null ? PS.GetComponent<PlayerStatus>() : Object.FindFirstObjectByType<PlayerStatus>();
        StartCoroutine(TimerEndOffAbility());
    }

    private void OnTriggerEnter(Collider hit)
    {
        if (Paused.IsPaused) return;

        if (canHurtGeneral)
        {
            var granny = hit.GetComponentInParent<AI_Granny>();
            if (granny != null)
            {
                bool isHead = hit.gameObject.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (hit.isTrigger && !isHead) return;
                canHurtGeneral = false;
                if (isHead)
                    _ec?.GrannyDeathS(0, true);
                else
                    granny.HitWithStone(true);
                if (smoke != null) Instantiate(smoke, transform.position, Quaternion.identity);
                Destroy(gameObject);
                return;
            }

            var grandpa = hit.GetComponentInParent<AI_Grandpa>();
            if (grandpa != null)
            {
                bool isHead = hit.gameObject.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (hit.isTrigger && !isHead) return;
                canHurtGeneral = false;
                if (isHead)
                    _ec?.GrandpaDeathS(0, true);
                else
                    grandpa.HitWithStone(true);
                if (smoke != null) Instantiate(smoke, transform.position, Quaternion.identity);
                Destroy(gameObject);
                return;
            }

            var wj = hit.GetComponentInParent<WindowJumping>() ?? Object.FindFirstObjectByType<WindowJumping>();
            if (wj != null && !wj.initiatedEvent &&
                (hit.gameObject.name == "SubwayCrowbarRoomWindow" ||
                 hit.gameObject.name == "SubwayCrowbarRoomCollisionWindowGlass" ||
                 (wj.windowOld != null && (hit.gameObject == wj.windowOld || hit.transform.IsChildOf(wj.windowOld.transform)))))
            {
                canHurtGeneral = false;
                wj.DestroyWindow();
                Destroy(gameObject);
                return;
            }

            var crow = hit.GetComponentInParent<CrowChimney>();
            if (crow != null)
            {
                canHurtGeneral = false;
                crow.HurtBird();
                Destroy(gameObject);
                return;
            }

            var alli = hit.GetComponentInParent<AI_Alligator>();
            if (alli != null)
            {
                canHurtGeneral = false;
                alli.HurtAlligatorWeapon();
                Destroy(gameObject);
                return;
            }
        }

        if (canHurtPlayer && hit.CompareTag("Player"))
        {
            canHurtPlayer = false;
            var fh = hit.GetComponentInParent<FallingHolder>() ?? Object.FindFirstObjectByType<FallingHolder>();
            if (fh != null && fh.playerAnimation != null && fh.LandBad != null && fh.playerAnimation.GetClip(fh.LandBad.name) != null)
            {
                fh.playerAnimation.Rewind(fh.LandBad.name);
                fh.playerAnimation.Play(fh.LandBad.name);
            }
            _ps?.DamageFeet();
            Destroy(gameObject);
        }
    }

    private IEnumerator TimerEndOffAbility()
    {
        yield return new WaitForSeconds(0.35f);
        canHurtGeneral = false;
        canHurtPlayer = false;
        Destroy(gameObject, 2.5f);
    }
}
