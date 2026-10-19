using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class WormSpawner : MonoBehaviour
{
    public static WormSpawner Instance { get; private set; }

    [SerializeField] private GameObject wormPrefab;
    [SerializeField] private float respawnDelay = 0.35f;
    [SerializeField] private bool spawnOnStart = true;
    [SerializeField] private string wormTag = "Worm";

    private Coroutine respawnCoroutine;
    private GameObject activeWorm;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple WormSpawner instances found. Keeping the first one.", this);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (!spawnOnStart || HasLiveWorm())
        {
            return;
        }

        SpawnNow();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnValidate()
    {
        respawnDelay = Mathf.Max(0f, respawnDelay);
    }

    public void SpawnAfterDelay(GameObject consumedWorm = null)
    {
        if (!isActiveAndEnabled || wormPrefab == null)
        {
            return;
        }

        if (consumedWorm != null && activeWorm == consumedWorm)
        {
            activeWorm = null;
        }

        if (HasLiveWorm(consumedWorm))
        {
            return;
        }

        if (respawnCoroutine != null)
        {
            StopCoroutine(respawnCoroutine);
        }

        respawnCoroutine = StartCoroutine(SpawnAfterDelayRoutine());
    }

    public void SpawnNow()
    {
        if (wormPrefab == null || HasLiveWorm())
        {
            return;
        }

        Transform spawnTransform = transform;
        GameObject wormInstance = Instantiate(
            wormPrefab,
            spawnTransform.position,
            spawnTransform.rotation);

        wormInstance.name = wormPrefab.name;
        activeWorm = wormInstance;
    }

    private IEnumerator SpawnAfterDelayRoutine()
    {
        if (respawnDelay > 0f)
        {
            yield return new WaitForSeconds(respawnDelay);
        }

        respawnCoroutine = null;
        SpawnNow();
    }

    private bool HasLiveWorm(GameObject ignoredWorm = null)
    {
        if (activeWorm != null && activeWorm != ignoredWorm)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(wormTag))
        {
            return false;
        }

        GameObject[] existingWorms = GameObject.FindGameObjectsWithTag(wormTag);

        for (int i = 0; i < existingWorms.Length; i++)
        {
            GameObject existingWorm = existingWorms[i];

            if (existingWorm == null || existingWorm == ignoredWorm)
            {
                continue;
            }

            activeWorm = existingWorm;
            return true;
        }

        return false;
    }
}
