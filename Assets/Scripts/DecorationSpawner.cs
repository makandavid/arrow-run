using UnityEngine;

// Scatters the landscape models along both sides of the track so there is something to move
// past. Everything is placed once in Start - the props never move afterwards, so this
// script has no per-frame cost.
//
// The props are grouped into bands by size: small things hug the track (they whip past the
// camera and sell the speed), big things sit further out and move slowly. That mix of
// near and far is what gives the run a sense of depth.
public class DecorationSpawner : MonoBehaviour
{
    [SerializeField] private DecorCatalog catalog;

    [Header("Extent (z along the track)")]
    [SerializeField] private float startZ = 6f;    // let the player see an empty road for a moment
    [SerializeField] private float endZ = 585f;    // the ground ends at 590

    [Header("Plants - grass and flowers")]
    [SerializeField] private Vector2 plantBand = new Vector2(5.8f, 9.5f);   // min/max |x|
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
    [SerializeField] private float fenceX = 6.5f;                    // distance from the track centre
    [SerializeField] private int fenceRuns = 3;                      // per side
    [SerializeField] private Vector2 fenceRunSegments = new Vector2(4f, 9f);  // min/max panels per run

    [Header("Variation")]
    [SerializeField] private Vector2 scaleRange = new Vector2(0.85f, 1.25f);

    private void Start()
    {
        if (catalog == null || catalog.IsEmpty)
        {
            Debug.LogError("DecorationSpawner: the decor catalog is empty. " +
                           "Run Tools > Arrow Run > Build Decoration Prefabs, then press Play again.");
            return;
        }

        Scatter(catalog.Plants, plantBand, plantSpacing);
        Scatter(catalog.Stones, stoneBand, stoneSpacing);
        Scatter(catalog.Cacti, cactusBand, cactusSpacing);
        Scatter(catalog.Trees, treeBand, treeSpacing);
        ScatterFences();
    }

    // One row of props per side, walked along z. The jitter on z stops the rows from
    // turning into two perfectly regular lines, which the eye notices immediately.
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

    // A fence is only convincing as a line, so it is placed in short runs at a fixed
    // distance instead of being scattered like the rest.
    private void ScatterFences()
    {
        GameObject[] prefabs = catalog.Fences;
        if (prefabs == null || prefabs.Length == 0) return;

        for (int side = -1; side <= 1; side += 2)
        {
            for (int run = 0; run < fenceRuns; run++)
            {
                GameObject prefab = Pick(prefabs);

                // The fence model is built along its local X, so one quarter turn makes it
                // run alongside the track. Its own width is the distance to the next panel,
                // so the run has no gaps whatever size the prefab ended up.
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
        if (prefab == null) return;   // a catalog entry pointing at a deleted prefab

        GameObject copy = Instantiate(prefab, transform);
        copy.name = prefab.name;
        copy.transform.position = position;
        copy.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        // The prefab is already the right size in metres; this only adds variation so that
        // repeats of the same model do not look copy-pasted.
        float s = scale > 0f ? scale : Random.Range(scaleRange.x, scaleRange.y);
        copy.transform.localScale = new Vector3(s, s, s);
    }

    private static GameObject Pick(GameObject[] prefabs) => prefabs[Random.Range(0, prefabs.Length)];

    // Length of the panel along its local X, read straight from the prefab's bounds so the
    // baker can change the fence size without this script needing to know.
    private static float PanelLength(GameObject prefab)
    {
        Renderer renderer = prefab.GetComponentInChildren<Renderer>();
        return renderer != null && renderer.bounds.size.x > 0.01f ? renderer.bounds.size.x : 3.5f;
    }
}
