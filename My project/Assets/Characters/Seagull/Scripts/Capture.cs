using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class Capture : MonoBehaviour
{
    [SerializeField] private string wormTag = "Worm";

    private readonly List<GameObject> overlappingWorms = new List<GameObject>();

    private void Awake()
    {
        if (TryGetComponent(out Collider2D collider2D))
        {
            collider2D.isTrigger = true;
        }
    }

    private void OnValidate()
    {
        if (TryGetComponent(out Collider2D collider2D))
        {
            collider2D.isTrigger = true;
        }
    }

    private void Update()
    {
        if (!IsChipHeld())
        {
            return;
        }

        for (int i = overlappingWorms.Count - 1; i >= 0; i--)
        {
            GameObject worm = overlappingWorms[i];

            if (worm == null)
            {
                overlappingWorms.RemoveAt(i);
                continue;
            }

            overlappingWorms.RemoveAt(i);
            WormSpawner.Instance?.SpawnAfterDelay(worm);
            Destroy(worm);
            break;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryTrackWorm(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        GameObject worm = GetWormRoot(other);

        if (worm != null)
        {
            overlappingWorms.Remove(worm);
        }
    }

    private void OnDisable()
    {
        overlappingWorms.Clear();
    }

    private void TryTrackWorm(Collider2D other)
    {
        GameObject worm = GetWormRoot(other);

        if (worm == null || overlappingWorms.Contains(worm))
        {
            return;
        }

        overlappingWorms.Add(worm);
    }

    private GameObject GetWormRoot(Collider2D other)
    {
        if (other == null)
        {
            return null;
        }

        Transform current = other.transform;

        while (current != null)
        {
            if (current.gameObject.CompareTag(wormTag))
            {
                return current.gameObject;
            }

            current = current.parent;
        }

        return null;
    }

    private static bool IsChipHeld()
    {
#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current?.spaceKey.isPressed == true)
        {
            return true;
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.Space);
#else
        return false;
#endif
    }
}
