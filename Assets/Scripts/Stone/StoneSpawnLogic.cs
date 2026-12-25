using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class StoneSpawnLogic : MonoBehaviour
{
    public GameObject stoneObj;
    public float spawnTimer = 25f;
    public float minX = -15f;
    public float maxX = 15f;
    public float minZ = -15f;
    public float maxZ = 15f;
    public List<GameObject> spawnedRocks = new List<GameObject>();

    private StoneCheckPresence[] _houseZones;

    private void Start()
    {
        _houseZones = FindObjectsByType<StoneCheckPresence>(FindObjectsSortMode.None);
        SpawnStones();
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Mathf.Max(5f, spawnTimer));
            CleanupList();
            if (spawnedRocks.Count < 4)
                SpawnStones();
        }
    }

    public void CleanupList()
    {
        for (int i = spawnedRocks.Count - 1; i >= 0; i--)
        {
            if (spawnedRocks[i] == null || !spawnedRocks[i].activeInHierarchy)
                spawnedRocks.RemoveAt(i);
        }
    }

    public void WipeOutStones()
    {
        foreach (var r in spawnedRocks)
            if (r != null) Destroy(r);
        spawnedRocks.Clear();
    }

    public void SpawnStones()
    {
        if (stoneObj == null) return;
        if (_houseZones == null || _houseZones.Length == 0)
            _houseZones = FindObjectsByType<StoneCheckPresence>(FindObjectsSortMode.None);

        for (int i = spawnedRocks.Count; i < 4; i++)
        {
            if (TryFindOutsideSpawnPosition(out Vector3 spawnPos))
            {
                GameObject stone = Instantiate(stoneObj, spawnPos, Quaternion.identity);
                spawnedRocks.Add(stone);
            }
        }
    }

    private bool TryFindOutsideSpawnPosition(out Vector3 spawnPos)
    {
        const int maxAttempts = 24;
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            Vector3 candidate = transform.position + new Vector3(
                Random.Range(minX, maxX),
                0f,
                Random.Range(minZ, maxZ));

            if (!Physics.Raycast(candidate + Vector3.up * 25f, Vector3.down, out RaycastHit hit, 35f, ~0, QueryTriggerInteraction.Ignore))
                continue;

            if (!IsOutsideGroundHit(hit))
                continue;

            if (IsTooCloseToHouseOrObstruction(hit.point, hit.collider))
                continue;

            if (IsTooCloseToOtherStones(hit.point))
                continue;

            spawnPos = hit.point + Vector3.up * 0.1f;
            return true;
        }

        spawnPos = Vector3.zero;
        return false;
    }

    private static bool IsOutsideGroundHit(RaycastHit hit)
    {
        if (hit.collider == null || hit.normal.y < 0.7f)
            return false;

        GameObject hitGo = hit.collider.gameObject;
        if (hitGo.name.IndexOf("GrassOutside", System.StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        return hit.collider.CompareTag("grus") &&
               hitGo.name.IndexOf("Cellar", System.StringComparison.OrdinalIgnoreCase) < 0 &&
               hit.point.y > -1.5f && hit.point.y < 4.0f;
    }

    private bool IsTooCloseToHouseOrObstruction(Vector3 point, Collider groundCollider)
    {
        if (_houseZones != null)
        {
            for (int i = 0; i < _houseZones.Length; i++)
            {
                if (_houseZones[i] == null) continue;
                var zoneCol = _houseZones[i].GetComponent<Collider>();
                if (zoneCol != null && zoneCol.bounds.Contains(point))
                    return true;
            }
        }

        Collider[] nearby = Physics.OverlapSphere(point + Vector3.up * 0.35f, 2.5f, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < nearby.Length; i++)
        {
            Collider col = nearby[i];
            if (col == null || col == groundCollider) continue;

            if (col.GetComponentInParent<StoneCheckPresence>() != null)
                return true;

            if (col.isTrigger) continue;

            if (col.gameObject.layer == 10 || col.GetComponentInParent<DoorLogic>() != null)
                return true;

            string n = col.gameObject.name;
            if (n.IndexOf("House", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Porch", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Roof", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Shed", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }

    private bool IsTooCloseToOtherStones(Vector3 point)
    {
        for (int i = 0; i < spawnedRocks.Count; i++)
        {
            if (spawnedRocks[i] == null || !spawnedRocks[i].activeInHierarchy) continue;
            if ((spawnedRocks[i].transform.position - point).sqrMagnitude < 2.25f)
                return true;
        }
        return false;
    }
}
