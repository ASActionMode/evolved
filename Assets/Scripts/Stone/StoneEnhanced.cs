using UnityEngine;

public class StoneEnhanced : MonoBehaviour
{
    public MeshFilter mf;
    public Mesh stoneLava;
    public Mesh stoneIcy;
    public Mesh stoneMagenta;
    public Texture stoneLavaTexture;
    public Texture stoneIcyTexture;
    public Texture stoneMagentaTexture;
    public GameObject impactLava;
    public GameObject impactIce;
    public GameObject impactPower;
    public GameObject impactSmoke;
    public GameObject impactSmokeNoHits;
    public bool onCollision;
    public bool grannyShot;
    [HideInInspector]
    public bool isProjectile;

    private int _slingVariant;
    private bool _hasImpacted;
    private float _spawnTime;

    private void Start()
    {
        _spawnTime = Time.time;
        string activeSkin = PlayerPrefs.GetString(GameSettingsKeys.ActiveSkin, "Default");
        _slingVariant = activeSkin == "Ice" ? 1 : (activeSkin == "Lava" ? 2 : (activeSkin == "Magenta" ? 3 : 0));
        if (mf == null) mf = GetComponentInChildren<MeshFilter>();
        var rend = GetComponentInChildren<Renderer>();

        if (_slingVariant == 1 && stoneIcy != null)
        {
            if (mf != null) mf.sharedMesh = stoneIcy;
            if (rend != null && stoneIcyTexture != null) rend.material.mainTexture = stoneIcyTexture;
        }
        else if (_slingVariant == 2 && stoneLava != null)
        {
            if (mf != null) mf.sharedMesh = stoneLava;
            if (rend != null && stoneLavaTexture != null) rend.material.mainTexture = stoneLavaTexture;
        }
        else if (_slingVariant == 3 && stoneMagenta != null)
        {
            if (mf != null) mf.sharedMesh = stoneMagenta;
            if (rend != null && stoneMagentaTexture != null) rend.material.mainTexture = stoneMagentaTexture;
        }
    }

    private bool IsCombatProjectile()
    {
        return isProjectile || (onCollision && gameObject.layer != 7);
    }

    private void OnCollisionEnter(Collision other)
    {
        if (!IsCombatProjectile() || !onCollision || _hasImpacted) return;
        if (other.collider != null && ShouldIgnoreCollider(other.collider)) return;
        SpawnImpact(other.contacts.Length > 0 ? other.contacts[0].point : transform.position, other.collider);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsCombatProjectile() || _hasImpacted) return;
        if (other == null || ShouldIgnoreCollider(other)) return;
        if (onCollision && !IsDirectTriggerTarget(other)) return;
        if (other.isTrigger &&
            other.GetComponentInParent<AI_Granny>() == null &&
            other.GetComponentInParent<AI_Grandpa>() == null &&
            !IsDirectTriggerTarget(other))
            return;
        SpawnImpact(transform.position, other);
    }

    private bool IsPlayerCollider(Collider col)
    {
        if (col == null) return false;
        if (col.GetComponentInParent<MobileFPS>() != null) return true;
        return col.CompareTag("Player");
    }

    private static void DisableGrannyImpactHurt(GameObject fx)
    {
        if (fx == null) return;
        var effects = fx.GetComponentsInChildren<ImpactEffect>(true);
        for (int i = 0; i < effects.Length; i++)
            effects[i].enabled = false;
        var logics = fx.GetComponentsInChildren<StoneLogic>(true);
        for (int i = 0; i < logics.Length; i++)
        {
            logics[i].canHurtGeneral = false;
            logics[i].canHurtPlayer = false;
            logics[i].enabled = false;
        }
    }

    private bool IsDirectTriggerTarget(Collider col)
    {
        if (col == null) return false;
        if (grannyShot && IsPlayerCollider(col)) return true;
        if (IsHeadCollider(col) && (col.GetComponentInParent<AI_Granny>() != null || col.GetComponentInParent<AI_Grandpa>() != null))
            return true;
        if (col.GetComponentInParent<CrowChimney>() != null ||
            col.GetComponentInParent<AI_Alligator>() != null ||
            col.GetComponentInParent<TicketControlBot>() != null ||
            col.GetComponentInParent<FacilityBot>() != null ||
            col.GetComponentInParent<PropaneExplosion>() != null ||
            col.GetComponentInParent<GasExplosion>() != null)
            return true;

        var wj = col.GetComponentInParent<WindowJumping>() ?? Object.FindFirstObjectByType<WindowJumping>();
        return wj != null && !wj.initiatedEvent && IsSubwayWindowCollider(col, wj);
    }

    private bool ShouldIgnoreCollider(Collider hitCol)
    {
        if (grannyShot && hitCol.GetComponentInParent<AI_Granny>() != null) return true;
        if (!grannyShot && (hitCol.CompareTag("Player") ||
                            hitCol.GetComponentInParent<PlayerStatus>() != null ||
                            hitCol.GetComponentInParent<MobileFPS>() != null ||
                            hitCol.GetComponentInParent<PickRay>() != null ||
                            hitCol.GetComponentInParent<FollowHand>() != null))
            return true;
        if (hitCol.isTrigger && !IsHeadCollider(hitCol) && (hitCol.GetComponentInParent<AI_Granny>() != null || hitCol.GetComponentInParent<AI_Grandpa>() != null))
            return true;
        return false;
    }

    private static bool IsHeadCollider(Collider hitCol)
    {
        if (hitCol == null) return false;
        return hitCol.gameObject.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsSubwayWindowCollider(Collider hitCol, WindowJumping wj)
    {
        if (hitCol == null) return false;
        string n = hitCol.gameObject.name;
        if (n == "SubwayCrowbarRoomWindow" || n == "SubwayCrowbarRoomCollisionWindowGlass")
            return true;
        if (wj != null && wj.windowOld != null)
            return hitCol.gameObject == wj.windowOld || hitCol.transform.IsChildOf(wj.windowOld.transform);
        return false;
    }

    private void SpawnImpact(Vector3 point, Collider hitCol)
    {
        _hasImpacted = true;
        GameObject fx = impactSmokeNoHits;
        int deathType = 0;

        if (_slingVariant == 1) { fx = impactIce; deathType = 1; }
        else if (_slingVariant == 2) { fx = impactLava; deathType = 2; }
        else if (_slingVariant == 3) { fx = impactPower; deathType = 0; }
        else if (impactSmoke != null) { fx = impactSmoke; }

        GameObject spawnedFx = fx != null ? Instantiate(fx, point, Quaternion.identity) : null;
        bool handledDirectHit = false;

        if (grannyShot)
        {
            DisableGrannyImpactHurt(spawnedFx);
            if (IsPlayerCollider(hitCol))
            {
                handledDirectHit = true;
                var ps = Object.FindFirstObjectByType<PlayerStatus>();
                if (ps != null) ps.DamageFeet();
            }
        }
        else if (hitCol != null)
        {
            var ec = Object.FindFirstObjectByType<EnemyController>();
            var granny = hitCol.GetComponentInParent<AI_Granny>();
            if (granny != null)
            {
                handledDirectHit = true;
                if (IsHeadCollider(hitCol))
                    ec?.GrannyDeathS(deathType, true);
                else
                    granny.HitWithStone(true);
            }
            else if (hitCol.GetComponentInParent<AI_Grandpa>() is AI_Grandpa grandpa)
            {
                handledDirectHit = true;
                if (IsHeadCollider(hitCol))
                    ec?.GrandpaDeathS(deathType, true);
                else
                    grandpa.HitWithStone(true);
            }
            else
            {
                var wj = hitCol.GetComponentInParent<WindowJumping>() ?? Object.FindFirstObjectByType<WindowJumping>();
                if (wj != null && !wj.initiatedEvent && IsSubwayWindowCollider(hitCol, wj))
                {
                    handledDirectHit = true;
                    wj.DestroyWindow();
                }
                else if (hitCol.GetComponentInParent<CrowChimney>() is CrowChimney crow)
                {
                    handledDirectHit = true;
                    crow.HurtBird();
                }
                else if (hitCol.GetComponentInParent<AI_Alligator>() is AI_Alligator alli)
                {
                    handledDirectHit = true;
                    alli.HurtAlligatorWeapon();
                }
                else if (hitCol.GetComponentInParent<TicketControlBot>() is TicketControlBot bot)
                {
                    handledDirectHit = true;
                    bot.DeathUponRobot();
                }
                else if (hitCol.GetComponentInParent<FacilityBot>() is FacilityBot fbot)
                {
                    handledDirectHit = true;
                    fbot.DeathUponRobot();
                }
                else if (hitCol.GetComponentInParent<PropaneExplosion>() is PropaneExplosion prop)
                {
                    handledDirectHit = true;
                    prop.Boom();
                }
                else if (hitCol.GetComponentInParent<GasExplosion>() is GasExplosion gas)
                {
                    handledDirectHit = true;
                    gas.ExplodeGas();
                }
            }
        }

        if (handledDirectHit && spawnedFx != null && spawnedFx.TryGetComponent<StoneLogic>(out var spawnedLogic))
            spawnedLogic.canHurtGeneral = false;

        if (TryGetComponent<Collider>(out var ownCol))
            ownCol.enabled = false;
        Destroy(gameObject, 0.05f);
    }
}
