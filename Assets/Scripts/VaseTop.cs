using UnityEngine;

public class VaseTop : MonoBehaviour
{
    public bool didIt;
    public string nameVase;
    public string otherVaseName;
    public VaseTop[] vts;

    private void OnTriggerEnter(Collider other)
    {
        if (didIt) return;
        if (!string.IsNullOrEmpty(nameVase) &&
            other.gameObject.name.IndexOf(nameVase, System.StringComparison.OrdinalIgnoreCase) >= 0)
        {
            didIt = true;
            if (vts != null)
            {
                bool allDone = true;
                foreach (var vt in vts)
                {
                    if (vt != null && !vt.didIt) { allDone = false; break; }
                }
                if (allDone)
                {
                    var disk = Object.FindFirstObjectByType<DiskLogic>();
                    if (disk != null)
                    {
                        disk.vaseGrannyFilled = true;
                        disk.vaseGrandpaFilled = true;
                    }
                }
            }
        }
    }
}
