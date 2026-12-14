using System.Collections.Generic;
using UnityEngine;

public class LogSpawner : MonoBehaviour
{
    [SerializeField] private LogObstacle logPrefab;

    [Header("Layout")]
    [SerializeField] private float firstZ = 40f;
    [SerializeField] private float lastZ = 540f;
    [SerializeField] private float spacing = 22f;
    [SerializeField] private float jitter = 6f;
    [SerializeField] private Vector2 xRange = new Vector2(-2.5f, 2.5f);
    [SerializeField] private Vector2 yawRange = new Vector2(-12f, 12f);

    [Header("Culling")]
    [SerializeField] private Transform player;
    [SerializeField] private float cullBehind = 30f;
    [SerializeField] private float cullAhead = 80f;

    private readonly List<LogObstacle> spawned = new List<LogObstacle>();

    private void Start()
    {
        if (logPrefab == null)
        {
            Debug.LogError("LogSpawner: no log prefab assigned. " +
                           "Drag Assets/Prefabs/Log_Obstacle.prefab into the LogSpawner field, then press Play again.");
            return;
        }

        if (player == null)
        {
            var runner = FindAnyObjectByType<PlayerRunner>();
            player = runner != null ? runner.transform : null;
            if (player == null)
            {
                Debug.LogError("LogSpawner: no PlayerRunner in the scene; culling disabled.");
            }
        }

        for (float z = firstZ; z <= lastZ; z += spacing)
        {
            LogObstacle log = Instantiate(logPrefab, transform);
            log.name = $"Log_{spawned.Count + 1}";

            log.transform.SetPositionAndRotation(
                new Vector3(Random.Range(xRange.x, xRange.y), 0f, z + Random.Range(-jitter, jitter)),
                Quaternion.Euler(0f, Random.Range(yawRange.x, yawRange.y), 0f));

            spawned.Add(log);
        }
    }

    private void Update()
    {
        Cull();
    }

    private void Cull()
    {
        if (player == null || spawned.Count == 0) return;

        float pz = player.position.z;
        float minZ = pz - cullBehind;
        float maxZ = pz + cullAhead;

        for (int i = 0; i < spawned.Count; i++)
        {
            LogObstacle log = spawned[i];
            if (log == null) continue;

            bool wantActive = log.transform.position.z >= minZ && log.transform.position.z <= maxZ;

            if (log.gameObject.activeSelf != wantActive)
            {
                log.gameObject.SetActive(wantActive);
            }
        }
    }
}
