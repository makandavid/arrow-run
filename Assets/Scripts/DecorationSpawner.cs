using System.Collections.Generic;
using UnityEngine;

public class DecorationSpawner : MonoBehaviour
{
    [SerializeField] private DecorCatalog catalog;

    [Header("Extent (z along the track)")]
    [SerializeField] private float startZ = 6f;
    [SerializeField] private float endZ = 585f;

    [Header("Plants - grass and flowers")]
    [SerializeField] private Vector2 plantBand = new Vector2(5.8f, 9.5f);
    [SerializeField] private float plantSpacing = 10f;

    [Header("Stones")]
    [SerializeField] private Vector2 stoneBand = new Vector2(7.5f, 13f);
    [SerializeField] private float stoneSpacing = 18f;

    [Header("Cacti")]
    [SerializeField] private Vector2 cactusBand = new Vector2(11f, 19f);
    [SerializeField] private float cactusSpacing = 26f;

    [Header("Trees")]
    [SerializeField] private Vector2 treeBand = new Vector2(20f, 55f);
    [SerializeField] private float treeSpacing = 12f;

    [Header("Fences")]
    [SerializeField] private float fenceX = 6.5f;
    [SerializeField] private int fenceRuns = 3;
    [SerializeField] private Vector2 fenceRunSegments = new Vector2(4f, 9f);

    [Header("Variation")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.85f, 1.25f);

    [Header("Culling")]
    [SerializeField] private Transform player;
    [SerializeField] private float cullBehind = 30f;
    [SerializeField] private float cullAhead = 100f;

    private readonly List<GameObject> spawned = new List<GameObject>();

    private void Start()
    {
        if (catalog == null || catalog.IsEmpty)
        {
            Debug.LogError("DecorationSpawner: the decor catalog is empty. " +
                           "Run Tools > Arrow Run > Build Decoration Prefabs, then press Play again.");
            return;
        }

        if (player == null)
        {
            var runner = Object.FindAnyObjectByType<PlayerRunner>();
            player = runner != null ? runner.transform : null;
            if (player == null)
            {
                Debug.LogError("DecorationSpawner: no PlayerRunner in the scene; culling disabled.");
            }
        }

        Scatter(catalog.Plants, plantBand, plantSpacing);
        Scatter(catalog.Stones, stoneBand, stoneSpacing);
        Scatter(catalog.Cacti, cactusBand, cactusSpacing);
        Scatter(catalog.Trees, treeBand, treeSpacing);
        ScatterFences();
    }

    private void Update()
    {
        Cull();
    }

    private void Scatter(GameObject[] prefabs, Vector2 band, float spacing)
    {
        if (prefabs == null || prefabs.Length == 0) return;

        int steps = Mathf.FloorToInt((endZ - startZ) / spacing);

        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i <= steps; i++)
            {
                float z = startZ + i * spacing + Random.Range(-spacing * 0.3f, spacing * 0.3f);
                float x = side * Random.Range(band.x, band.y);

                Place(Pick(prefabs), new Vector3(x, 0f, z), Random.Range(0f, 360f));
            }
        }
    }

    private void ScatterFences()
    {
        GameObject[] prefabs = catalog.Fences;
        if (prefabs == null || prefabs.Length == 0) return;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int run = 0; run < fenceRuns; run++)
            {
                GameObject prefab = Pick(prefabs);

                float panel = PanelLength(prefab);
                int panels = Mathf.RoundToInt(Random.Range(fenceRunSegments.x, fenceRunSegments.y));
                float z = Random.Range(startZ + 20f, endZ - 20f);

                for (int i = 0; i < panels; i++)
                {
                    Place(prefab, new Vector3(side * fenceX, 0f, z + i * panel), 90f, 1f);
                }
            }
        }
    }

    private void Place(GameObject prefab, Vector3 position, float yaw, float scale = -1f)
    {
        if (prefab == null) return;

        GameObject copy = Instantiate(prefab, transform);
        copy.name = prefab.name;
        copy.transform.position = position;
        copy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        float s = scale > 0f ? scale : Random.Range(scaleRange.x, scaleRange.y);
        copy.transform.localScale = new Vector3(s, s, s);

        spawned.Add(copy);
    }

    private static GameObject Pick(GameObject[] prefabs) => prefabs[Random.Range(0, prefabs.Length)];

    private static float PanelLength(GameObject prefab)
    {
        Renderer renderer = prefab.GetComponentInChildren<Renderer>();
        return renderer != null && renderer.bounds.size.x > 0.01f ? renderer.bounds.size.x : 3.5f;
    }

    private void Cull()
    {
        if (player == null || spawned.Count == 0) return;

        float pz = player.position.z;
        float minZ = pz - cullBehind;
        float maxZ = pz + cullAhead;

        for (int i = 0; i < spawned.Count; i++)
        {
            GameObject go = spawned[i];
            if (go == null) continue;

            float z = go.transform.position.z;
            bool wantActive = z >= minZ && z <= maxZ;

            if (go.activeSelf != wantActive)
            {
                go.SetActive(wantActive);
            }
        }
    }
}
