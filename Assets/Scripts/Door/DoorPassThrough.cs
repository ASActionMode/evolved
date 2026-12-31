using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class DoorPassThrough : MonoBehaviour
{
    private readonly List<Collider> _playerColliders = new List<Collider>();
    private readonly List<Collider> _doorColliders = new List<Collider>();
    private Coroutine _routine;

    public static void Begin(Animation animation, string clipName)
    {
        if (animation == null || string.IsNullOrEmpty(clipName)) return;
        AnimationClip clip = animation.GetClip(clipName);
        if (clip == null) return;
        AnimationState state = animation[clipName];
        float speed = state != null && Mathf.Abs(state.speed) > 0.001f ? Mathf.Abs(state.speed) : 1f;
        Begin(animation.transform, clip.length / speed);
    }

    public static void Begin(Transform root, float duration)
    {
        if (root == null || duration <= 0f) return;
        DoorPassThrough pass = root.GetComponent<DoorPassThrough>();
        if (pass == null) pass = root.gameObject.AddComponent<DoorPassThrough>();
        pass.Run(duration);
    }

    private void Run(float duration)
    {
        if (_routine != null) StopCoroutine(_routine);
        Restore();
        CollectColliders();
        for (int i = 0; i < _playerColliders.Count; i++)
            for (int j = 0; j < _doorColliders.Count; j++)
                Physics.IgnoreCollision(_playerColliders[i], _doorColliders[j], true);
        _routine = StartCoroutine(KeepPassable(duration));
    }

    private IEnumerator KeepPassable(float duration)
    {
        yield return new WaitForSeconds(duration);
        _routine = null;
        Restore();
    }

    private void CollectColliders()
    {
        _playerColliders.Clear();
        _doorColliders.Clear();

        PlayerMovement movement = FindFirstObjectByType<PlayerMovement>();
        Transform playerRoot = movement != null ? movement.transform : null;
        if (playerRoot != null)
        {
            Collider[] playerColliders = playerRoot.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < playerColliders.Length; i++)
            {
                Collider col = playerColliders[i];
                if (col != null && !col.isTrigger && col.enabled && col.gameObject.activeInHierarchy)
                    _playerColliders.Add(col);
            }

            CharacterController controller = playerRoot.GetComponentInChildren<CharacterController>(true);
            if (controller != null && !_playerColliders.Contains(controller) &&
                controller.enabled && controller.gameObject.activeInHierarchy)
                _playerColliders.Add(controller);
        }

        Collider[] doorColliders = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < doorColliders.Length; i++)
        {
            Collider col = doorColliders[i];
            if (col != null && !col.isTrigger && col.enabled && col.gameObject.activeInHierarchy)
                _doorColliders.Add(col);
        }
    }

    private void Restore()
    {
        for (int i = 0; i < _playerColliders.Count; i++)
        {
            Collider playerCol = _playerColliders[i];
            if (playerCol == null) continue;
            for (int j = 0; j < _doorColliders.Count; j++)
            {
                Collider doorCol = _doorColliders[j];
                if (doorCol != null)
                    Physics.IgnoreCollision(playerCol, doorCol, false);
            }
        }
        _playerColliders.Clear();
        _doorColliders.Clear();
    }

    private void OnDisable()
    {
        if (_routine != null) StopCoroutine(_routine);
        _routine = null;
        Restore();
    }
}
